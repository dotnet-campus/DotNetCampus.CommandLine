using DotNetCampus.CommandLine.Generators.Builders;
using DotNetCampus.CommandLine.Generators.Models;

namespace DotNetCampus.CommandLine.Generators.ModelBuilding;

/// <summary>
/// 编排单个命令对象创建器的完整源码生成（外层类型结构、解析状态布局与各功能区块）。
/// </summary>
internal static class CommandObjectBuilderCodeGenerator
{
    /// <summary>
    /// 普通命令对象启用嵌套栈上解析状态（<c>__ParseState</c>）的最大参数属性数（选项属性与位置参数属性之和）。
    /// </summary>
    private const int MaxStackArgumentCount = 16;

    private const string MatchLongSignature =
        "public global::DotNetCampus.Cli.Utils.Parsers.OptionValueMatch MatchLongOption(ReadOnlySpan<char> longOption, bool defaultCaseSensitive, global::DotNetCampus.Cli.CommandNamingPolicy namingPolicy)";

    private const string MatchShortSignature =
        "public global::DotNetCampus.Cli.Utils.Parsers.OptionValueMatch MatchShortOption(ReadOnlySpan<char> shortOption, bool defaultCaseSensitive)";

    private const string MatchPositionSignature =
        "public global::DotNetCampus.Cli.Utils.Parsers.PositionalArgumentValueMatch MatchPositionalArguments(ReadOnlySpan<char> value, int argumentIndex)";

    private const string AssignSignature =
        "public void AssignPropertyValue(int propertyIndex, ReadOnlySpan<char> key, ReadOnlySpan<char> value, string? originalValue)";

    public static string Generate(CommandObjectGeneratingModel model)
    {
        var builder = new SourceTextBuilder(model.Namespace)
            .Using("System")
            .Using("DotNetCampus.Cli.Compiler")
            .AddTypeDeclaration(GenerateBuilderTypeDeclarationLine(model), t => EmitBuilderTypeBody(t, model));
        return builder.ToString();
    }

    private static void EmitBuilderTypeBody(TypeDeclarationSourceTextBuilder builder, CommandObjectGeneratingModel model)
    {
        // 未显式启用 ExperimentalUseFullStackParser 的普通命令对象：
        // - 参数属性数不超过 MaxStackArgumentCount 时，将解析字段下沉到私有结构体 __ParseState，
        //   由 __Create 直接创建局部解析状态并配合泛型解析器完成解析，避免创建器的堆分配与接口分派；
        // - 超过阈值时继续将字段留在外层 class 上并共享接口解析路径，避免大栈帧和额外的泛型特化；
        // - 外层创建器始终保留 class 形态，以兼容既有的公开类型签名及通过实例调用 Build / ICommandObjectBuilder 的用法。
        var useNestedParseState = !model.UseFullStackParser && model.TotalArgumentPropertyCount <= MaxStackArgumentCount;

        builder
            .WithSummaryComment($"""辅助 <see cref="{model.CommandObjectType.ToUsingString()}"/> 生成命令行选项、子命令或处理函数的创建。""")
            .AddRawMembers(GenerateCommandNameGroupField(model));
        CommandHelpMetadataEmitter.EmitMetadataType(builder, model);
        builder
            .AddRawText(GenerateEntryMethods(model, useNestedParseState))
            .AddMethodDeclaration(
                $"private static {model.CommandObjectType.ToUsingString()} BuildDefault(global::DotNetCampus.Cli.CommandLine commandLine)",
                m =>
                {
                    m.WithSummaryComment("按空参数规则创建默认命令对象，或在存在必填参数时报告错误。");
                    ObjectConstructionEmitter.EmitBuildDefault(m, model);
                });

        if (useNestedParseState)
        {
            EmitNestedParseStateDelegation(builder, model);
        }
        else
        {
            EmitParserMembers(builder, model, useNestedParseState: false);
        }
    }

