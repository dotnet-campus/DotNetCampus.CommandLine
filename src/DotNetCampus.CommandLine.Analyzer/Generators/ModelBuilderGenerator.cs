using DotNetCampus.Cli.Utils;
using DotNetCampus.CommandLine.CodeAnalysis;
using DotNetCampus.CommandLine.Generators.Builders;
using DotNetCampus.CommandLine.Generators.ModelProviding;
using DotNetCampus.CommandLine.Generators.Models;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace DotNetCampus.CommandLine.Generators;

/// <summary>
/// 为命令行参数的模型对象生成创建器代码。
/// </summary>
[Generator(LanguageNames.CSharp)]
public class ModelBuilderGenerator : IIncrementalGenerator
{
    public void Initialize(IncrementalGeneratorInitializationContext context)
    {
        var commandOptionsProvider = context.SelectCommandObjects();
        context.RegisterSourceOutput(commandOptionsProvider, Execute);
    }

    private void Execute(SourceProductionContext context, CommandObjectGeneratingModel model)
    {
        if (ReportDiagnostics(context, model))
        {
            return;
        }

        var code = GenerateCommandObjectCreatorCode(model);
        context.AddSource($"CommandLine.Models/{model.CommandObjectType.ToDisplayString()}.cs", code);
    }

    private static bool ReportDiagnostics(SourceProductionContext context, CommandObjectGeneratingModel model)
    {
        var fileName = model.CommandObjectType.ToDisplayString();
        if (fileName.Contains('<'))
        {
            context.ReportDiagnostic(Diagnostic.Create(
                Diagnostics.DCL301_GenericCommandObjectTypeNotSupported,
                model.CommandObjectType.DeclaringSyntaxReferences.FirstOrDefault()?
                    .GetSyntax().DescendantNodesAndSelf().OfType<TypeDeclarationSyntax>().FirstOrDefault()?
                    .Identifier.GetLocation(),
                fileName));
            return true;
        }

        if (model.OptionProperties.FindFirstDuplicateName() is ({ } name, { } location))
        {
            context.ReportDiagnostic(Diagnostic.Create(
                Diagnostics.DCL204_DuplicateOptionNames,
                location,
                name));
            return true;
        }

        return false;
    }

    /// <summary>
    /// 普通命令对象启用嵌套栈上解析状态（<c>__ParseState</c>）的最大参数属性数（选项属性与位置参数属性之和）。
    /// </summary>
    private const int MaxStackArgumentCount = 16;

    private string GenerateCommandObjectCreatorCode(CommandObjectGeneratingModel model)
    {
        var builder = new SourceTextBuilder(model.Namespace)
            .Using("System")
            .Using("DotNetCampus.Cli.Compiler")
            .AddTypeDeclaration(GenerateBuilderTypeDeclarationLine(model), t =>
            {
                // 未显式启用 ExperimentalUseFullStackParser 的普通命令对象：
                // - 参数属性数不超过 MaxStackArgumentCount 时，将解析字段下沉到私有结构体 __ParseState，
                //   由 __Create 直接创建局部解析状态并配合泛型解析器完成解析，避免创建器的堆分配与接口分派；
                // - 超过阈值时继续将字段留在外层 class 上并共享接口解析路径，避免大栈帧和额外的泛型特化；
                // - 外层创建器始终保留 class 形态，以兼容既有的公开类型签名及通过实例调用 Build / ICommandObjectBuilder 的用法。
                var useNestedParseState = !model.UseFullStackParser
                    && model.OptionProperties.Count + model.PositionalArgumentProperties.Count <= MaxStackArgumentCount;
                t.WithSummaryComment($"""辅助 <see cref="{model.CommandObjectType.ToUsingString()}"/> 生成命令行选项、子命令或处理函数的创建。""")
                    .AddRawMembers(GenerateCommandNames(model))
                    .AddTypeDeclaration(GenerateMetadataTypeDeclarationLine(model), nt => GenerateCommandObjectMetadata(nt, model))
                    .AddRawText(GenerateBuildCode(model, useNestedParseState))
                    .AddMethodDeclaration(
                        $"private static {model.CommandObjectType.ToUsingString()} BuildDefault(global::DotNetCampus.Cli.CommandLine commandLine)",
                        m =>
                        {
                            m.WithSummaryComment("按空参数规则创建默认命令对象，或在存在必填参数时报告错误。");
                            GenerateBuildDefaultCode(m, model);
                        });

                if (useNestedParseState)
                {
                    t.AddRawText("private __ParseState _state;")
                        .AddMethodDeclaration(MatchLongSignature, m => m.AddRawStatement("return _state.MatchLongOption(longOption, defaultCaseSensitive, namingPolicy);"))
                        .AddMethodDeclaration(MatchShortSignature, m => m.AddRawStatement("return _state.MatchShortOption(shortOption, defaultCaseSensitive);"))
                        .AddMethodDeclaration(MatchPositionSignature, m => m.AddRawStatement("return _state.MatchPositionalArguments(value, argumentIndex);"))
                        .AddMethodDeclaration(AssignSignature, m => m.AddRawStatement("_state.AssignPropertyValue(propertyName, propertyIndex, key, value);"))
                        .AddTypeDeclaration("private struct __ParseState : global::DotNetCampus.Cli.Compiler.ICommandObjectBuilder",
                            state => GenerateParserMembers(state, model, useNestedParseState: true));
                }
                else
                {
                    GenerateParserMembers(t, model, useNestedParseState: false);
                }
            });
        return builder.ToString();
    }

