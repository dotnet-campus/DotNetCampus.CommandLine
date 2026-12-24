using DotNetCampus.CommandLine.Generators.Builders;
using DotNetCampus.CommandLine.Generators.Models;
using Microsoft.CodeAnalysis;

namespace DotNetCampus.CommandLine.Generators.ModelBuilding;

/// <summary>
/// 生成解析字段声明、<c>AssignPropertyValue</c> 以及命令对象构造代码（<c>BuildCore</c> 与 <c>BuildDefault</c>）。
/// </summary>
internal static class ObjectConstructionEmitter
{
    public static IEnumerable<string> GenerateBackingFields(CommandObjectGeneratingModel model) =>
        model.EnumerateDistinctArgumentProperties()
            .Select(p => $"private {p.Binding.FieldType} {p.PropertyName};");

    public static void EmitAssignPropertyValue(MethodDeclarationSourceTextBuilder builder, CommandObjectGeneratingModel model)
    {
        builder
            .Condition(model.HasArgumentProperties, b => b
                .AddBracketScope("switch (propertyIndex)", s => s
                    .AddRawStatements(model.EnumerateDistinctArgumentProperties().Select(GenerateAssignCase))))
            .Otherwise(b => b.AddRawStatement("// 没有可赋值的属性。"))
            .EndCondition();
    }

    public static void EmitBuildCore(MethodDeclarationSourceTextBuilder builder, CommandObjectGeneratingModel model)
    {
        var initRaw = model.RawArgumentsProperties.Where(x => x.IsRequiredOrInit);
        var initOptions = model.OptionProperties.Where(x => x.IsRequiredOrInit);
        var initPositionals = model.PositionalArgumentProperties.Where(x => x.IsRequiredOrInit);
        var setRaw = model.RawArgumentsProperties.Where(x => !x.IsRequiredOrInit);
        var setOptions = model.OptionProperties.Where(x => !x.IsRequiredOrInit);
        var setPositionals = model.PositionalArgumentProperties.Where(x => !x.IsRequiredOrInit);

        builder
            .AddBracketScope($"var result = new {model.CommandObjectType.ToUsingString()}", "{", "};", c => c
                .EmitPropertyGroup("1. [RawArguments]", "to be initialized", initRaw.Select(GenerateRawArgumentsInit))
                .AddLineSeparator()
                .EmitPropertyGroup("2. [Option]", "to be initialized", initOptions.Select(GenerateParsedInitProperty))
                .AddLineSeparator()
                .EmitPropertyGroup("3. [Value]", "to be initialized", initPositionals.Select(GenerateParsedInitProperty)))
            .AddLineSeparator()
            .EmitPropertyGroup("1. [RawArguments]", "to be assigned", setRaw.Select(GenerateRawArgumentsSet))
            .AddLineSeparator()
            .EmitPropertyGroup("2. [Option]", "to be assigned", setOptions.Select(GenerateSetProperty))
            .AddLineSeparator()
            .EmitPropertyGroup("3. [Value]", "to be assigned", setPositionals.Select(GenerateSetProperty))
            .AddLineSeparator()
            .AddRawStatement("return result;");
    }

    public static void EmitBuildDefault(MethodDeclarationSourceTextBuilder builder, CommandObjectGeneratingModel model)
    {
        if (model.OptionProperties.Any(x => x.IsRequired) || model.PositionalArgumentProperties.Any(x => x.IsRequired))
        {
            builder.AddRawStatement("""
                throw new global::DotNetCampus.Cli.Exceptions.RequiredPropertyNotAssignedException($"The command line arguments doesn't contain any required option or positional argument. Command line: {commandLine}", null!);
                """);
            return;
        }

        builder
            .AddBracketScope($"var result = new {model.CommandObjectType.ToUsingString()}", "{", "};", c => c
                .AddRawStatements(model.RawArgumentsProperties.Where(x => x.IsRequiredOrInit).Select(GenerateRawArgumentsDefaultInit))
                .AddLineSeparator()
                .AddRawStatements(model.OptionProperties.Where(x => x.IsRequiredOrInit).Select(GenerateDefaultInitProperty))
                .AddLineSeparator()
                .AddRawStatements(model.PositionalArgumentProperties.Where(x => x.IsRequiredOrInit).Select(GenerateDefaultInitProperty)))
            .AddRawStatement("return result;");
    }

