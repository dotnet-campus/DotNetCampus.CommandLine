using System.Globalization;
using DotNetCampus.Cli.Exceptions;
using DotNetCampus.Cli.Localizations;

namespace DotNetCampus.Cli.Compiler;

/// <summary>
/// 专门解析来自命令行的数值类型，并辅助赋值给属性。
/// </summary>
public static class NumberArgument
{
    // 允许当前区域性的千位分组符和尾随符号，但不允许小数点，避免小数在解析为整数时被隐式截断。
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
            throw new CommandLineParseValueException(Lang.Current.DotNetCampus.CommandLine.Parse.CannotConvertToNumber.ToString(value.ToString()));
        }
    }

    /// <summary>
    /// 当命令行输入了一个数值参数时，调用此方法将其解析为 <see langword="byte"/> 并赋值。
    /// </summary>
    /// <param name="target">要赋值的目标变量。</param>
    /// <param name="value">解析到的数值字符串。</param>
    /// <param name="ignoreExceptions">指示在解析失败时是否忽略异常并保留原值。</param>
    public static void AssignTo(ref byte? target, ReadOnlySpan<char> value, bool ignoreExceptions = false)
    {
        var input = GetInput(value);
        var success = byte.TryParse(input, out var number) || byte.TryParse(input, IntegerStyles, null, out number);
        SetValue(ref target, value, success, number, ignoreExceptions);
    }

    /// <summary>
    /// 当命令行输入了一个数值参数时，调用此方法将其解析为 <see langword="sbyte"/> 并赋值。
    /// </summary>
    /// <param name="target">要赋值的目标变量。</param>
    /// <param name="value">解析到的数值字符串。</param>
    /// <param name="ignoreExceptions">指示在解析失败时是否忽略异常并保留原值。</param>
    public static void AssignTo(ref sbyte? target, ReadOnlySpan<char> value, bool ignoreExceptions = false)
    {
        var input = GetInput(value);
        var success = sbyte.TryParse(input, out var number) || sbyte.TryParse(input, IntegerStyles, null, out number);
        SetValue(ref target, value, success, number, ignoreExceptions);
    }

    /// <summary>
    /// 当命令行输入了一个数值参数时，调用此方法将其解析为 <see langword="short"/> 并赋值。
    /// </summary>
    /// <param name="target">要赋值的目标变量。</param>
    /// <param name="value">解析到的数值字符串。</param>
    /// <param name="ignoreExceptions">指示在解析失败时是否忽略异常并保留原值。</param>
    public static void AssignTo(ref short? target, ReadOnlySpan<char> value, bool ignoreExceptions = false)
    {
        var input = GetInput(value);
        var success = short.TryParse(input, out var number) || short.TryParse(input, IntegerStyles, null, out number);
        SetValue(ref target, value, success, number, ignoreExceptions);
    }

    /// <summary>
    /// 当命令行输入了一个数值参数时，调用此方法将其解析为 <see langword="ushort"/> 并赋值。
    /// </summary>
    /// <param name="target">要赋值的目标变量。</param>
    /// <param name="value">解析到的数值字符串。</param>
    /// <param name="ignoreExceptions">指示在解析失败时是否忽略异常并保留原值。</param>
    public static void AssignTo(ref ushort? target, ReadOnlySpan<char> value, bool ignoreExceptions = false)
    {
        var input = GetInput(value);
        var success = ushort.TryParse(input, out var number) || ushort.TryParse(input, IntegerStyles, null, out number);
        SetValue(ref target, value, success, number, ignoreExceptions);
    }

    /// <summary>
    /// 当命令行输入了一个数值参数时，调用此方法将其解析为 <see langword="int"/> 并赋值。
    /// </summary>
    /// <param name="target">要赋值的目标变量。</param>
    /// <param name="value">解析到的数值字符串。</param>
    /// <param name="ignoreExceptions">指示在解析失败时是否忽略异常并保留原值。</param>
    public static void AssignTo(ref int? target, ReadOnlySpan<char> value, bool ignoreExceptions = false)
    {
        var input = GetInput(value);
        var success = int.TryParse(input, out var number) || int.TryParse(input, IntegerStyles, null, out number);
        SetValue(ref target, value, success, number, ignoreExceptions);
    }

    /// <summary>
    /// 当命令行输入了一个数值参数时，调用此方法将其解析为 <see langword="uint"/> 并赋值。
    /// </summary>
    /// <param name="target">要赋值的目标变量。</param>
    /// <param name="value">解析到的数值字符串。</param>
    /// <param name="ignoreExceptions">指示在解析失败时是否忽略异常并保留原值。</param>
    public static void AssignTo(ref uint? target, ReadOnlySpan<char> value, bool ignoreExceptions = false)
    {
        var input = GetInput(value);
        var success = uint.TryParse(input, out var number) || uint.TryParse(input, IntegerStyles, null, out number);
        SetValue(ref target, value, success, number, ignoreExceptions);
    }

    /// <summary>
    /// 当命令行输入了一个数值参数时，调用此方法将其解析为 <see langword="long"/> 并赋值。
    /// </summary>
    /// <param name="target">要赋值的目标变量。</param>
    /// <param name="value">解析到的数值字符串。</param>
    /// <param name="ignoreExceptions">指示在解析失败时是否忽略异常并保留原值。</param>
    public static void AssignTo(ref long? target, ReadOnlySpan<char> value, bool ignoreExceptions = false)
    {
        var input = GetInput(value);
        var success = long.TryParse(input, out var number) || long.TryParse(input, IntegerStyles, null, out number);
        SetValue(ref target, value, success, number, ignoreExceptions);
    }

    /// <summary>
    /// 当命令行输入了一个数值参数时，调用此方法将其解析为 <see langword="ulong"/> 并赋值。
    /// </summary>
    /// <param name="target">要赋值的目标变量。</param>
    /// <param name="value">解析到的数值字符串。</param>
    /// <param name="ignoreExceptions">指示在解析失败时是否忽略异常并保留原值。</param>
    public static void AssignTo(ref ulong? target, ReadOnlySpan<char> value, bool ignoreExceptions = false)
    {
        var input = GetInput(value);
        var success = ulong.TryParse(input, out var number) || ulong.TryParse(input, IntegerStyles, null, out number);
        SetValue(ref target, value, success, number, ignoreExceptions);
    }

    /// <summary>
    /// 当命令行输入了一个数值参数时，调用此方法将其解析为 <see langword="decimal"/> 并赋值。
    /// </summary>
    /// <param name="target">要赋值的目标变量。</param>
    /// <param name="value">解析到的数值字符串。</param>
    /// <param name="ignoreExceptions">指示在解析失败时是否忽略异常并保留原值。</param>
    public static void AssignTo(ref decimal? target, ReadOnlySpan<char> value, bool ignoreExceptions = false)
    {
        var success = decimal.TryParse(GetInput(value), out var number);
        SetValue(ref target, value, success, number, ignoreExceptions);
    }

    /// <summary>
    /// 当命令行输入了一个数值参数时，调用此方法将其解析为 <see langword="float"/> 并赋值。
    /// </summary>
    /// <param name="target">要赋值的目标变量。</param>
    /// <param name="value">解析到的数值字符串。</param>
    /// <param name="ignoreExceptions">指示在解析失败时是否忽略异常并保留原值。</param>
    public static void AssignTo(ref float? target, ReadOnlySpan<char> value, bool ignoreExceptions = false)
    {
        var success = float.TryParse(GetInput(value), NumberStyles.Number, null, out var number)
            && !float.IsInfinity(number) && !float.IsNaN(number);
        SetValue(ref target, value, success, number, ignoreExceptions);
    }

    /// <summary>
    /// 当命令行输入了一个数值参数时，调用此方法将其解析为 <see langword="double"/> 并赋值。
    /// </summary>
    /// <param name="target">要赋值的目标变量。</param>
    /// <param name="value">解析到的数值字符串。</param>
    /// <param name="ignoreExceptions">指示在解析失败时是否忽略异常并保留原值。</param>
    public static void AssignTo(ref double? target, ReadOnlySpan<char> value, bool ignoreExceptions = false)
    {
        var success = double.TryParse(GetInput(value), NumberStyles.Number, null, out var number)
            && !double.IsInfinity(number) && !double.IsNaN(number);
        SetValue(ref target, value, success, number, ignoreExceptions);
    }
}
