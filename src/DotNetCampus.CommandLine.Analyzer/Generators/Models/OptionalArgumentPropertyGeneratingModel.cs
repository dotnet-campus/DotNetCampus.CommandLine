using DotNetCampus.Cli.Compiler;
using DotNetCampus.Cli.Utils;
using DotNetCampus.CommandLine.Utils.CodeAnalysis;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace DotNetCampus.CommandLine.Generators.Models;

internal sealed record OptionalArgumentPropertyGeneratingModel : ArgumentPropertyGeneratingModel
{
    private OptionalArgumentPropertyGeneratingModel(IPropertySymbol propertySymbol) : base(propertySymbol)
    {
    }

    /// <summary>
    /// 获取开发者定义的短选项名称列表（已去重），按定义顺序返回。
    /// </summary>
    public required IReadOnlyList<string> ShortNames { get; init; }

    /// <summary>
    /// 获取开发者定义的长选项名称列表，按定义顺序返回。<br/>
    /// 如果没有定义，则返回 kebab-case 风格的属性名作为默认名称；
    /// 如果有定义，无论定义了什么，都视其为 kebab-case 风格的名称。
    /// </summary>
    public required IReadOnlyList<string> OrdinalLongNames { get; init; }

    /// <summary>
    /// 获取转换后的 PascalCase 风格长选项名称列表（已去重），按定义顺序返回。<br/>
    /// 如果没有定义长名称，则直接使用原属性名以保留缩写的大小写。
    /// </summary>
    public required IReadOnlyList<string> PascalCaseLongNames { get; init; }

    public required bool? CaseSensitive { get; init; }

    public required string? ValueName { get; init; }

    public required string? Description { get; init; }

    public static OptionalArgumentPropertyGeneratingModel? TryParse(IPropertySymbol propertySymbol)
    {
        var optionAttribute = propertySymbol.GetAttributes().FirstOrDefault(a => a.AttributeClass!.IsAttributeOf<OptionAttribute>());
        if (optionAttribute is null)
        {
            return null;
        }

        List<string> shortNames = [];
        List<string> longNames = [];

        if (optionAttribute.ConstructorArguments.Length is 0)
        {
            // 没有构造函数参数时，不设置任何名称。
        }
        else if (optionAttribute.ConstructorArguments.Length is 1)
        {
            // 只有一个构造函数参数时，要么是短名称（一定是字符），要么是长名称（一定是字符串）。
            var arg = optionAttribute.ConstructorArguments[0];
            if (arg.Type?.SpecialType is SpecialType.System_Char)
            {
                var shortName = arg.Value?.ToString();
                if (!string.IsNullOrEmpty(shortName))
                {
                    shortNames.Add(shortName!);
                }
            }
            else if (arg.Type?.SpecialType is SpecialType.System_String)
            {
                var longName = arg.Value?.ToString();
                if (!string.IsNullOrEmpty(longName))
                {
                    longNames.Add(longName!);
                }
            }
        }
        else if (optionAttribute.ConstructorArguments.Length is 2)
        {
            // 有两个构造函数参数时，第一个参数是短名称（字符、字符串、字符串数组），第二个参数是长名称（字符串、字符串数组）。
            var shortArg = optionAttribute.ConstructorArguments[0];
            if (shortArg.Type?.SpecialType is SpecialType.System_Char)
            {
                var shortName = shortArg.Value?.ToString();
                if (!string.IsNullOrEmpty(shortName))
                {
                    shortNames.Add(shortName!);
                }
            }
            else if (shortArg.Type?.SpecialType is SpecialType.System_String)
            {
                var shortName = shortArg.Value?.ToString();
                if (!string.IsNullOrEmpty(shortName))
                {
                    shortNames.Add(shortName!);
                }
            }
            else if (shortArg.Kind is TypedConstantKind.Array)
            {
                foreach (var value in shortArg.Values)
                {
                    var shortName = value.Value?.ToString();
                    if (!string.IsNullOrEmpty(shortName) && !shortNames.Contains(shortName, StringComparer.Ordinal))
                    {
                        shortNames.Add(shortName!);
                    }
                }
            }
            var longArg = optionAttribute.ConstructorArguments[1];
            if (longArg.Type?.SpecialType is SpecialType.System_String)
            {
                var longName = longArg.Value?.ToString();
                if (!string.IsNullOrEmpty(longName))
                {
                    longNames.Add(longName!);
                }
            }
            else if (longArg.Kind is TypedConstantKind.Array)
            {
                foreach (var value in longArg.Values)
                {
                    var longName = value.Value?.ToString();
                    if (!string.IsNullOrEmpty(longName) && !longNames.Contains(longName, StringComparer.Ordinal))
                    {
                        longNames.Add(longName!);
                    }
                }
            }
        }

        var caseSensitive = optionAttribute.NamedArguments.FirstOrDefault(a => a.Key == nameof(OptionAttribute.CaseSensitive)).Value.Value?.ToString();
        var description = optionAttribute.NamedArguments.FirstOrDefault(a => a.Key == nameof(CommandLineAttribute.Description)).Value.Value?.ToString();
        var valueName = optionAttribute.NamedArguments.FirstOrDefault(a => a.Key == nameof(OptionAttribute.ValueName)).Value.Value?.ToString();

        return new OptionalArgumentPropertyGeneratingModel(propertySymbol)
        {
            ShortNames = shortNames,
            // 未指定长名称时，PascalCase 策略直接使用原属性名，保留缩写的大小写。
            OrdinalLongNames = longNames.Count == 0 ? [NamingHelper.MakeKebabCase(propertySymbol.Name)] : longNames,
            PascalCaseLongNames = longNames.Count == 0
                ? [propertySymbol.Name]
                : longNames.Select(NamingHelper.MakePascalCase).Distinct(StringComparer.Ordinal).ToArray(),
            CaseSensitive = caseSensitive is not null && bool.TryParse(caseSensitive, out var result) ? result : null,
            Description = description,
            ValueName = valueName,
        };
    }
}

