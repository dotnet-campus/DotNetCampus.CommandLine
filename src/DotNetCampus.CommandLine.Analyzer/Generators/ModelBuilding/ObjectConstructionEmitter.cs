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
            .Select(p => $"private {PropertyBinding.Create(p).FieldType} {p.PropertyName};");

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
        var initRaw = model.RawArgumentsProperties.Where(x => x.IsRequiredOrInit).ToList();
        var initOptions = model.OptionProperties.Where(x => x.IsRequiredOrInit).ToList();
        var initPositionals = model.PositionalArgumentProperties.Where(x => x.IsRequiredOrInit).ToList();
        var setRaw = model.RawArgumentsProperties.Where(x => !x.IsRequiredOrInit).ToList();
        var setOptions = model.OptionProperties.Where(x => !x.IsRequiredOrInit).ToList();
        var setPositionals = model.PositionalArgumentProperties.Where(x => !x.IsRequiredOrInit).ToList();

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
        var initRaw = model.RawArgumentsProperties.Where(x => x.IsRequiredOrInit).ToList();
        var initOptions = model.OptionProperties.Where(x => x.IsRequiredOrInit).ToList();
        var initPositionals = model.PositionalArgumentProperties.Where(x => x.IsRequiredOrInit).ToList();

        if (initOptions.Any(x => x.IsRequired) || initPositionals.Any(x => x.IsRequired))
        {
            builder.AddRawStatement("""
                throw new global::DotNetCampus.Cli.Exceptions.RequiredPropertyNotAssignedException($"The command line arguments doesn't contain any required option or positional argument. Command line: {commandLine}", null!);
                """);
            return;
        }

        builder
            .AddBracketScope($"var result = new {model.CommandObjectType.ToUsingString()}", "{", "};", c => c
                .Condition(initRaw.Count is 0, b => b.Ignore())
                .Otherwise(b => b.AddRawStatements(initRaw.Select(GenerateRawArgumentsDefaultInit)))
                .EndCondition()
                .AddLineSeparator()
                .Condition(initOptions.Count is 0, b => b.Ignore())
                .Otherwise(b => b.AddRawStatements(initOptions.Select(GenerateDefaultInitProperty)))
                .EndCondition()
                .AddLineSeparator()
                .Condition(initPositionals.Count is 0, b => b.Ignore())
                .Otherwise(b => b.AddRawStatements(initPositionals.Select(GenerateDefaultInitProperty)))
                .EndCondition())
            .AddRawStatement("return result;");
    }

    private static string GenerateAssignCase(ArgumentPropertyGeneratingModel model)
    {
        var binding = PropertyBinding.Create(model);
        return $"""
            case {model.PropertyIndex}:
                {binding.AssignStatement}
                break;
            """;
    }

    private static string GenerateParsedInitProperty(ArgumentPropertyGeneratingModel model)
    {
        var binding = PropertyBinding.Create(model);
        var fallback = GenerateInitFallback(model, binding);
        return $"{model.PropertyName} = {binding.ReadExpression}{(fallback is "" ? "" : $" ?? {fallback}")},";
    }

    private static string GenerateDefaultInitProperty(ArgumentPropertyGeneratingModel model)
    {
        var binding = PropertyBinding.Create(model);
        return $"{model.PropertyName} = {GenerateInitFallback(model, binding)},";
    }

    private static string GenerateInitFallback(ArgumentPropertyGeneratingModel model, PropertyBinding binding)
    {
        // 当命令行中未传入参数时，按 (required, init, nullable, isCollection) 规则决定回退行为：
        // - required: 抛出 RequiredPropertyNotAssignedException
        // - init & nullable: 赋值 null
        // - init & !nullable & collection: 赋值空集合（集合永不为 null）
        // - init & !nullable & !collection: 字符串赋值 ""，值类型赋值 default(T)
        var isString = model.Type.SpecialType == SpecialType.System_String;
        return (model.IsRequired, model.IsInitOnly, model.IsNullable, binding.IsCollection) switch
        {
            (true, _, _, _) => GenerateRequiredMissingThrow(model),
            (_, true, true, _) => "null",
            (_, true, false, true) => binding.EmptyCollectionExpression!,
            (_, true, false, false) => isString ? "\"\"" : $"default({model.Type.ToDisplayString()})",
            _ => "/* 非 init 属性，在下面单独赋值 */",
        };
    }

    private static string GenerateRequiredMissingThrow(ArgumentPropertyGeneratingModel model) => model switch
    {
        OptionalArgumentPropertyGeneratingModel option =>
            $"throw new global::DotNetCampus.Cli.Exceptions.RequiredPropertyNotAssignedException($\"The command line arguments doesn't contain a required option '{option.GetOrdinalLongNames()[0]}'. Command line: {{commandLine}}\", \"{option.PropertyName}\")",
        PositionalArgumentPropertyGeneratingModel positional =>
            $"throw new global::DotNetCampus.Cli.Exceptions.RequiredPropertyNotAssignedException($\"The command line arguments doesn't contain a required positional argument at index {positional.Index}. Command line: {{commandLine}}\", \"{positional.PropertyName}\")",
        _ => "",
    };

    private static string GenerateSetProperty(ArgumentPropertyGeneratingModel model, int modelIndex)
    {
        var binding = PropertyBinding.Create(model);
        var variablePrefix = model switch
        {
            OptionalArgumentPropertyGeneratingModel => "o",
            PositionalArgumentPropertyGeneratingModel => "v",
            _ => "",
        };
        return $$"""
            if ({{binding.ReadExpression}} is { } {{variablePrefix}}{{modelIndex}})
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
