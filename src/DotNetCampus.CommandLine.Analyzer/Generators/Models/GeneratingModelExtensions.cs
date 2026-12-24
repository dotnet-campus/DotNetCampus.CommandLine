using DotNetCampus.CommandLine.CodeAnalysis;
using Microsoft.CodeAnalysis;

namespace DotNetCampus.CommandLine.Generators.Models;

/// <summary>
/// 为源生成器使用的数据模型提供扩展方法。
/// </summary>
internal static class GeneratingModelExtensions
{
    /// <summary>
    /// 将字符串格式化为可直接写入生成代码的 C# 字符串字面量；当值为 <see langword="null"/> 时返回 <c>"null"</c>。
    /// </summary>
    /// <param name="value">要格式化的字符串值。</param>
    /// <returns>C# 字符串字面量，或 <c>"null"</c>。</returns>
    public static string ToStringLiteral(this string? value) =>
        value is null ? "null" : Microsoft.CodeAnalysis.CSharp.SymbolDisplay.FormatLiteral(value, quote: true);

    public static string ToCommandValueTypeName(this CommandValueKind type) => type switch
    {
        CommandValueKind.Boolean => "global::DotNetCampus.Cli.Compiler.OptionValueType.Boolean",
        CommandValueKind.List => "global::DotNetCampus.Cli.Compiler.OptionValueType.List",
        CommandValueKind.Dictionary => "global::DotNetCampus.Cli.Compiler.OptionValueType.Dictionary",
        _ => "global::DotNetCampus.Cli.Compiler.OptionValueType.Normal",
    };

    /// <summary>
    /// 视 <paramref name="typeSymbol"/> 为命令行属性的类型，按命令行属性的要求获取其所需的类型信息。<br/>
    /// 这个过程会丢掉类型的可空性信息。
    /// </summary>
    /// <param name="typeSymbol">类型符号。</param>
    /// <returns>类型信息。</returns>
    public static CommandPropertyTypeInfo GetSymbolInfoAsCommandProperty(this ITypeSymbol typeSymbol)
    {
        return new CommandPropertyTypeInfo(typeSymbol);
    }

    /// <summary>
    /// 获取类型的非抽象名称。<br/>
    /// 对于命令行解析中所支持的各种接口，会被映射为其常见的具体类型名称。
    /// </summary>
    /// <param name="typeSymbol">类型符号。</param>
    /// <returns>非抽象名称。</returns>
    public static string GetGeneratedNotAbstractTypeName(this ITypeSymbol typeSymbol)
    {
        return typeSymbol.GetSymbolInfoAsCommandProperty().GetGeneratedNotAbstractTypeName();
    }

    /// <summary>
    /// 假定 <paramref name="symbol"/> 是一个命令行对象中一个枚举属性的属性类型，
    /// 现在我们要为这个枚举生成一个用来解析命令行值的辅助方法，
    /// 此方法返回这个辅助方法的名称。
    /// </summary>
    /// <param name="symbol">命令行对象中一个枚举属性的属性类型。</param>
    /// <returns>辅助方法的名称。</returns>
    public static string GetEnumParserName(this ITypeSymbol symbol)
    {
        return symbol.GetSymbolInfoAsCommandProperty().AsEnumSymbol() is { } enumTypeSymbol
            ? $"ParseEnum__{enumTypeSymbol.ToDisplayString().Replace('.', '_')}__"
            : symbol.ToDisplayString();
    }

    /// <summary>
    /// 将类型符号映射为命令行值的种类。
    /// </summary>
    /// <param name="typeSymbol">类型符号。</param>
    /// <returns>命令行值的种类。</returns>
    public static CommandValueKind AsCommandValueKind(this ITypeSymbol typeSymbol)
    {
        return typeSymbol.GetSymbolInfoAsCommandProperty().Kind;
    }

    /// <summary>
    /// 判断不可变集合类型是否确定支持集合表达式（Collection Expression）。
    /// </summary>
    /// <param name="propertyType">命令行属性的类型信息。</param>
    /// <param name="targetTypeName">实际构造的不可变集合非抽象类型名称（如 <c>ImmutableList</c> 和 <c>ImmutableHashSet</c>）。</param>
    /// <returns>如果目标不可变集合类型支持集合表达式，则返回 <see langword="true"/>；否则返回 <see langword="false"/>。</returns>
    /// <remarks>
    /// 不可变集合是否支持集合表达式取决于使用方引用的 <c>System.Collections.Immutable</c> 版本；
    /// 对于不可变集合接口属性，需要检查实际构造的具体集合类型是否标记了 <c>CollectionBuilderAttribute</c>。
    /// </remarks>
    public static bool SupportsImmutableCollectionExpression(this CommandPropertyTypeInfo propertyType, string targetTypeName)
    {
        var assembly = propertyType.TypeSymbol.ContainingAssembly;
        var collection = assembly.GetTypeByMetadataName($"System.Collections.Immutable.{targetTypeName}`1");
        return collection?.GetAttributes().Any(a =>
            a.AttributeClass?.ToDisplayString() == "System.Runtime.CompilerServices.CollectionBuilderAttribute") == true;
    }
}