    private const string MatchLongSignature = "public global::DotNetCampus.Cli.Utils.Parsers.OptionValueMatch MatchLongOption(ReadOnlySpan<char> longOption, bool defaultCaseSensitive, global::DotNetCampus.Cli.CommandNamingPolicy namingPolicy)";
    private const string MatchShortSignature = "public global::DotNetCampus.Cli.Utils.Parsers.OptionValueMatch MatchShortOption(ReadOnlySpan<char> shortOption, bool defaultCaseSensitive)";
    private const string MatchPositionSignature = "public global::DotNetCampus.Cli.Utils.Parsers.PositionalArgumentValueMatch MatchPositionalArguments(ReadOnlySpan<char> value, int argumentIndex)";
    private const string AssignSignature = "public void AssignPropertyValue(string propertyName, int propertyIndex, ReadOnlySpan<char> key, ReadOnlySpan<char> value)";

    private void GenerateParserMembers(TypeDeclarationSourceTextBuilder builder, CommandObjectGeneratingModel model, bool useNestedParseState)
    {
        builder
            .AddRawMembers(model.OptionProperties.Select(GenerateArgumentPropertyCode))
            .AddRawMembers(model.EnumeratePositionalArgumentExcludingSameNameOptions().Select(GenerateArgumentPropertyCode))
            .AddRawText(GenerateParseCode(model, useNestedParseState))
            .AddMethodDeclaration(
                MatchLongSignature,
                m => GenerateMatchLongOptionCode(m, model))
            .AddMethodDeclaration(
                MatchShortSignature,
                m => GenerateMatchShortOptionCode(m, model))
            .AddMethodDeclaration(
                MatchPositionSignature,
                m => GenerateMatchPositionalArgumentsCode(m, model))
            .AddMethodDeclaration(
                AssignSignature,
                m => m
                    .Condition(model.OptionProperties.Count > 0 || model.PositionalArgumentProperties.Count > 0, b => b
                        .AddBracketScope("switch (propertyIndex)", l => l
                            .AddRawStatements(model.OptionProperties.Select(GenerateAssignPropertyValueCode))
                            .AddRawStatements(model.EnumeratePositionalArgumentExcludingSameNameOptions().Select(GenerateAssignPropertyValueCode))))
                    .Otherwise(b => b.AddRawStatement("// 没有可赋值的属性。"))
                    .EndCondition())
            .AddMethodDeclaration(
                $"private {model.CommandObjectType.ToUsingString()} BuildCore(global::DotNetCampus.Cli.CommandLine commandLine)",
                m =>
                {
                    m.WithSummaryComment("将当前已解析的字段状态转换为最终命令对象实例。");
                    GenerateBuildCoreCode(m, model);
                })
            .AddRawMembers(GenerateEnumParsers(model));
    }

    private static string GenerateBuilderTypeDeclarationLine(CommandObjectGeneratingModel model)
    {
        var modifier = model.IsPublic ? "public" : "internal";
        return model.UseFullStackParser
            ? $"{modifier} partial struct {model.GetBuilderTypeName()}() : global::DotNetCampus.Cli.Compiler.ICommandObjectBuilder"
            : $"{modifier} sealed class {model.GetBuilderTypeName()} : global::DotNetCampus.Cli.Compiler.ICommandObjectBuilder";
    }

    private static string GenerateMetadataTypeDeclarationLine(CommandObjectGeneratingModel model)
    {
        var modifier = model.IsPublic ? "public" : "internal";
        return $"{modifier} sealed class Metadata : global::DotNetCampus.Cli.Compiler.ICommandObjectMetadata";
    }

    private static string GenerateCommandNames(CommandObjectGeneratingModel model)
    {
        var ordinalName = model.CommandNames;
        var pascalCaseName = model.GetPascalCaseCommandNames();
        var value = string.IsNullOrWhiteSpace(ordinalName)
            ? "default"
            : $"new global::DotNetCampus.Cli.Compiler.NamingPolicyNameGroup(\"{ordinalName}\", \"{pascalCaseName}\")";
        return $"""
            public static readonly global::DotNetCampus.Cli.Compiler.NamingPolicyNameGroup CommandNameGroup = {value};
            """;
    }

    private void GenerateCommandObjectMetadata(TypeDeclarationSourceTextBuilder builder, CommandObjectGeneratingModel model)
    {
        builder
            .AddMethodDeclaration("public object Build(global::DotNetCampus.Cli.Compiler.CommandRunningContext context)", m => m
                .AddRawStatement($"return {model.GetGlobalBuilderTypeName()}.__Create(context);"))
            .AddMethodDeclaration("public global::DotNetCampus.Cli.Compiler.CommandHelpMetadata? GetHelp()", m => m
                .AddRawStatement(GenerateGetHelpReturnStatement(model)));
    }

