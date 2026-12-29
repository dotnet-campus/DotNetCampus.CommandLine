using DotNetCampus.CommandLine.Generators.Builders;
using DotNetCampus.CommandLine.Generators.Models;

namespace DotNetCampus.CommandLine.Generators.ModelBuilding;

/// <summary>
/// 生成长选项与短选项的匹配方法体。
/// </summary>
internal static class OptionMatchingEmitter
{
    private const string NoOptionMatch = "return global::DotNetCampus.Cli.Utils.Parsers.OptionValueMatch.NotMatch;";
    private const string OrdinalComparison = "global::System.StringComparison.Ordinal";
    private const string IgnoreCaseComparison = "global::System.StringComparison.OrdinalIgnoreCase";

    /// <summary>
    /// 生成长选项匹配方法体。
    /// </summary>
    /// <remarks>
    /// 热路径在支持原样命名策略（<c>Ordinal</c>）时直接通过 <c>switch</c> 做精确匹配；
    /// 未命中或不支持原样命名策略时，再进入静态局部函数 <c>MatchFallback</c> 执行不区分大小写的原样匹配与 <c>PascalCase</c> 匹配，
    /// 以减少常规路径的首次 JIT 编译开销与机器码体积，同时保留各命名策略与别名冲突时的匹配优先级。
    /// </remarks>
    public static void EmitMatchLongOption(MethodDeclarationSourceTextBuilder builder, CommandObjectGeneratingModel model)
    {
        var options = model.OptionProperties;
        if (options.Count == 0)
        {
            builder.AddRawStatement(NoOptionMatch);
            return;
        }

        var (ordinal, pascal) = CollectLongOptionNames(options);
        builder
            .AddRawStatement("var supportsOrdinal = namingPolicy.SupportsOrdinal();")
            .AddBracketScope("if (supportsOrdinal)", s => s
                .AddBracketScope("switch (longOption)", c => c
                    .AddRawStatements(ordinal.Select(x => GenerateOptionCase(x.Option, x.Name)))))
            .AddRawStatement("return MatchFallback(longOption, defaultCaseSensitive, supportsOrdinal, namingPolicy.SupportsPascalCase());")
            .AddLineSeparator()
            .AddBracketScope(
                "static global::DotNetCampus.Cli.Utils.Parsers.OptionValueMatch MatchFallback(ReadOnlySpan<char> longOption, bool defaultCaseSensitive, bool supportsOrdinal, bool supportsPascalCase)",
                f => EmitLongOptionFallback(f, ordinal, pascal));
    }

    /// <summary>
    /// 生成短选项匹配方法体：先通过 <c>switch</c> 执行精确匹配，再仅为非显式区分大小写的选项生成不区分大小写的回退比较。
    /// </summary>
    public static void EmitMatchShortOption(MethodDeclarationSourceTextBuilder builder, CommandObjectGeneratingModel model)
    {
        var names = model.OptionProperties
            .SelectMany(x => x.ShortNames.Select(name => (Option: x, Name: name)))
            .ToArray();
        if (names.Length > 0)
        {
            builder.AddBracketScope("switch (shortOption)", s => s
                .AddRawStatements(names.Select(x => GenerateOptionCase(x.Option, x.Name))));
            EmitIgnoreCaseChecks(builder, "shortOption", names);
        }
        builder.AddRawStatement(NoOptionMatch);
    }

    private static (List<(OptionalArgumentPropertyGeneratingModel Option, string Name)> Ordinal, List<OptionCheck> Pascal)
        CollectLongOptionNames(IReadOnlyList<OptionalArgumentPropertyGeneratingModel> options)
    {
        var ordinal = new List<(OptionalArgumentPropertyGeneratingModel Option, string Name)>();
        var pascal = new List<OptionCheck>();
        foreach (var option in options)
        {
            var names = option.OrdinalLongNames;
            foreach (var name in names)
            {
                ordinal.Add((option, name));
            }
            foreach (var name in option.PascalCaseLongNames)
            {
                var guard = GetPascalCaseGuard(names, name, option.CaseSensitive);
                pascal.Add(new OptionCheck(option, name, GetStringComparisonExpression(option), guard));
            }
        }
        return (ordinal, pascal);
    }

