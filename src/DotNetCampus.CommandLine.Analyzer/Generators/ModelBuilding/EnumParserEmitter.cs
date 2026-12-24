using DotNetCampus.CommandLine.Generators.Models;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace DotNetCampus.CommandLine.Generators.ModelBuilding;

/// <summary>
/// 生成命令行枚举属性对应的静态解析方法。
/// </summary>
internal static class EnumParserEmitter
{
    public static IEnumerable<string> GenerateEnumParsers(CommandObjectGeneratingModel model) =>
        model.EnumerateEnumPropertyTypes().Select(GenerateEnumParser);

    private static string GenerateEnumParser(ITypeSymbol enumType)
    {
        var typeName = enumType.ToGlobalDisplayString();
        var cases = enumType.GetMembers().OfType<IFieldSymbol>().Select(field =>
        {
            var lowerName = field.Name.ToLowerInvariant();
            var identifier = SyntaxFacts.GetKeywordKind(field.Name) == SyntaxKind.None ? field.Name : "@" + field.Name;
            return $"        {lowerName.Length} when global::DotNetCampus.Cli.Compiler.EnumArgument.MatchesName(value, {lowerName.ToStringLiteral()}) => {typeName}.{identifier},";
        });
        return $$"""
            /// <summary>
            /// Parses a value of the enum type <see cref="{{typeName}}"/>.
            /// </summary>
            private static {{typeName}} {{enumType.GetEnumParserName()}}(ReadOnlySpan<char> value)
            {
                return value.Length switch
                {
            {{string.Join("\n", cases)}}
                    _ => global::DotNetCampus.Cli.Compiler.EnumArgument.ThrowParseException<{{typeName}}>(value, "{{enumType.ToDisplayString()}}"),
                };
            }
            """;
    }
}
