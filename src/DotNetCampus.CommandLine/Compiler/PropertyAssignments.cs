using System.Diagnostics.CodeAnalysis;
using DotNetCampus.Cli.Exceptions;
using DotNetCampus.Cli.Localizations;

namespace DotNetCampus.Cli.Compiler;

/// <summary>
/// 专门解析来自命令行的字符类型，并辅助赋值给属性。
/// </summary>
public struct CharArgument
{
    private char? _value;
    private string? _invalidValue;

    /// <summary>
    /// 当命令行输入了一个字符参数时，调用此方法赋值。
    /// </summary>
    /// <param name="value">解析到的字符值。</param>
    public void Assign(ReadOnlySpan<char> value)
    {
        if (value.Length == 1)
        {
            _value = value[0];
            _invalidValue = null;
        }
        else
        {
            // 暂不立即抛异常，仅在输入非法时保留原文，以便后续同名参数仍可覆盖它；最终在 ToChar 中校验。
            _invalidValue = value.ToString();
        }
    }

    /// <summary>
    /// 将解析到的值转换为字符。
    /// </summary>
    /// <returns>如果字符串长度为 1，则返回该字符；如果未赋值，则返回 <see langword="null"/>。</returns>
    public readonly char? ToChar() => _invalidValue is null
        ? _value
        : throw new CommandLineParseValueException(Lang.Current.DotNetCampus.CommandLine.Parse.CannotConvertToChar.ToString(_invalidValue));
}

/// <summary>
/// 专门解析来自命令行的单个键值对类型，并辅助赋值给属性。
/// </summary>
public sealed class KeyValuePairArgument
{
    private string? _key;
    private string? _value;
    private bool _hasMultipleKeys;

    /// <summary>
    /// 当命令行输入了一个键值对参数时，调用此方法追加值。
    /// </summary>
    /// <param name="key">解析到的键。</param>
    /// <param name="value">解析到的值。</param>
    public void Append(ReadOnlySpan<char> key, ReadOnlySpan<char> value)
    {
        if (_key is null)
        {
            _key = key.ToString();
        }
        else if (!key.SequenceEqual(_key.AsSpan()))
        {
            // 出现多个不同键时不立即抛异常，留到 ToKeyValuePair 阶段统一报错。
            _hasMultipleKeys = true;
            return;
        }
        _value = value.ToString();
    }

    /// <summary>
    /// 将解析到的值转换为键值对。
    /// </summary>
    /// <returns>如果命令行仅传入了一个键的键值对，则返回该键值对；如果未赋值，则返回 <see langword="null"/>。</returns>
    public KeyValuePair<string, string>? ToKeyValuePair()
    {
        if (_hasMultipleKeys)
        {
            throw new CommandLineParseValueException(Lang.Current.DotNetCampus.CommandLine.Parse.DictionaryCannotConvertToKeyValuePair);
        }
        return _key is null || _value is null ? null : new KeyValuePair<string, string>(_key, _value);
    }
}

/// <summary>
/// 专门解析来自命令行的错误参数，并假装赋值给属性。
/// </summary>
public readonly record struct ErrorArgument
{
    /// <summary>
    /// 当命令行属性赋值不受支持时，调用此方法假装赋值。
    /// </summary>
    /// <param name="value">传什么值进来都当作没看见。</param>
    public ErrorArgument Assign(ReadOnlySpan<char> value)
    {
        return this;
    }

    /// <summary>
    /// 当属性类型不受支持时，始终抛出 <see cref="CommandLineParseValueException"/>。
    /// </summary>
    [DoesNotReturn]
    public object ToUnknown()
    {
        throw new CommandLineParseValueException(Lang.Current.DotNetCampus.CommandLine.Parse.PropertyAssignmentNotSupported);
    }
}