    private static void EmitNestedParseStateDelegation(TypeDeclarationSourceTextBuilder builder, CommandObjectGeneratingModel model)
    {
        builder
            .AddRawText("private __ParseState _state;")
            .AddMethodDeclaration(MatchLongSignature, m => m.AddRawStatement("return _state.MatchLongOption(longOption, defaultCaseSensitive, namingPolicy);"))
            .AddMethodDeclaration(MatchShortSignature, m => m.AddRawStatement("return _state.MatchShortOption(shortOption, defaultCaseSensitive);"))
            .AddMethodDeclaration(MatchPositionSignature, m => m.AddRawStatement("return _state.MatchPositionalArguments(value, argumentIndex);"))
            .AddMethodDeclaration(AssignSignature, m => m.AddRawStatement("_state.AssignPropertyValue(propertyIndex, key, value, originalValue);"))
            .AddTypeDeclaration(
                "private struct __ParseState : global::DotNetCampus.Cli.Compiler.ICommandObjectBuilder",
                state => EmitParserMembers(state, model, useNestedParseState: true));
    }

    private static void EmitParserMembers(TypeDeclarationSourceTextBuilder builder, CommandObjectGeneratingModel model, bool useNestedParseState)
    {
        builder
            .AddRawMembers(ObjectConstructionEmitter.GenerateBackingFields(model))
            .AddRawText(GenerateBuildParsedMethod(model, useNestedParseState))
            .AddMethodDeclaration(MatchLongSignature, m => OptionMatchingEmitter.EmitMatchLongOption(m, model))
            .AddMethodDeclaration(MatchShortSignature, m => OptionMatchingEmitter.EmitMatchShortOption(m, model))
            .AddMethodDeclaration(MatchPositionSignature, m => PositionalArgumentMatchingEmitter.EmitMatchPositionalArguments(m, model))
            .AddMethodDeclaration(AssignSignature, m => ObjectConstructionEmitter.EmitAssignPropertyValue(m, model))
            .AddMethodDeclaration(
                $"private {model.CommandObjectType.ToUsingString()} BuildCore(global::DotNetCampus.Cli.CommandLine commandLine)",
                m =>
                {
                    m.WithSummaryComment("将当前已解析的字段状态转换为最终命令对象实例。");
                    ObjectConstructionEmitter.EmitBuildCore(m, model);
                })
            .AddRawMembers(EnumParserEmitter.GenerateEnumParsers(model));
    }

    private static string GenerateBuilderTypeDeclarationLine(CommandObjectGeneratingModel model)
    {
        var modifier = model.IsPublic ? "public" : "internal";
        return model.UseFullStackParser
            ? $"{modifier} partial struct {model.GetBuilderTypeName()}() : global::DotNetCampus.Cli.Compiler.ICommandObjectBuilder"
            : $"{modifier} sealed class {model.GetBuilderTypeName()} : global::DotNetCampus.Cli.Compiler.ICommandObjectBuilder";
    }

    private static string GenerateCommandNameGroupField(CommandObjectGeneratingModel model)
    {
        var ordinalName = model.CommandNames;
        var pascalCaseName = model.GetPascalCaseCommandNames();
        var value = string.IsNullOrWhiteSpace(ordinalName)
            ? "default"
            : $"new global::DotNetCampus.Cli.Compiler.NamingPolicyNameGroup({ordinalName.ToStringLiteral()}, {pascalCaseName.ToStringLiteral()})";
        return $"public static readonly global::DotNetCampus.Cli.Compiler.NamingPolicyNameGroup CommandNameGroup = {value};";
    }

    /// <summary>
    /// 生成命令对象的创建入口（静态 <c>__Create</c> 与实例 <c>Build</c>）。
    /// </summary>
    /// <remarks>
    /// <c>__Create</c> 供拦截器和 <c>Metadata</c> 调用，每次创建独立状态，空参数时跳过状态实例化；
    /// <c>Build</c> 沿用当前实例通过 <c>ICommandObjectBuilder</c> 已写入的解析状态。
    /// </remarks>
    private static string GenerateEntryMethods(CommandObjectGeneratingModel model, bool useNestedParseState)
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

    private static string GenerateBuildParsedMethod(CommandObjectGeneratingModel model, bool useNestedParseState)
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
}