internal static class OptionalArgumentPropertyGeneratingModelExtensions
{
    public static (string? Name, Location? propertySymbol) FindFirstDuplicateName(this IReadOnlyList<OptionalArgumentPropertyGeneratingModel> models)
    {
        var shortNames = new HashSet<string>();
        var longNames = new HashSet<string>();
        foreach (var model in models)
        {
            foreach (var shortName in model.ShortNames)
            {
                if (!shortNames.Add(shortName))
                {
                    return (shortName, model.PropertySymbol.FindDuplicateNameLocation(shortName));
                }
            }

            foreach (var longName in model.OrdinalLongNames)
            {
                if (!longNames.Add(longName))
                {
                    return (longName, model.PropertySymbol.FindDuplicateNameLocation(longName));
                }
            }
        }
        return (null, null);
    }

    private static Location? FindDuplicateNameLocation(this IPropertySymbol propertySymbol, string name)
    {
        var optionAttribute = propertySymbol.GetAttributes().FirstOrDefault(a => a.AttributeClass!.IsAttributeOf<OptionAttribute>())!;

        // 有两个构造函数参数时，第一个参数是短名称（字符、字符串、字符串数组），第二个参数是长名称（字符串、字符串数组）。
        foreach (var argument in optionAttribute.ConstructorArguments.EnumerateDefinedNames())
        {
            if (argument.Type?.SpecialType is SpecialType.System_Char)
            {
                var definedName = argument.Value?.ToString();
                if (definedName == name)
                {
                    return optionAttribute.ApplicationSyntaxReference?.GetSyntax().DescendantNodes()
                        .OfType<AttributeArgumentSyntax>()
                        .FirstOrDefault(x => x.Expression.ToString().Contains($"'{name}'"))?.GetLocation()!;
                }
            }
            else if (argument.Type?.SpecialType is SpecialType.System_String)
            {
                var definedName = argument.Value?.ToString();
                if (definedName == name)
                {
                    return optionAttribute.ApplicationSyntaxReference?.GetSyntax().DescendantNodes()
                        .OfType<AttributeArgumentSyntax>()
                        .FirstOrDefault(x => x.Expression switch
                        {
                            InvocationExpressionSyntax s => x.ToString().Contains($"nameof({name})"),
                            _ => x.ToString().Contains($"\"{name}\""),
                        })?.GetLocation()!;
                }
            }
        }

        return null;
    }

    private static IEnumerable<TypedConstant> EnumerateDefinedNames(this IEnumerable<TypedConstant> arguments)
    {
        foreach (var argument in arguments)
        {
            if (argument.Kind is TypedConstantKind.Array)
            {
                foreach (var item in EnumerateDefinedNames(argument.Values))
                {
                    yield return item;
                }
            }
            else
            {
                yield return argument;
            }
        }
    }
}