    private static void EmitLongOptionFallback<TBuilder>(
        TBuilder builder,
        IReadOnlyList<(OptionalArgumentPropertyGeneratingModel Option, string Name)> ordinal,
        IReadOnlyList<OptionCheck> pascal)
        where TBuilder : IAllowStatements
    {
        if (ordinal.Any(x => x.Option.CaseSensitive != true))
        {
            builder.AddBracketScope("if (supportsOrdinal)", s => EmitIgnoreCaseChecks(s, "longOption", ordinal));
        }
        builder.AddBracketScope("if (supportsPascalCase)", s =>
        {
            EmitDefaultStringComparisonIfNeeded(s, pascal.Select(x => x.Option));
            EmitChecks(s, "longOption", pascal);
        });
        builder.AddRawStatement(NoOptionMatch);
    }

    /// <summary>
    /// 计算 <c>PascalCase</c> 名称匹配前可附加的守卫条件，用于跳过已被同一选项原样名称覆盖的重复比较。
    /// </summary>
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

    private static void EmitIgnoreCaseChecks<TBuilder>(
        TBuilder builder,
        string input,
        IEnumerable<(OptionalArgumentPropertyGeneratingModel Option, string Name)> names)
        where TBuilder : IAllowStatements
    {
        // 显式区分大小写的选项已由前置精确 switch 覆盖，此处仅为未显式要求区分大小写的选项生成回退比较。
        var checks = names
            .Where(x => x.Option.CaseSensitive != true)
            .Select(x => new OptionCheck(x.Option, x.Name, IgnoreCaseComparison, x.Option.CaseSensitive is null ? "!defaultCaseSensitive" : null))
            .ToArray();
        EmitChecks(builder, input, checks);
    }

    private static void EmitChecks<TBuilder>(TBuilder builder, string input, IReadOnlyList<OptionCheck> checks)
        where TBuilder : IAllowStatements
    {
        // 仅合并相邻的相同条件，避免改变名称冲突时的匹配优先级。
        for (var i = 0; i < checks.Count;)
        {
            var guard = checks[i].Guard;
            if (guard is null)
            {
                builder.AddRawStatement(GenerateCheck(input, checks[i++]));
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
                    s.AddRawStatement(GenerateCheck(input, checks[j]));
                }
            });
        }
    }

    private static void EmitDefaultStringComparisonIfNeeded<TBuilder>(
        TBuilder builder,
        IEnumerable<OptionalArgumentPropertyGeneratingModel> optionProperties)
        where TBuilder : IAllowStatements
    {
        if (optionProperties.Any(x => x.CaseSensitive is null))
        {
            builder.AddRawStatement($"""
                var defaultComparison = defaultCaseSensitive
                    ? {OrdinalComparison}
                    : {IgnoreCaseComparison};
                """);
        }
    }

    private static string GetStringComparisonExpression(OptionalArgumentPropertyGeneratingModel model) => model.CaseSensitive switch
    {
        true => OrdinalComparison,
        false => IgnoreCaseComparison,
        null => "defaultComparison",
    };

    private static string GenerateCheck(string input, OptionCheck check) => $$"""
        if ({{input}}.Equals({{check.Name.ToStringLiteral()}}.AsSpan(), {{check.Comparison}}))
        {
            {{GenerateOptionReturn(check.Option)}}
        }
        """;

    private static string GenerateOptionCase(OptionalArgumentPropertyGeneratingModel option, string name) => $"""
        case {name.ToStringLiteral()}:
            {GenerateOptionReturn(option)}
        """;

    private static string GenerateOptionReturn(OptionalArgumentPropertyGeneratingModel option) =>
        $"return new global::DotNetCampus.Cli.Utils.Parsers.OptionValueMatch({option.PropertyIndex}, {option.Type.AsCommandValueKind().ToCommandValueTypeName()});";

    private readonly record struct OptionCheck(OptionalArgumentPropertyGeneratingModel Option, string Name, string Comparison, string? Guard);
}
