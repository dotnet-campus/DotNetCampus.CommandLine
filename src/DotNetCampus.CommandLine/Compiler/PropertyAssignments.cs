using System.Diagnostics.CodeAnalysis;
using DotNetCampus.Cli.Exceptions;
using DotNetCampus.Cli.Localizations;

namespace DotNetCampus.Cli.Compiler;

/// <summary>
/// 保存最后一个字符参数。仅在输入非法时保留原文，以便后续同名参数仍可覆盖它。
/// </summary>
public struct CharArgument
{
    private char? _value;
    private string? _invalidValue;

    /// <summary>记录当前参数，合法字符无需创建字符串。</summary>
    public void Assign(ReadOnlySpan<char> value)
    {
        if (value.Length == 1)
        {
            _value = value[0];
            _invalidValue = null;
        }
        else
        {
            _invalidValue = value.ToString();
        }
    }

    /// <summary>在构建模型时检查最后一次赋值。</summary>
    public readonly char? ToChar() => _invalidValue is null
        ? _value
        : throw new CommandLineParseValueException(Lang.Current.DotNetCampus.CommandLine.Parse.CannotConvertToChar.ToString(_invalidValue));
}

/// <summary>
/// 保存单个键值对。同键覆盖，出现多个不同键时在构建模型阶段报错。
/// </summary>
public sealed class KeyValuePairArgument
{
    private string? _key;
    private string? _value;
    private bool _hasMultipleKeys;

    /// <summary>记录键值对，无需创建字典。</summary>
    public void Append(ReadOnlySpan<char> key, ReadOnlySpan<char> value)
    {
        if (_key is null)
        {
            _key = key.ToString();
        }
        else if (!key.SequenceEqual(_key.AsSpan()))
        {
            _hasMultipleKeys = true;
            return;
        }
        _value = value.ToString();
    }

    /// <summary>获取命令行传入的唯一键值对。</summary>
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
    /// 将解析到的值转换为字符串。
    /// </summary>
    [DoesNotReturn]
    public object ToUnknown()
    {
        throw new CommandLineParseValueException(Lang.Current.DotNetCampus.CommandLine.Parse.PropertyAssignmentNotSupported);
    }
}