    private static string GenerateGetHelpReturnStatement(CommandObjectGeneratingModel model)
    {
        var commandName = model.CommandNames is not null
            ? $"\"{EscapeString(model.CommandNames)}\""
            : "null";
        var description = model.Description is not null
            ? $"\"{EscapeString(model.Description)}\""
            : "null";

        var optionEntries = model.OptionProperties.Select(x =>
        {
            var shortNames = string.Join(", ", x.GetShortNames().Select(s => $"\"{EscapeString(s)}\""));
            var longNames = string.Join(", ", x.GetOrdinalLongNames().Select(s => $"\"{EscapeString(s)}\""));
            var valueName = x.ValueName is not null ? $"\"{EscapeString(x.ValueName)}\"" : "null";
            var optionDescription = x.Description is not null ? $"\"{EscapeString(x.Description)}\"" : "null";
            var optionValueType = x.Type.AsCommandValueKind().ToCommandValueTypeName();
            return $$"""
                        new global::DotNetCampus.Cli.Compiler.OptionHelpInfo
                        {
                            ShortNames = [{{shortNames}}],
                            LongNames = [{{longNames}}],
                            ValueName = {{valueName}},
                            Description = {{optionDescription}},
                            IsRequired = {{(x.IsRequired ? "true" : "false")}},
                            ValueType = {{optionValueType}},
                        }
                """;
        });

        var positionalEntries = model.PositionalArgumentProperties.Select(x =>
        {
            var argumentName = NamingHelper.MakeKebabCase(x.PropertyName, true, true).Replace('-', '_');
            var argumentDescription = x.Description is not null ? $"\"{EscapeString(x.Description)}\"" : "null";
            var count = x.Length == int.MaxValue ? "null" : x.Length.ToString();
            return $$"""
                        new global::DotNetCampus.Cli.Compiler.ValueHelpInfo
                        {
                            Index = {{x.Index}},
                            Count = {{count}},
                            Name = "{{argumentName}}",
                            Description = {{argumentDescription}},
                            IsRequired = {{(x.IsRequired ? "true" : "false")}},
                        }
                """;
        });

        var options = string.Join("\n", optionEntries.Select(x => $"{x},"));
        var positionals = string.Join("\n", positionalEntries.Select(x => $"{x},"));

        return $$"""
            return new global::DotNetCampus.Cli.Compiler.CommandHelpMetadata
            {
                CommandName = {{commandName}},
                Description = {{description}},
                Options =
                [
            {{options}}
                ],
                PositionalArguments =
                [
            {{positionals}}
                ],
            };
            """;
    }

    private static string EscapeString(string value) => value.Replace("\\", "\\\\").Replace("\"", "\\\"");

    private string GenerateArgumentPropertyCode(PropertyGeneratingModel model) =>
        $"private {GetArgumentPropertyTypeName(model)} {model.PropertyName};";

    private static string GetArgumentPropertyTypeName(PropertyGeneratingModel model)
    {
        var type = model.Type.GetSymbolInfoAsCommandProperty();
        return type.Kind switch
        {
            CommandValueKind.Boolean => "bool?",
            CommandValueKind.Number => $"{type.GetSimpleName()}?",
            CommandValueKind.String when type.TypeSymbol.SpecialType == SpecialType.System_String => "string?",
            CommandValueKind.String => "global::DotNetCampus.Cli.Compiler.CharArgument",
            CommandValueKind.Enum => $"{type.TypeSymbol.ToGlobalDisplayString()}?",
            CommandValueKind.List => type.GetGeneratedNotAbstractTypeName() switch
            {
                "HashSet" => "global::System.Collections.Generic.HashSet<string>?",
                "SortedSet" => "global::System.Collections.Generic.SortedSet<string>?",
                _ => "global::System.Collections.Generic.List<string>?",
            },
            CommandValueKind.Dictionary when type.GetSimpleName() == "KeyValuePair" => "global::DotNetCampus.Cli.Compiler.KeyValuePairArgument?",
            // 排序字典和不可变字典同样先暂存在普通字典中按原始键覆盖，构建模型时再转换为目标类型。
            CommandValueKind.Dictionary => "global::System.Collections.Generic.Dictionary<string, string>?",
            _ => "global::DotNetCampus.Cli.Compiler.ErrorArgument",
        };
    }

    /// <summary>
    /// 生成命令对象的创建入口代码。
    /// </summary>
    /// <remarks>
    /// 生成的创建方法按职责与解析状态依赖划分如下：
    /// <list type="bullet">
    /// <item><c>__Create</c>：静态创建入口，供拦截器和 <c>Metadata</c> 调用。不依赖已有解析状态，每次创建独立状态，空参数时跳过创建器实例化。</item>
    /// <item><c>Build</c>：实例创建入口。非空参数时沿用当前创建器实例通过 <c>ICommandObjectBuilder</c> 已写入的解析状态。</item>
    /// <item><c>__BuildParsed</c>：执行非空参数解析、处理解析错误，并调用 <c>BuildCore</c> 创建命令对象（依赖当前解析状态）。</item>
    /// <item><c>BuildCore</c>：将已经解析好的字段转换为最终命令对象（依赖当前解析状态）。</item>
    /// <item><c>BuildDefault</c>：按空参数规则创建默认命令对象，或报告缺少必填参数的错误（不依赖解析状态）。</item>
    /// </list>
    /// 静态入口和实例入口共用非空参数解析逻辑，但解析状态的来源不同。
    /// </remarks>
    private static string GenerateBuildCode(CommandObjectGeneratingModel model, bool useNestedParseState)
    {
        var type = model.CommandObjectType.ToUsingString();
        var stateType = useNestedParseState ? "__ParseState" : model.GetGlobalBuilderTypeName();
        var receiver = useNestedParseState ? "_state" : "this";
        return $$"""
            /// <summary>
            /// 根据命令行上下文从头创建新的 <see cref="{{type}}"/> 实例。
            /// </summary>
            [global::System.ComponentModel.EditorBrowsable(global::System.ComponentModel.EditorBrowsableState.Never)]
            public static {{type}} __Create(global::DotNetCampus.Cli.Compiler.CommandRunningContext context)
            {
                if (context.CommandLine.RawArguments.Count is 0)
                {
                    return BuildDefault(context.CommandLine);
                }

                return new {{stateType}}().__BuildParsed(context);
            }

            /// <summary>
            /// 使用当前创建器实例根据命令行上下文构建 <see cref="{{type}}"/> 实例。
            /// </summary>
            public {{type}} Build(global::DotNetCampus.Cli.Compiler.CommandRunningContext context)
            {
                if (context.CommandLine.RawArguments.Count is 0)
                {
                    return BuildDefault(context.CommandLine);
                }

                return {{receiver}}.__BuildParsed(context);
            }
            """;
    }

