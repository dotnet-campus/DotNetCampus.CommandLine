#if NETCOREAPP3_1_OR_GREATER
using System.Collections.Immutable;
#endif
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;
using DotNetCampus.Cli.Exceptions;
using DotNetCampus.Cli.Localizations;

namespace DotNetCampus.Cli.Compiler;

/// <summary>
/// 专门解析来自命令行的布尔类型，并辅助赋值给属性。
/// </summary>
[DebuggerDisplay("Boolean: {Value,nq}")]
public readonly record struct BooleanArgument
{
    /// <summary>
    /// 存储解析到的布尔值。
    /// </summary>
    private bool? Value { get; init; }

    /// <summary>
    /// 当命令行直接或间接输入了一个布尔参数时，调用此方法赋值。
    /// </summary>
    /// <param name="value">解析到的布尔值。</param>
    public BooleanArgument Assign(ReadOnlySpan<char> value)
    {
        return value switch
        {
            // 因为解析器已经保证了布尔参数只可能出现以下三种值：
            // - []:  表示 true
            // - ['1', ..]: 表示 true
            // - ['0', ..]: 表示 false
            [] => new BooleanArgument { Value = true },
            ['1', ..] => new BooleanArgument { Value = true },
            _ => new BooleanArgument { Value = false },
        };
    }

    /// <summary>
    /// 将解析到的值转换为布尔值。
    /// </summary>
    public bool? ToBoolean()
    {
        return Value;
    }
}

/// <summary>
/// 专门解析来自命令行的数值类型，并辅助赋值给属性。
/// </summary>
[DebuggerDisplay("Number: {Value,nq}")]
public readonly partial record struct NumberArgument
{
    /// <summary>
    /// 指示在解析失败时是否忽略异常并保持未初始化的状态。
    /// </summary>
    public bool IgnoreExceptions { get; init; }

    /// <summary>
    /// 存储解析到的数值。
    /// </summary>
    private decimal? Value { get; init; }

    /// <summary>
    /// 当命令行输入了一个数值参数时，调用此方法赋值。
    /// </summary>
    /// <param name="value">解析到的数值字符串。</param>
    public NumberArgument Assign(ReadOnlySpan<char> value)
    {
        if (decimal.TryParse(value
#if !NETCOREAPP3_1_OR_GREATER
                    .ToString()
#endif
                , out var doubleValue))
        {
            return this with { Value = doubleValue };
        }
        if (!IgnoreExceptions)
        {
            ThrowInvalidNumber(value);
        }
        return this;
    }

    /// <summary>
    /// 将解析到的值转换为字节。
    /// </summary>
    public byte? ToByte() => (byte?)Value;

    /// <summary>
    /// 将解析到的值转换为有符号字节。
    /// </summary>
    public sbyte? ToSByte() => (sbyte?)Value;

    /// <summary>
    /// 将解析到的值转换为高精度浮点数。
    /// </summary>
    public decimal? ToDecimal() => Value;

    /// <summary>
    /// 将解析到的值转换为双精度浮点数。
    /// </summary>
    public double? ToDouble() => (double?)Value;

    /// <summary>
    /// 将解析到的值转换为单精度浮点数。
    /// </summary>
    public float? ToSingle() => (float?)Value;

    /// <summary>
    /// 将解析到的值转换为 32 位整数。
    /// </summary>
    public int? ToInt32() => (int?)Value;

    /// <summary>
    /// 将解析到的值转换为无符号 32 位整数。
    /// </summary>
    public uint? ToUInt32() => (uint?)Value;

    /// <summary>
    /// 将解析到的值转换为指针大小的整数。
    /// </summary>
    public nint? ToIntPtr() => (nint?)Value;

    /// <summary>
    /// 将解析到的值转换为无符号指针大小的整数。
    /// </summary>
    public nuint? ToUIntPtr() => (nuint?)Value;

    /// <summary>
    /// 将解析到的值转换为 64 位整数。
    /// </summary>
    public long? ToInt64() => (long?)Value;

    /// <summary>
    /// 将解析到的值转换为无符号 64 位整数。
    /// </summary>
    public ulong? ToUInt64() => (ulong?)Value;

    /// <summary>
    /// 将解析到的值转换为 16 位整数。
    /// </summary>
    public short? ToInt16() => (short?)Value;

    /// <summary>
    /// 将解析到的值转换为无符号 16 位整数。
    /// </summary>
    public ushort? ToUInt16() => (ushort?)Value;
}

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
/// 专门解析来自命令行的字符串类型，并辅助赋值给属性。
/// </summary>
[DebuggerDisplay("String: {Value,nq}")]
public readonly record struct StringArgument
{
    /// <summary>
    /// 指示在解析失败时是否忽略异常并保持未初始化的状态。
    /// </summary>
    public bool IgnoreExceptions { get; init; }

    /// <summary>
    /// 存储解析到的字符串值。
    /// </summary>
    private string? Value { get; init; }

    /// <summary>
    /// 当命令行输入了一个字符串参数时，调用此方法赋值。
    /// </summary>
    /// <param name="value">解析到的字符串值。</param>
    public StringArgument Assign(ReadOnlySpan<char> value)
    {
        return this with { Value = value.ToString() };
    }

    /// <summary>
    /// 将解析到的值转换为字符。
    /// </summary>
    /// <returns>如果字符串长度为 1，则返回该字符；否则返回 null。</returns>
    public char? ToChar() => Value switch
    {
        null => null,
        { Length: 1 } => Value[0],
        _ when IgnoreExceptions => null,
        _ => throw new CommandLineParseValueException(Lang.Current.DotNetCampus.CommandLine.Parse.CannotConvertToChar.ToString(Value)),
    };

    /// <summary>
    /// 将解析到的值转换为字符串。
    /// </summary>
    public override string? ToString()
    {
        return Value;
    }
}

