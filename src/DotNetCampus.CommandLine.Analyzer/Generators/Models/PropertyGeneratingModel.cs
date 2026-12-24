using DotNetCampus.CommandLine.Generators.ModelBuilding;
using Microsoft.CodeAnalysis;

namespace DotNetCampus.CommandLine.Generators.Models;

internal abstract record PropertyGeneratingModel
{
    protected PropertyGeneratingModel(IPropertySymbol property)
    {
        PropertySymbol = property;
        PropertyName = property.Name;
        Type = property.Type;
        IsRequired = property.IsRequired;
        IsInitOnly = property.SetMethod?.IsInitOnly ?? false;
        IsNullable = property.Type.NullableAnnotation == NullableAnnotation.Annotated;
        IsValueType = property.Type.IsValueType;
    }

    public IPropertySymbol PropertySymbol { get; }

    public string PropertyName { get; }

    public ITypeSymbol Type { get; }

    public bool IsRequired { get; }

    public bool IsInitOnly { get; }

    public bool IsRequiredOrInit => IsRequired || IsInitOnly;

    public bool IsNullable { get; }

    public bool IsValueType { get; }
}

/// <summary>
/// 表示可参与命令行参数匹配与赋值的属性模型（选项或位置参数）。
/// </summary>
internal abstract record ArgumentPropertyGeneratingModel : PropertyGeneratingModel
{
    protected ArgumentPropertyGeneratingModel(IPropertySymbol property) : base(property)
    {
        Binding = PropertyBinding.Create(property);
    }

    public PropertyBinding Binding { get; }

    public int PropertyIndex { get; set; } = -1;
}