    private static string GenerateParseCode(CommandObjectGeneratingModel model, bool useNestedParseState)
    {
        var access = useNestedParseState ? "public" : "private";
        var arguments = $"\"{model.CommandObjectType.Name}\", {model.GetCommandLevel()}";
        var parse = useNestedParseState || model.UseFullStackParser
            ? $"global::DotNetCampus.Cli.Utils.Parsers.CommandLineParser.ParseGenerated(context.CommandLine, ref this, {arguments})"
            : $"new global::DotNetCampus.Cli.Utils.Parsers.CommandLineParser(context.CommandLine, this, {arguments}).Parse()";
        return $$"""
            /// <summary>
            /// 执行命令行参数解析，并基于解析结果创建 <see cref="{{model.CommandObjectType.ToUsingString()}}"/> 实例。
            /// </summary>
            {{access}} {{model.CommandObjectType.ToUsingString()}} __BuildParsed(global::DotNetCampus.Cli.Compiler.CommandRunningContext context)
            {
                {{parse}}.WithFallback(context);
                return BuildCore(context.CommandLine);
            }
            """;
    }

    private const string NoOptionMatch = "return global::DotNetCampus.Cli.Utils.Parsers.OptionValueMatch.NotMatch;";
    private const string IgnoreCase = "global::System.StringComparison.OrdinalIgnoreCase";

    /// <summary>
    /// 生成长选项匹配方法体。
    /// </summary>
    /// <remarks>
    /// 热路径在支持原样命名策略（<c>Ordinal</c>）时直接通过 <c>switch</c> 做精确匹配；
    /// 未命中或不支持原样命名策略时，再进入静态局部函数 <c>MatchFallback</c> 执行不区分大小写的原样匹配与 <c>PascalCase</c> 匹配，
    /// 以减少常规路径的首次 JIT 编译开销与机器码体积，同时保留各命名策略与别名冲突时的匹配优先级。
    /// </remarks>
    private static void GenerateMatchLongOptionCode(MethodDeclarationSourceTextBuilder builder, CommandObjectGeneratingModel model)
    {
        var options = model.OptionProperties;
        if (options.Count == 0)
        {
            builder.AddRawStatement(NoOptionMatch);
            return;
        }

        var ordinal = new List<(OptionalArgumentPropertyGeneratingModel Option, string Name)>();
        var pascal = new List<OptionCheck>();
        foreach (var option in options)
        {
            var names = option.GetOrdinalLongNames();
            foreach (var name in names)
            {
                ordinal.Add((option, name));
            }
            foreach (var name in option.GetPascalCaseLongNames())
            {
                var guard = GetPascalCaseGuard(names, name, option.CaseSensitive);
                pascal.Add(new OptionCheck(option, name, option.GetStringComparisonExpression(), guard));
            }
        }

        builder
            .AddRawStatement("var supportsOrdinal = namingPolicy.SupportsOrdinal();")
            .AddBracketScope("if (supportsOrdinal)", s => s
                .AddBracketScope("switch (longOption)", c => c
                    .AddRawStatements(ordinal.Select(x => GenerateOptionCase(x.Option, x.Name)))))
            .AddRawStatement("return MatchFallback(longOption, defaultCaseSensitive, supportsOrdinal, namingPolicy.SupportsPascalCase());")
            .AddLineSeparator()
            .AddBracketScope("static global::DotNetCampus.Cli.Utils.Parsers.OptionValueMatch MatchFallback(ReadOnlySpan<char> longOption, bool defaultCaseSensitive, bool supportsOrdinal, bool supportsPascalCase)", f =>
            {
                if (ordinal.Any(x => x.Option.CaseSensitive != true))
                {
                    f.AddBracketScope("if (supportsOrdinal)", s => AddIgnoreCaseChecks(s, "longOption", ordinal));
                }
                f.AddBracketScope("if (supportsPascalCase)", s =>
                {
                    s.AddDefaultStringComparisonIfNeeded(pascal.Select(x => x.Option));
                    AddChecks(s, "longOption", pascal);
                });
                f.AddRawStatement(NoOptionMatch);
            });
    }

    /// <summary>
    /// 计算 <c>PascalCase</c> 名称匹配前可附加的守卫条件，用于跳过已被同一选项原样名称覆盖的重复比较。
    /// </summary>
    /// <param name="names">同一选项已生成的原样长名称集合。</param>
    /// <param name="name">当前待匹配的 <c>PascalCase</c> 长名称。</param>
    /// <param name="caseSensitive">该选项显式配置的大小写敏感性；<see langword="null"/> 表示跟随全局设置。</param>
    /// <returns>
    /// 需要包裹该比较的 C# 布尔条件表达式；若不能跳过任何场景则返回 <see langword="null"/>。
    /// </returns>
    /// <remarks>
    /// 当 <paramref name="name"/> 与原样名称完全相同时，若已执行原样匹配则可直接跳过（<c>!supportsOrdinal</c>）。
    /// 当两者均为 ASCII 且仅大小写不同时，在不区分大小写场景下原样回退分支已覆盖该比较，
    /// 但在区分大小写场景下仍需继续匹配（因此 <paramref name="caseSensitive"/> 为 <see langword="null"/> 时守卫条件为 <c>!supportsOrdinal || defaultCaseSensitive</c>）。
    /// 非 ASCII 名称不做此折叠，以避免不同 Unicode 大小写映射差异。
    /// </remarks>
    private static string? GetPascalCaseGuard(IReadOnlyList<string> names, string name, bool? caseSensitive)
    {
        if (names.Contains(name, StringComparer.Ordinal))
        {
            return "!supportsOrdinal";
        }
        if (caseSensitive != true && name.All(c => c <= 127)
            && names.Any(n => n.All(c => c <= 127) && string.Equals(n, name, StringComparison.OrdinalIgnoreCase)))
        {
            return caseSensitive == false ? "!supportsOrdinal" : "!supportsOrdinal || defaultCaseSensitive";
        }
        return null;
    }