/// <summary>
/// 专门解析来自命令行的字符串集合类型，并辅助赋值给属性。
/// </summary>
[DebuggerDisplay("String: {Value,nq}")]
public readonly record struct StringListArgument
{
    /// <summary>
    /// 存储解析到的字符串列表。
    /// </summary>
    private List<string>? Value { get; init; }

    /// <summary>
    /// 当命令行输入了一个字符串参数时，调用此方法追加值。
    /// </summary>
    /// <param name="value">解析到的字符串值。</param>
    public StringListArgument Append(ReadOnlySpan<char> value)
    {
        var list = Value;
        list ??= [];
        list.Add(value.ToString());
        return new StringListArgument { Value = list };
    }

    /// <summary>
    /// 将解析到的值转换为集合。
    /// </summary>
    public Collection<string>? ToCollection() => Value switch
    {
        null or { Count: 0 } => null,
        { } values => [..values],
    };

    /// <summary>
    /// 将解析到的值转换为字符串数组。
    /// </summary>
    public string[]? ToArray() => Value switch
    {
        null or { Count: 0 } => null,
        { } values => [..values],
    };

    /// <summary>
    /// 将解析到的值转换为哈希集合。
    /// </summary>
    public HashSet<string>? ToHashSet() => Value switch
    {
        null or { Count: 0 } => null,
        { } values => [..values],
    };

    /// <summary>
    /// 将解析到的值转换为列表。
    /// </summary>
    public List<string>? ToList() => Value switch
    {
        null or { Count: 0 } => null,
        { } values => values,
    };

    /// <summary>
    /// 将解析到的值转换为只读集合。
    /// </summary>
    public ReadOnlyCollection<string>? ToReadOnlyCollection() => Value switch
    {
        null or { Count: 0 } => null,
        { } values => new ReadOnlyCollection<string>(values),
    };

    /// <summary>
    /// 将解析到的值转换为排序集合。
    /// </summary>
    public SortedSet<string>? ToSortedSet() => Value switch
    {
        null or { Count: 0 } => null,
        { } values => [..values],
    };

#if NETCOREAPP3_1_OR_GREATER
    /// <summary>
    /// 将解析到的值转换为不可变数组。
    /// </summary>
    public ImmutableArray<string>? ToImmutableArray(bool notNull = false) => Value switch
    {
#if NET8_0_OR_GREATER
        null or { Count: 0 } => notNull ? ImmutableArray<string>.Empty : null,
        { } values => [..values],
#else
        null or { Count: 0 } => null,
        { } values => values.ToImmutableArray(),
#endif
    };

    /// <summary>
    /// 将解析到的值转换为不可变列表。
    /// </summary>
    public ImmutableList<string>? ToImmutableList(bool notNull = false) => Value switch
    {
#if NET8_0_OR_GREATER
        null or { Count: 0 } => notNull ? ImmutableList<string>.Empty : null,
        { } values => [..values],
#else
        null or { Count: 0 } => null,
        { } values => values.ToImmutableList(),
#endif
    };

    /// <summary>
    /// 将解析到的值转换为不可变排序集合。
    /// </summary>
    public ImmutableSortedSet<string>? ToImmutableSortedSet(bool notNull = false) => Value switch
    {
#if NET8_0_OR_GREATER
        null or { Count: 0 } => notNull ? ImmutableSortedSet<string>.Empty : null,
        { } values => [..values],
#else
        null or { Count: 0 } => null,
        { } values => values.ToImmutableSortedSet(),
#endif
    };

    /// <summary>
    /// 将解析到的值转换为不可变哈希集合。
    /// </summary>
    public ImmutableHashSet<string>? ToImmutableHashSet(bool notNull = false) => Value switch
    {
#if NET8_0_OR_GREATER
        null or { Count: 0 } => notNull ? ImmutableHashSet<string>.Empty : null,
        { } values => [..values],
#else
        null or { Count: 0 } => null,
        { } values => values.ToImmutableHashSet(),
#endif
    };

#endif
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
/// 专门解析来自命令行的字典类型，并辅助赋值给属性。
/// </summary>
[DebuggerDisplay("String: {Value,nq}")]
public readonly record struct StringDictionaryArgument
{
    /// <summary>
    /// 存储解析到的字符串字典。
    /// </summary>
    private Dictionary<string, string> Value { get; init; }

    /// <summary>
    /// 当命令行输入了一个键值对参数时，调用此方法追加值。
    /// </summary>
    /// <param name="key">解析到的键。</param>
    /// <param name="value">解析到的值。</param>
    public StringDictionaryArgument Append(ReadOnlySpan<char> key, ReadOnlySpan<char> value)
    {
        var dictionary = Value;
        dictionary ??= [];
        dictionary[key.ToString()] = value.ToString();
        return new StringDictionaryArgument { Value = dictionary };
    }

    /// <summary>
    /// 将解析到的值转换为键值对。
    /// </summary>
    public KeyValuePair<string, string>? ToKeyValuePair()
    {
        if (Value is null || Value.Count == 0)
        {
            return null;
        }

        if (Value.Count > 1)
        {
            throw new CommandLineParseValueException(Lang.Current.DotNetCampus.CommandLine.Parse.DictionaryCannotConvertToKeyValuePair);
        }

        using var enumerator = Value.GetEnumerator();
        enumerator.MoveNext();
        return enumerator.Current;
    }

    /// <summary>
    /// 将解析到的值转换为字典。
    /// </summary>
    public Dictionary<string, string>? ToDictionary()
    {
        return Value;
    }

    /// <summary>
    /// 将解析到的值转换为排序字典。
    /// </summary>
    public SortedDictionary<string, string>? ToSortedDictionary() => Value switch
    {
        null or { Count: 0 } => null,
        { } values => new SortedDictionary<string, string>(values),
    };

#if NETCOREAPP3_1_OR_GREATER
    /// <summary>
    /// 将解析到的值转换为不可变字典。
    /// </summary>
    public ImmutableDictionary<string, string>? ToImmutableDictionary(bool notNull = false) => Value switch
    {
        null or { Count: 0 } => notNull ? ImmutableDictionary<string, string>.Empty : null,
        { } values => values.ToImmutableDictionary(),
    };

    /// <summary>
    /// 将解析到的值转换为不可变排序字典。
    /// </summary>
    public ImmutableSortedDictionary<string, string>? ToImmutableSortedDictionary(bool notNull = false) => Value switch
    {
        null or { Count: 0 } => notNull ? ImmutableSortedDictionary<string, string>.Empty : null,
        { } values => values.ToImmutableSortedDictionary(),
    };
#endif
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

/// <summary>
/// 在运行时解析来自命令行的枚举类型，并辅助赋值给属性。
/// </summary>
/// <remarks>
/// 源生成器会为各个枚举生成专门的编译时类型来处理枚举的赋值。<br/>
/// 此类型是为那些在运行时才知道枚举类型的场景准备的。
/// </remarks>
public readonly record struct RuntimeEnumArgument<T> where T : unmanaged, Enum
{
    /// <summary>
    /// 指示在解析失败时是否忽略异常并保持未初始化的状态。
    /// </summary>
    public bool IgnoreExceptions { get; init; }

    /// <summary>
    /// 存储解析到的枚举值。
    /// </summary>
    private T? Value { get; init; }

    /// <summary>
    /// 当命令行输入了一个数值参数时，调用此方法赋值。
    /// </summary>
    /// <param name="value">解析到的数值字符串。</param>
    public RuntimeEnumArgument<T> Assign(ReadOnlySpan<char> value)
    {
        if (Enum.TryParse<T>(value
#if !NET6_0_OR_GREATER
                    .ToString()
#endif
                , ignoreCase: true, out var enumValue))
        {
            return this with { Value = enumValue };
        }
        if (!IgnoreExceptions)
        {
            throw new CommandLineParseValueException(Lang.Current.DotNetCampus.CommandLine.Parse.CannotConvertToEnum.ToString(value.ToString(), typeof(T).FullName!));
        }
        return this;
    }

    /// <summary>
    /// 将解析到的值转换为枚举。
    /// </summary>
    public T? ToEnum() => Value;
}
