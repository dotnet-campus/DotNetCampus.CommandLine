using DotNetCampus.CommandLine.Generators.Builders;
using DotNetCampus.CommandLine.Generators.Models;

namespace DotNetCampus.CommandLine.Generators.ModelBuilding;

/// <summary>
/// 生成位置参数的匹配方法体。
/// </summary>
internal static class PositionalArgumentMatchingEmitter
{
    private const string NoPositionalMatch = "return global::DotNetCampus.Cli.Utils.Parsers.PositionalArgumentValueMatch.NotMatch;";

    public static void EmitMatchPositionalArguments(MethodDeclarationSourceTextBuilder builder, CommandObjectGeneratingModel model)
    {
        var properties = model.PositionalArgumentProperties;
        var matchAllProperty = properties.FirstOrDefault(x => x.Index is 0 && x.Length is int.MaxValue);
        builder
            .Condition(properties.Count is 0, b => b
                .AddRawStatement("// 没有位置参数，无需匹配。")
                .AddRawStatement(NoPositionalMatch))
            .Condition(matchAllProperty is not null, b => b
                .AddRawStatement($"// 属性 {matchAllProperty!.PropertyName} 覆盖了所有位置参数，直接匹配。")
                .AddRawStatement(GeneratePositionalReturn(matchAllProperty.PropertyIndex)))
            .Otherwise(b => b
                .AddRawStatements(properties.Select(GenerateRangeCheck))
                .AddLineSeparator()
                .AddRawStatement(NoPositionalMatch))
            .EndCondition();
    }

    private static string GenerateRangeCheck(PositionalArgumentPropertyGeneratingModel model) => model.Length switch
    {
        <= 0 => $"// 属性 {model.PropertyName} 的范围不包含任何位置参数，无法匹配。",
        1 => $$"""
            if (argumentIndex is {{model.Index}})
            {
                {{GeneratePositionalReturn(model.PropertyIndex)}}
            }
            """,
        _ when (model.Index + model.Length) is <= 0 or int.MaxValue => $$"""
            if (argumentIndex >= {{model.Index}})
            {
                {{GeneratePositionalReturn(model.PropertyIndex)}}
            }
            """,
        _ => $$"""
            if (argumentIndex is >= {{model.Index}} and < {{model.Index + model.Length}})
            {
                {{GeneratePositionalReturn(model.PropertyIndex)}}
            }
            """,
    };

    private static string GeneratePositionalReturn(int propertyIndex) =>
        $"return new global::DotNetCampus.Cli.Utils.Parsers.PositionalArgumentValueMatch({propertyIndex}, global::DotNetCampus.Cli.Compiler.PositionalArgumentValueType.Normal);";
}
