using System.Globalization;
using DotNetCampus.Cli.Exceptions;
using DotNetCampus.Cli.Localizations;

namespace DotNetCampus.Cli.Compiler;

public readonly partial record struct NumberArgument
{
    // 普通整数优先走 TryParse 的快速路径。保留原来 decimal 支持的分组符和尾随符号。
    private const NumberStyles IntegerStyles = NumberStyles.Number & ~NumberStyles.AllowDecimalPoint;

#if NETCOREAPP3_1_OR_GREATER
    private static ReadOnlySpan<char> GetInput(ReadOnlySpan<char> value) => value;
#else
    private static string GetInput(ReadOnlySpan<char> value) => value.ToString();
#endif

    private static void SetValue<T>(ref T? target, ReadOnlySpan<char> value, bool success, T number, bool ignoreExceptions) where T : struct
    {
        if (success)
        {
            target = number;
        }
        else if (!ignoreExceptions)
        {
            ThrowInvalidNumber(value);
        }
    }

    private static void ThrowInvalidNumber(ReadOnlySpan<char> value) =>
        throw new CommandLineParseValueException(Lang.Current.DotNetCampus.CommandLine.Parse.CannotConvertToNumber.ToString(value.ToString()));

    /// <summary>按 <see langword="byte"/> 解析，忽略错误时保留原值。</summary>
    public static void AssignTo(ref byte? target, ReadOnlySpan<char> value, bool ignoreExceptions = false)
    {
        var input = GetInput(value);
        var success = byte.TryParse(input, out var number) || byte.TryParse(input, IntegerStyles, null, out number);
        SetValue(ref target, value, success, number, ignoreExceptions);
    }

    /// <summary>按 <see langword="sbyte"/> 解析，忽略错误时保留原值。</summary>
    public static void AssignTo(ref sbyte? target, ReadOnlySpan<char> value, bool ignoreExceptions = false)
    {
        var input = GetInput(value);
        var success = sbyte.TryParse(input, out var number) || sbyte.TryParse(input, IntegerStyles, null, out number);
        SetValue(ref target, value, success, number, ignoreExceptions);
    }

    /// <summary>按 <see langword="short"/> 解析，忽略错误时保留原值。</summary>
    public static void AssignTo(ref short? target, ReadOnlySpan<char> value, bool ignoreExceptions = false)
    {
        var input = GetInput(value);
        var success = short.TryParse(input, out var number) || short.TryParse(input, IntegerStyles, null, out number);
        SetValue(ref target, value, success, number, ignoreExceptions);
    }

    /// <summary>按 <see langword="ushort"/> 解析，忽略错误时保留原值。</summary>
    public static void AssignTo(ref ushort? target, ReadOnlySpan<char> value, bool ignoreExceptions = false)
    {
        var input = GetInput(value);
        var success = ushort.TryParse(input, out var number) || ushort.TryParse(input, IntegerStyles, null, out number);
        SetValue(ref target, value, success, number, ignoreExceptions);
    }

    /// <summary>按 <see langword="int"/> 解析，忽略错误时保留原值。</summary>
    public static void AssignTo(ref int? target, ReadOnlySpan<char> value, bool ignoreExceptions = false)
    {
        var input = GetInput(value);
        var success = int.TryParse(input, out var number) || int.TryParse(input, IntegerStyles, null, out number);
        SetValue(ref target, value, success, number, ignoreExceptions);
    }

    /// <summary>按 <see langword="uint"/> 解析，忽略错误时保留原值。</summary>
    public static void AssignTo(ref uint? target, ReadOnlySpan<char> value, bool ignoreExceptions = false)
    {
        var input = GetInput(value);
        var success = uint.TryParse(input, out var number) || uint.TryParse(input, IntegerStyles, null, out number);
        SetValue(ref target, value, success, number, ignoreExceptions);
    }

    /// <summary>按 <see langword="long"/> 解析，忽略错误时保留原值。</summary>
    public static void AssignTo(ref long? target, ReadOnlySpan<char> value, bool ignoreExceptions = false)
    {
        var input = GetInput(value);
        var success = long.TryParse(input, out var number) || long.TryParse(input, IntegerStyles, null, out number);
        SetValue(ref target, value, success, number, ignoreExceptions);
    }

    /// <summary>按 <see langword="ulong"/> 解析，忽略错误时保留原值。</summary>
    public static void AssignTo(ref ulong? target, ReadOnlySpan<char> value, bool ignoreExceptions = false)
    {
        var input = GetInput(value);
        var success = ulong.TryParse(input, out var number) || ulong.TryParse(input, IntegerStyles, null, out number);
        SetValue(ref target, value, success, number, ignoreExceptions);
    }

    /// <summary>按 <see langword="decimal"/> 解析，忽略错误时保留原值。</summary>
    public static void AssignTo(ref decimal? target, ReadOnlySpan<char> value, bool ignoreExceptions = false)
    {
        var success = decimal.TryParse(GetInput(value), out var number);
        SetValue(ref target, value, success, number, ignoreExceptions);
    }

    /// <summary>按 <see langword="float"/> 解析，忽略错误时保留原值。</summary>
    public static void AssignTo(ref float? target, ReadOnlySpan<char> value, bool ignoreExceptions = false)
    {
        var success = float.TryParse(GetInput(value), NumberStyles.Number, null, out var number)
            && !float.IsInfinity(number) && !float.IsNaN(number);
        SetValue(ref target, value, success, number, ignoreExceptions);
    }

    /// <summary>按 <see langword="double"/> 解析，忽略错误时保留原值。</summary>
    public static void AssignTo(ref double? target, ReadOnlySpan<char> value, bool ignoreExceptions = false)
    {
        var success = double.TryParse(GetInput(value), NumberStyles.Number, null, out var number)
            && !double.IsInfinity(number) && !double.IsNaN(number);
        SetValue(ref target, value, success, number, ignoreExceptions);
    }
}