    /// <summary>
    /// 生成短选项匹配方法体：先通过 <c>switch</c> 执行精确匹配，再仅为非显式区分大小写的选项生成不区分大小写的回退比较。
    /// </summary>
    private static void GenerateMatchShortOptionCode(MethodDeclarationSourceTextBuilder builder, CommandObjectGeneratingModel model)
    {
        var names = model.OptionProperties.SelectMany(x => x.GetShortNames().Select(name => (Option: x, Name: name))).ToArray();
        if (names.Length > 0)
        {
            builder.AddBracketScope("switch (shortOption)", s => s
                .AddRawStatements(names.Select(x => GenerateOptionCase(x.Option, x.Name))));
            AddIgnoreCaseChecks(builder, "shortOption", names);
        }
        builder.AddRawStatement(NoOptionMatch);
    }

    private static string GenerateOptionCase(OptionalArgumentPropertyGeneratingModel option, string name) => $"""
        case "{name}":
            {GenerateOptionReturn(option)}
        """;

    private static string GenerateOptionReturn(OptionalArgumentPropertyGeneratingModel option) =>
        $"return new global::DotNetCampus.Cli.Utils.Parsers.OptionValueMatch(nameof({option.PropertyName}), {option.PropertyIndex}, {option.Type.AsCommandValueKind().ToCommandValueTypeName()});";

    private readonly record struct OptionCheck(OptionalArgumentPropertyGeneratingModel Option, string Name, string Comparison, string? Guard);

    /// <summary>
    /// 为未显式要求区分大小写的选项生成不区分大小写的回退比较（显式区分大小写的选项已由前置精确 <c>switch</c> 覆盖）。
    /// </summary>
    private static void AddIgnoreCaseChecks<TBuilder>(TBuilder builder, string input,
        IEnumerable<(OptionalArgumentPropertyGeneratingModel Option, string Name)> names) where TBuilder : IAllowStatements
    {
        var checks = names.Where(x => x.Option.CaseSensitive != true).Select(x =>
            new OptionCheck(x.Option, x.Name, IgnoreCase, x.Option.CaseSensitive is null ? "!defaultCaseSensitive" : null));
        AddChecks(builder, input, checks.ToArray());
    }

    private static void AddChecks<TBuilder>(TBuilder builder, string input, IReadOnlyList<OptionCheck> checks)
        where TBuilder : IAllowStatements
    {
        // 仅合并相邻的相同条件，避免改变名称冲突时的匹配优先级。
        for (var i = 0; i < checks.Count;)
        {
            var guard = checks[i].Guard;
            if (guard is null)
            {
                builder.AddRawStatement(GenerateCheck(checks[i++]));
                continue;
            }

            var start = i;
            while (i < checks.Count && checks[i].Guard == guard)
            {
                i++;
            }
            var end = i;
            builder.AddBracketScope($"if ({guard})", s =>
            {
                for (var j = start; j < end; j++)
                {
                    s.AddRawStatement(GenerateCheck(checks[j]));
                }
            });
        }

        string GenerateCheck(OptionCheck check) => $$"""
            if ({{input}}.Equals("{{check.Name}}".AsSpan(), {{check.Comparison}}))
            {
                {{GenerateOptionReturn(check.Option)}}
            }
            """;
    }

    private void GenerateMatchPositionalArgumentsCode(MethodDeclarationSourceTextBuilder builder,
        CommandObjectGeneratingModel model)
    {
        var positionalArgumentProperties = model.PositionalArgumentProperties;
        var matchAllProperty = positionalArgumentProperties.FirstOrDefault(x => x.Index is 0 && x.Length is int.MaxValue);
        builder
            .Condition(positionalArgumentProperties.Count is 0, b => b
                .AddRawStatement("// 没有位置参数，无需匹配。")
                .AddRawStatement("return global::DotNetCampus.Cli.Utils.Parsers.PositionalArgumentValueMatch.NotMatch;"))
            .Condition(matchAllProperty is not null, b => b
                .AddRawStatement($"// 属性 {matchAllProperty!.PropertyName} 覆盖了所有位置参数，直接匹配。")
                .AddRawStatement($"""
return new global::DotNetCampus.Cli.Utils.Parsers.PositionalArgumentValueMatch("{matchAllProperty.PropertyName}", {matchAllProperty.PropertyIndex}, global::DotNetCampus.Cli.Compiler.PositionalArgumentValueType.Normal);
"""))
            .Otherwise(b => b
                .AddRawStatements(positionalArgumentProperties.Select(x => GenerateMatchPositionalArgumentCode(x, x.Index, x.Length)))
                .AddLineSeparator()
                .AddRawStatement("return global::DotNetCampus.Cli.Utils.Parsers.PositionalArgumentValueMatch.NotMatch;"))
            .EndCondition();
    }

    private string GenerateMatchPositionalArgumentCode(PositionalArgumentPropertyGeneratingModel model, int index, int length)
    {
        return length switch
        {
            <= 0 => "// 属性 {model.PropertyName} 的范围不包含任何位置参数，无法匹配。",
            1 => $$"""
        if (argumentIndex is {{index}})
        {
            return new global::DotNetCampus.Cli.Utils.Parsers.PositionalArgumentValueMatch("{{model.PropertyName}}", {{model.PropertyIndex}}, global::DotNetCampus.Cli.Compiler.PositionalArgumentValueType.Normal);
        }
        """,
            _ when (index + length) is <= 0 or int.MaxValue => $$"""
        if (argumentIndex >= {{index}})
        {
            return new global::DotNetCampus.Cli.Utils.Parsers.PositionalArgumentValueMatch("{{model.PropertyName}}", {{model.PropertyIndex}}, global::DotNetCampus.Cli.Compiler.PositionalArgumentValueType.Normal);
        }
        """,
            _ => $$"""
        if (argumentIndex is >= {{index}} and < {{index + length}})
        {
            return new global::DotNetCampus.Cli.Utils.Parsers.PositionalArgumentValueMatch("{{model.PropertyName}}", {{model.PropertyIndex}}, global::DotNetCampus.Cli.Compiler.PositionalArgumentValueType.Normal);
        }
        """,
        };
    }

