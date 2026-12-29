using System.Diagnostics.CodeAnalysis;
using DotNetCampus.Cli.Exceptions;

namespace DotNetCampus.Cli.Compiler;

/// <summary>
/// 专门解析来自命令行的枚举类型，供源生成器生成的枚举解析方法调用。
/// </summary>
public static class EnumArgument
{
    /// <summary>
    /// 检查 <paramref name="input"/> 是否与小写的枚举成员名称 <paramref name="lowerName"/> 匹配。
    /// </summary>
    /// <param name="input">来自命令行输入的字符切片。</param>
    /// <param name="lowerName">预先转换为小写不变区域的枚举成员名称。</param>
    /// <returns>如果两者长度相同且逐字符忽略大小写（使用不变区域）相等，则返回 <see langword="true"/>；否则返回 <see langword="false"/>。</returns>
    /// <remarks>
    /// 使用逐字符 <see cref="char.ToLowerInvariant(char)"/> 而非 <see cref="StringComparison.OrdinalIgnoreCase"/>，
    /// 以保留 Unicode 字符（如希腊语词尾西格玛）在不变区域下的小写语义。
    /// </remarks>
    public static bool MatchesName(ReadOnlySpan<char> input, string lowerName)
    {
        if (input.Length != lowerName.Length)
        {
            return false;
        }

        for (var i = 0; i < input.Length; i++)
        {
            var c = input[i];
            if (c != lowerName[i] && char.ToLowerInvariant(c) != lowerName[i])
            {
                return false;
            }
        }
        return true;
    }

    /// <summary>
    /// 当命令行输入无法转换为指定枚举类型时抛出 <see cref="CommandLineParseValueException"/>。
    /// </summary>
    /// <typeparam name="T">目标枚举类型。</typeparam>
    /// <param name="value">无法解析的命令行输入值。</param>
    /// <param name="enumTypeName">目标枚举类型的显示名称。</param>
    /// <returns>此方法不会返回，始终抛出异常。</returns>
    [DoesNotReturn]
    public static T ThrowParseException<T>(ReadOnlySpan<char> value, string enumTypeName)
    {
        throw new CommandLineParseValueException($"Cannot convert '{value.ToString()}' to enum type '{enumTypeName}'.");
    }
}
