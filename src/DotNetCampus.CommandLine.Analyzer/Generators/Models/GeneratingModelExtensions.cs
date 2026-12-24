using DotNetCampus.CommandLine.CodeAnalysis;
using Microsoft.CodeAnalysis;

namespace DotNetCampus.CommandLine.Generators.Models;

/// <summary>
/// 为源生成器使用的数据模型提供扩展方法。
/// </summary>
internal static class GeneratingModelExtensions
{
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
    /// 获取枚举解析方法的名称。同一枚举的可空和非可空属性共用该方法。
    /// </summary>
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
    /// 不可变集合是否支持集合表达式取决于使用方引用的 System.Collections.Immutable 版本。
    /// 对接口属性检查实际构造的集合类型。
    /// </summary>
    public static bool SupportsImmutableCollectionExpression(this ITypeSymbol type, string target)
    {
        var assembly = type.GetSymbolInfoAsCommandProperty().TypeSymbol.ContainingAssembly;
        var collection = assembly.GetTypeByMetadataName($"System.Collections.Immutable.{target}`1");
        return collection?.GetAttributes().Any(a =>
            a.AttributeClass?.ToDisplayString() == "System.Runtime.CompilerServices.CollectionBuilderAttribute") == true;
    }
}