    private string GenerateAssignPropertyValueCode(PropertyGeneratingModel model)
    {
        var type = model.Type.GetSymbolInfoAsCommandProperty();
        var assign = type.Kind switch
        {
            CommandValueKind.String when type.TypeSymbol.SpecialType == SpecialType.System_String => $"{model.PropertyName} = value.ToString();",
            CommandValueKind.String => $"{model.PropertyName}.Assign(value);",
            CommandValueKind.Enum => $"{model.PropertyName} = {model.Type.GetEnumParserName()}(value);",
            // 解析器已经保证了布尔参数只可能为空、'1'（true）或 '0'（false）。
            CommandValueKind.Boolean => $"{model.PropertyName} = value.IsEmpty || value[0] == '1';",
            CommandValueKind.List => $"({model.PropertyName} ??= new()).Add(value.ToString());",
            CommandValueKind.Dictionary when type.GetSimpleName() == "KeyValuePair" => $"({model.PropertyName} ??= new()).Append(key, value);",
            CommandValueKind.Number => $"global::DotNetCampus.Cli.Compiler.NumberArgument.AssignTo(ref {model.PropertyName}, value);",
            CommandValueKind.Dictionary => $"({model.PropertyName} ??= new())[key.ToString()] = value.ToString();",
            _ => $"{model.PropertyName} = {model.PropertyName}.Assign(value);",
        };
        var propertyIndex = model switch
        {
            OptionalArgumentPropertyGeneratingModel optionPropertyGeneratingModel => optionPropertyGeneratingModel.PropertyIndex,
            PositionalArgumentPropertyGeneratingModel positionalArgumentPropertyGeneratingModel => positionalArgumentPropertyGeneratingModel.PropertyIndex,
            _ => -1,
        };
        return $"""
            case {propertyIndex}:
                {assign}
                break;
            """;
    }

    private void GenerateBuildCoreCode(MethodDeclarationSourceTextBuilder builder, CommandObjectGeneratingModel model)
    {
        var initRawArgumentsProperties = model.RawArgumentsProperties.Where(x => x.IsRequiredOrInit).ToList();
        var initOptionProperties = model.OptionProperties.Where(x => x.IsRequiredOrInit).ToList();
        var initPositionalArgumentProperties = model.PositionalArgumentProperties.Where(x => x.IsRequiredOrInit).ToList();
        var setRawArgumentsProperties = model.RawArgumentsProperties.Where(x => !x.IsRequiredOrInit).ToList();
        var setOptionProperties = model.OptionProperties.Where(x => !x.IsRequiredOrInit).ToList();
        var setPositionalArgumentProperties = model.PositionalArgumentProperties.Where(x => !x.IsRequiredOrInit).ToList();

        builder
            .AddBracketScope($"var result = new {model.CommandObjectType.ToUsingString()}", "{", "};", c => c

                // 1. [RawArguments]
                .Condition(initRawArgumentsProperties.Count is 0, b => b
                    .AddRawStatement("// 1. There is no [RawArguments] property to be initialized."))
                .Otherwise(b => b
                    .AddRawStatement("// 1. [RawArguments]")
                    .AddRawStatements(initRawArgumentsProperties.Select(x => GenerateRawArgumentProperty(x, false))))
                .EndCondition()

                // 2. [Option]
                .AddLineSeparator()
                .Condition(initOptionProperties.Count is 0, b => b
                    .AddRawStatement("// 2. There is no [Option] property to be initialized."))
                .Otherwise(b => b
                    .AddRawStatement("// 2. [Option]")
                    .AddRawStatements(initOptionProperties.Select(x => GenerateInitProperty(x, false))))
                .EndCondition()

                // 3. [Value]
                .AddLineSeparator()
                .Condition(initPositionalArgumentProperties.Count is 0, b => b
                    .AddRawStatement("// 3. There is no [Value] property to be initialized."))
                .Otherwise(b => b
                    .AddRawStatement("// 3. [Value]")
                    .AddRawStatements(initPositionalArgumentProperties.Select(x => GenerateInitProperty(x, false))))
                .EndCondition())

            // 1. [RawArguments]
            .AddLineSeparator()
            .Condition(setRawArgumentsProperties.Count is 0, b => b
                .AddRawStatement("// 1. There is no [RawArguments] property to be assigned."))
            .Otherwise(b => b
                .AddRawStatement("// 1. [RawArguments]")
                .AddRawStatements(setRawArgumentsProperties.Select(x => GenerateRawArgumentProperty(x, false))))
            .EndCondition()

            // 2. [Option]
            .AddLineSeparator()
            .Condition(setOptionProperties.Count is 0, b => b
                .AddRawStatement("// 2. There is no [Option] property to be assigned."))
            .Otherwise(b => b
                .AddRawStatement("// 2. [Option]")
                .AddRawStatements(setOptionProperties.Select(GenerateSetProperty)))
            .EndCondition()

            // 3. [Value]
            .AddLineSeparator()
            .Condition(setPositionalArgumentProperties.Count is 0, b => b
                .AddRawStatement("// 3. There is no [Value] property to be assigned."))
            .Otherwise(b => b
                .AddRawStatement("// 3. [Value]")
                .AddRawStatements(setPositionalArgumentProperties.Select(GenerateSetProperty)))
            .EndCondition()
            .AddLineSeparator()

            // 返回。
            .AddRawStatement("return result;");
    }