    private static string GenerateAssignCase(ArgumentPropertyGeneratingModel model)
    {
        return $"""
            case {model.PropertyIndex}:
                {model.Binding.AssignStatement}
                break;
            """;
    }

    private static string GenerateParsedInitProperty(ArgumentPropertyGeneratingModel model)
    {
        var fallback = GenerateInitFallback(model);
        return $"{model.PropertyName} = {model.Binding.ReadExpression}{(fallback is "" ? "" : $" ?? {fallback}")},";
    }

    private static string GenerateDefaultInitProperty(ArgumentPropertyGeneratingModel model)
    {
        return $"{model.PropertyName} = {GenerateInitFallback(model)},";
    }

    /// <summary>
    /// 生成 <c>required</c> 或 <c>init</c> 属性在命令行未传入参数时的回退表达式。
    /// </summary>
    /// <remarks>
    /// 普通 <c>set</c> 属性不会进入对象初始化器，仅在解析到值时才赋值，从而保留属性自身声明的初值。
    /// </remarks>
    private static string GenerateInitFallback(ArgumentPropertyGeneratingModel model)
    {
        if (model.IsRequired)
        {
            return GenerateRequiredMissingThrow(model);
        }

        if (model.IsNullable)
        {
            return "null";
        }

        if (model.Binding.EmptyCollectionExpression is { } empty)
        {
            return empty;
        }

        return model.Type.SpecialType == SpecialType.System_String ? "\"\"" : $"default({model.Type.ToDisplayString()})";
    }

    private static string GenerateRequiredMissingThrow(ArgumentPropertyGeneratingModel model) => model switch
    {
        OptionalArgumentPropertyGeneratingModel option =>
            $"throw new global::DotNetCampus.Cli.Exceptions.RequiredPropertyNotAssignedException($\"The command line arguments doesn't contain a required option '{option.OrdinalLongNames[0]}'. Command line: {{commandLine}}\", \"{option.PropertyName}\")",
        PositionalArgumentPropertyGeneratingModel positional =>
            $"throw new global::DotNetCampus.Cli.Exceptions.RequiredPropertyNotAssignedException($\"The command line arguments doesn't contain a required positional argument at index {positional.Index}. Command line: {{commandLine}}\", \"{positional.PropertyName}\")",
        _ => "",
    };

    private static string GenerateSetProperty(ArgumentPropertyGeneratingModel model, int modelIndex)
    {
        var variablePrefix = model switch
        {
            OptionalArgumentPropertyGeneratingModel => "o",
            PositionalArgumentPropertyGeneratingModel => "v",
            _ => "",
        };
        return $$"""
            if ({{model.Binding.ReadExpression}} is { } {{variablePrefix}}{{modelIndex}})
            {
                result.{{model.PropertyName}} = {{variablePrefix}}{{modelIndex}};
            }
            """;
    }

    private static string GenerateRawArgumentsDefaultInit(RawArgumentPropertyGeneratingModel model) =>
        $"{model.PropertyName} = [],";

    private static string GenerateRawArgumentsInit(RawArgumentPropertyGeneratingModel model) =>
        $"{model.PropertyName} = (commandLine.CommandLineArguments as {model.Type.ToDisplayString()}) ?? [..commandLine.CommandLineArguments],";

    private static string GenerateRawArgumentsSet(RawArgumentPropertyGeneratingModel model) =>
        $"result.{model.PropertyName} = (commandLine.CommandLineArguments as {model.Type.ToDisplayString()}) ?? [..commandLine.CommandLineArguments];";

    private static TBuilder EmitPropertyGroup<TBuilder>(
        this TBuilder builder,
        string label,
        string emptyAction,
        IEnumerable<string> statements)
        where TBuilder : IAllowStatements
    {
        var list = statements.ToList();
        return builder
            .Condition(list.Count is 0, b => b.AddRawStatement($"// {label}: none {emptyAction}."))
            .Otherwise(b => b
                .AddRawStatement($"// {label}")
                .AddRawStatements(list))
            .EndCondition();
    }
}
