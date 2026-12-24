using DotNetCampus.CommandLine.CodeAnalysis;
using DotNetCampus.CommandLine.Generators.Models;
using Microsoft.CodeAnalysis;

namespace DotNetCampus.CommandLine.Generators.ModelBuilding;

/// <summary>
/// 集中描述单个命令行属性在生成代码中所需的字段类型、赋值语句、读取转换表达式以及空集合回退表达式。
/// </summary>
internal readonly record struct PropertyBinding(
    string FieldType,
    string AssignStatement,
    string ReadExpression,
    string? EmptyCollectionExpression)
{
    public bool IsCollection => EmptyCollectionExpression is not null;

    public static PropertyBinding Create(PropertyGeneratingModel model)
    {
        var type = model.Type.GetSymbolInfoAsCommandProperty();
        var name = model.PropertyName;
        var field = $"this.{name}";

        return type.Kind switch
        {
            CommandValueKind.Boolean => new PropertyBinding(
                FieldType: "bool?",
                // 解析器已保证布尔参数只可能为空、'1'（true）或 '0'（false）。
                AssignStatement: $"{field} = value.IsEmpty || value[0] == '1';",
                ReadExpression: name,
                EmptyCollectionExpression: null),

            CommandValueKind.Number => new PropertyBinding(
                FieldType: $"{type.GetSimpleName()}?",
                AssignStatement: $"global::DotNetCampus.Cli.Compiler.NumberArgument.AssignTo(ref {field}, value);",
                ReadExpression: name,
                EmptyCollectionExpression: null),

            CommandValueKind.String when type.TypeSymbol.SpecialType == SpecialType.System_String => new PropertyBinding(
                FieldType: "string?",
                AssignStatement: $"{field} = originalValue ?? value.ToString();",
                ReadExpression: name,
                EmptyCollectionExpression: null),

            CommandValueKind.String => new PropertyBinding(
                FieldType: "global::DotNetCampus.Cli.Compiler.CharArgument",
                AssignStatement: $"{field}.Assign(value);",
                ReadExpression: $"{name}.ToChar()",
                EmptyCollectionExpression: null),

            CommandValueKind.Enum => new PropertyBinding(
                FieldType: $"{type.TypeSymbol.ToGlobalDisplayString()}?",
                AssignStatement: $"{field} = {model.Type.GetEnumParserName()}(value);",
                ReadExpression: name,
                EmptyCollectionExpression: null),

            CommandValueKind.List => CreateListBinding(model, type, name, field),

            CommandValueKind.Dictionary when type.GetSimpleName() == "KeyValuePair" => new PropertyBinding(
                FieldType: "global::DotNetCampus.Cli.Compiler.KeyValuePairArgument?",
                AssignStatement: $"({field} ??= new()).Append(key, value);",
                ReadExpression: $"{name}?.ToKeyValuePair()",
                EmptyCollectionExpression: null),

            CommandValueKind.Dictionary => CreateDictionaryBinding(type, name, field),

            _ => new PropertyBinding(
                FieldType: "global::DotNetCampus.Cli.Compiler.ErrorArgument",
                AssignStatement: $"{field} = {field}.Assign(value);",
                ReadExpression: $"{name}.ToUnknown()",
                EmptyCollectionExpression: null),
        };
    }

    private static PropertyBinding CreateListBinding(
        PropertyGeneratingModel model,
        CommandPropertyTypeInfo type,
        string name,
        string field)
    {
        var target = type.GetGeneratedNotAbstractTypeName();
        var fieldType = target switch
        {
            "HashSet" => "global::System.Collections.Generic.HashSet<string>?",
            "SortedSet" => "global::System.Collections.Generic.SortedSet<string>?",
            _ => "global::System.Collections.Generic.List<string>?",
        };
        var readExpression = target switch
        {
            "Array" => $"{name}?.ToArray()",
            "ReadOnlyCollection" => $"{name}?.AsReadOnly()",
            "Collection" => $"({name} is null ? null : new global::System.Collections.ObjectModel.Collection<string>({name}))",
            "ImmutableArray" or "ImmutableList" or "ImmutableHashSet" or "ImmutableSortedSet" =>
                GenerateImmutableListRead(model, name, target),
            _ => name,
        };
        var emptyExpression = target switch
        {
            "HashSet" => "new global::System.Collections.Generic.HashSet<string>()",
            "ReadOnlyCollection" => "new global::System.Collections.ObjectModel.ReadOnlyCollection<string>([])",
            "ImmutableArray" or "ImmutableList" or "ImmutableHashSet" or "ImmutableSortedSet" =>
                $"global::System.Collections.Immutable.{target}<string>.Empty",
            _ => "[]",
        };
        return new PropertyBinding(
            FieldType: fieldType,
            AssignStatement: $"({field} ??= new()).Add(originalValue ?? value.ToString());",
            ReadExpression: readExpression,
            EmptyCollectionExpression: emptyExpression);
    }

    private static PropertyBinding CreateDictionaryBinding(CommandPropertyTypeInfo type, string name, string field)
    {
        // 排序字典和不可变字典同样先暂存在普通字典中按原始键覆盖，构建模型时再转换为目标类型。
        var target = type.GetGeneratedNotAbstractTypeName();
        var readExpression = target switch
        {
            "SortedDictionary" => $"({name} is null ? null : new global::System.Collections.Generic.SortedDictionary<string, string>({name}))",
            "ImmutableDictionary" or "ImmutableSortedDictionary" =>
                $"({name} is null ? null : global::System.Collections.Immutable.{target}.CreateRange({name}))",
            _ => name,
        };
        var emptyExpression = target switch
        {
            "Dictionary" or "SortedDictionary" => $"new global::System.Collections.Generic.{target}<string, string>()",
            "ImmutableDictionary" or "ImmutableSortedDictionary" => $"global::System.Collections.Immutable.{target}<string, string>.Empty",
            _ => "[]",
        };
        return new PropertyBinding(
            FieldType: "global::System.Collections.Generic.Dictionary<string, string>?",
            AssignStatement: $"({field} ??= new())[key.ToString()] = value.ToString();",
            ReadExpression: readExpression,
            EmptyCollectionExpression: emptyExpression);
    }

    private static string GenerateImmutableListRead(PropertyGeneratingModel model, string name, string target)
    {
        var type = $"global::System.Collections.Immutable.{target}";
        var value = model.Type.SupportsImmutableCollectionExpression(target)
            ? $"({type}<string>)[..{name}]"
            : $"{type}.CreateRange({name})";
        return $"({name} is null ? ({type}<string>?)null : {value})";
    }
}