    private void GenerateBuildDefaultCode(MethodDeclarationSourceTextBuilder builder, CommandObjectGeneratingModel model)
    {
        var initRawArgumentsProperties = model.RawArgumentsProperties.Where(x => x.IsRequiredOrInit).ToList();
        var initOptionProperties = model.OptionProperties.Where(x => x.IsRequiredOrInit).ToList();
        var initPositionalArgumentProperties = model.PositionalArgumentProperties.Where(x => x.IsRequiredOrInit).ToList();

        if (initOptionProperties.Any(x => x.IsRequired)
            || initPositionalArgumentProperties.Any(x => x.IsRequired))
        {
            // 存在必须赋值的属性，不能生成默认值创建代码。
            builder.AddRawStatement("""
throw new global::DotNetCampus.Cli.Exceptions.RequiredPropertyNotAssignedException($"The command line arguments doesn't contain any required option or positional argument. Command line: {commandLine}", null!);
""");
            return;
        }

        builder
            .AddBracketScope($"var result = new {model.CommandObjectType.ToUsingString()}", "{", "};", c => c

                // 1. [RawArguments]
                .Condition(initRawArgumentsProperties.Count is 0, b => b.Ignore())
                .Otherwise(b => b
                    .AddRawStatements(initRawArgumentsProperties.Select(x => GenerateRawArgumentProperty(x, true))))
                .EndCondition()

                // 2. [Option]
                .AddLineSeparator()
                .Condition(initOptionProperties.Count is 0, b => b.Ignore())
                .Otherwise(b => b
                    .AddRawStatements(initOptionProperties.Select(x => GenerateInitProperty(x, true))))
                .EndCondition()

                // 3. [Value]
                .AddLineSeparator()
                .Condition(initPositionalArgumentProperties.Count is 0, b => b.Ignore())
                .Otherwise(b => b
                    .AddRawStatements(initPositionalArgumentProperties.Select(x => GenerateInitProperty(x, true))))
                .EndCondition())

            // 返回。
            .AddRawStatement("return result;");
    }

    private string GenerateInitProperty(PropertyGeneratingModel model, bool forDefault)
    {
        // 对于不同的属性种类，如果命令行中没有赋值，则行为不同。

        // required: 属性要求必须由命令行传入
        // init: 属性要求必须赋值（没有传入则使用该类型默认值）
        // nullable: 属性允许为 null
        // list: 属性是一个集合
        // cli: 实际命令行参数是否传入

        // | required | init | nullable | list | 行为        | 解释                              |
        // | -------- | ---- | -------- | ---- | ----------- | --------------------------------- |
        // | 1        | _    | _        | _    | 抛异常      | 要求必须传入，没有传就抛异常      |
        // | 0        | 1    | 1        | _    | null        | 可空，没有传就赋值 null           |
        // | 0        | 1    | 0        | 1    | 空集合      | 集合永不为 null，没传就赋值空集合 |
        // | 0        | 1    | 0        | 0    | 默认值/空值 | 不可空，没有传就赋值默认值        |
        // | 0        | 0    | _        | _    | 保留初值    | 不要求必须或立即赋值的，保留初值  |
        //
        // [默认值/空值] 如果是值类型，则会赋值其默认值；如果是引用类型，目前只有一种情况，就是字符串，会赋值为空字符串 `""`。

        var toTarget = model.Type.GetGeneratedNotAbstractTypeName();
        var kind = model.Type.AsCommandValueKind();
        var isString = model.Type.SpecialType == SpecialType.System_String;
        var isList = (kind is CommandValueKind.List or CommandValueKind.Dictionary) && toTarget != "KeyValuePair";
        var fallback = (model.IsRequired, model.IsInitOnly, model.IsNullable, isList) switch
        {
            (true, _, _, _) => model switch
            {
                OptionalArgumentPropertyGeneratingModel option =>
                    $"throw new global::DotNetCampus.Cli.Exceptions.RequiredPropertyNotAssignedException($\"The command line arguments doesn't contain a required option '{option.GetOrdinalLongNames()[0]}'. Command line: {{commandLine}}\", \"{option.PropertyName}\")",
                PositionalArgumentPropertyGeneratingModel positionalArgument =>
                    $"throw new global::DotNetCampus.Cli.Exceptions.RequiredPropertyNotAssignedException($\"The command line arguments doesn't contain a required positional argument at index {positionalArgument.Index}. Command line: {{commandLine}}\", \"{positionalArgument.PropertyName}\")",
                _ => "",
            },
            (_, true, true, _) => "null",
            (_, true, false, true) => GenerateEmptyCollection(toTarget),
            (_, true, false, false) => isString
                ? "\"\""
                : $"default({model.Type.ToDisplayString()})",
            _ => "/* 非 init 属性，在下面单独赋值 */",
        };

        return !forDefault
            // 正常传入了命令行参数时的通用赋值。
            ? $"{model.PropertyName} = {GenerateReadArgument(model, toTarget)}{(fallback is "" ? "" : $" ?? {fallback}")},"
            // 未传命令行参数时，直接赋回退值。
            : $"{model.PropertyName} = {fallback},";
    }

    private static string GenerateEmptyCollection(string target) => target switch
    {
        "HashSet" => "new global::System.Collections.Generic.HashSet<string>()",
        "ReadOnlyCollection" => "new global::System.Collections.ObjectModel.ReadOnlyCollection<string>([])",
        "Dictionary" or "SortedDictionary" => $"new global::System.Collections.Generic.{target}<string, string>()",
        "ImmutableDictionary" or "ImmutableSortedDictionary" => $"global::System.Collections.Immutable.{target}<string, string>.Empty",
        "ImmutableArray" or "ImmutableList" or "ImmutableHashSet" or "ImmutableSortedSet" => $"global::System.Collections.Immutable.{target}<string>.Empty",
        _ => "[]",
    };

    private static string GenerateReadArgument(PropertyGeneratingModel model, string toTarget)
    {
        var name = model.PropertyName;
        return toTarget switch
        {
            "char" => $"{name}.ToChar()",
            "KeyValuePair" => $"{name}?.ToKeyValuePair()",
            "Array" => $"{name}?.ToArray()",
            "ReadOnlyCollection" => $"{name}?.AsReadOnly()",
            "Collection" => $"({name} is null ? null : new global::System.Collections.ObjectModel.Collection<string>({name}))",
            "SortedDictionary" => $"({name} is null ? null : new global::System.Collections.Generic.SortedDictionary<string, string>({name}))",
            "ImmutableArray" or "ImmutableList" or "ImmutableHashSet" or "ImmutableSortedSet" =>
                GenerateImmutableListValue(model, toTarget),
            "ImmutableDictionary" or "ImmutableSortedDictionary" =>
                $"({name} is null ? null : global::System.Collections.Immutable.{toTarget}.CreateRange({name}))",
            "Unknown" => $"{name}.ToUnknown()",
            _ => name,
        };
    }

    private static string GenerateImmutableListValue(PropertyGeneratingModel model, string target)
    {
        var name = model.PropertyName;
        var type = $"global::System.Collections.Immutable.{target}";
        var value = model.Type.SupportsImmutableCollectionExpression(target)
            ? $"({type}<string>)[..{name}]"
            : $"{type}.CreateRange({name})";
        return $"({name} is null ? ({type}<string>?)null : {value})";
    }

    private string GenerateSetProperty(PropertyGeneratingModel model, int modelIndex)
    {
        var toTarget = model.Type.GetGeneratedNotAbstractTypeName();
        var variablePrefix = model switch
        {
            RawArgumentPropertyGeneratingModel => "a",
            OptionalArgumentPropertyGeneratingModel => "o",
            PositionalArgumentPropertyGeneratingModel => "v",
            _ => "",
        };
        return $$"""
        if ({{GenerateReadArgument(model, toTarget)}} is { } {{variablePrefix}}{{modelIndex}})
        {
            result.{{model.PropertyName}} = {{variablePrefix}}{{modelIndex}};
        }
        """;
    }

    private string GenerateRawArgumentProperty(RawArgumentPropertyGeneratingModel model, bool forDefault)
    {
        if (forDefault)
        {
            return $"{model.PropertyName} = [],";
        }

        var assignment = $"{model.PropertyName} = (commandLine.CommandLineArguments as {model.Type.ToDisplayString()}) ?? [..commandLine.CommandLineArguments]";
        return model.IsRequiredOrInit
            ? $"{assignment},"
            : $"result.{assignment};";
    }

    private static IEnumerable<string> GenerateEnumParsers(CommandObjectGeneratingModel model)
    {
        var enumTypes = model.EnumerateEnumPropertyTypes();
        if (!enumTypes.Any())
        {
            yield break;
        }

        yield return """
/// <summary>
/// Checks whether <paramref name="input"/> matches the lowercase enum member name <paramref name="lowerName"/> of the same length.
/// </summary>
/// <remarks>
/// Uses per-character <see cref="char.ToLowerInvariant(char)"/> rather than <see cref="StringComparison.OrdinalIgnoreCase"/>
/// to preserve invariant lowercase semantics for Unicode characters (such as Greek final sigma).
/// </remarks>
private static bool __MatchesEnumName(ReadOnlySpan<char> input, string lowerName)
{
    for (var i = 0; i < input.Length; i++)
    {
        var c = input[i];
        if (c != lowerName[i] && char.ToLowerInvariant(c) != lowerName[i])
        {
            return false;
        }
    }
    return true;
}
""";

        foreach (var enumType in enumTypes)
        {
            yield return GenerateEnumParserCode(enumType);
        }
    }

    private static string GenerateEnumParserCode(ITypeSymbol enumType)
    {
        var typeName = enumType.ToGlobalDisplayString();
        var cases = enumType.GetMembers().OfType<IFieldSymbol>().Select(field =>
        {
            var lowerName = field.Name.ToLowerInvariant();
            return $"        {lowerName.Length} when __MatchesEnumName(value, \"{lowerName}\") => {typeName}.{field.Name},";
        });
        return $$"""
/// <summary>
/// Parses a value of the enum type <see cref="{{typeName}}"/>.
/// </summary>
private static {{typeName}} {{enumType.GetEnumParserName()}}(ReadOnlySpan<char> value)
{
    return value.Length switch
    {
{{string.Join("\n", cases)}}
        _ => throw new global::DotNetCampus.Cli.Exceptions.CommandLineParseValueException($"Cannot convert '{value.ToString()}' to enum type '{{enumType.ToDisplayString()}}'."),
    };
}
""";
    }
}

file static class Extensions
{
    public static string GetStringComparisonExpression(this OptionalArgumentPropertyGeneratingModel model)
    {
        return model.CaseSensitive switch
        {
            true => "global::System.StringComparison.Ordinal",
            false => "global::System.StringComparison.OrdinalIgnoreCase",
            null => "defaultComparison",
        };
    }

    public static TBuilder AddDefaultStringComparisonIfNeeded<TBuilder>(this TBuilder builder,
        IEnumerable<OptionalArgumentPropertyGeneratingModel> optionProperties)
        where TBuilder : IAllowStatements
    {
        var needStringComparison = optionProperties.Any(x => x.CaseSensitive is null);
        if (needStringComparison)
        {
            builder.AddRawStatement(
                """
                var defaultComparison = defaultCaseSensitive
                    ? global::System.StringComparison.Ordinal
                    : global::System.StringComparison.OrdinalIgnoreCase;
                """);
        }
        return builder;
    }
}
