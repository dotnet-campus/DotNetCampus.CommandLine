using System.ComponentModel;
using System.Runtime.CompilerServices;
using DotNetCampus.Cli.Compiler;
using DotNetCampus.Cli.Exceptions;
using Cat = DotNetCampus.Cli.Utils.Parsers.CommandArgumentType;

namespace DotNetCampus.Cli.Utils.Parsers;

/// <summary>
/// 通用的命令行参数解析器。（此解析器不可解析 URL 类型的参数。）
/// </summary>
public readonly ref struct CommandLineParser
{
    private readonly CommandLine _commandLine;
    private readonly ICommandObjectBuilder? _builder;
    private readonly string _commandObjectName;
    private readonly int _commandCount;
    private readonly bool _caseSensitive;
    private readonly CommandNamingPolicy _namingPolicy;

    /// <summary>
    /// 通用的命令行参数解析器。（此解析器不可解析 URL 类型的参数。）
    /// </summary>
    /// <param name="commandLine">要解析的命令行参数。</param>
    /// <param name="builder">配合此解析器使用，用于将解析结果赋值给命令对象。</param>
    /// <param name="commandObjectName">正在解析此参数的命令对象的名称。</param>
    /// <param name="commandCount">主命令/子命令/多级子命令的数量。在解析时，要跳过这些命令。</param>
    public CommandLineParser(CommandLine commandLine, ICommandObjectBuilder builder, string commandObjectName, int commandCount)
        : this(commandLine, commandObjectName, commandCount)
    {
        _builder = builder;
    }

    private CommandLineParser(CommandLine commandLine, string commandObjectName, int commandCount)
    {
        _commandLine = commandLine;
        _commandObjectName = commandObjectName;
        _commandCount = commandCount;
        var isUrl = commandLine.MatchedUrlScheme is not null;
        Style = isUrl
            ? CommandLineStyle.Url
            : commandLine.ParsingOptions.Style;
        _namingPolicy = Style.NamingPolicy;
        OptionPrefix = Style.OptionPrefix;
        _caseSensitive = Style.CaseSensitive;
        SupportsLongOption = Style.SupportsLongOption;
        SupportsShortOption = Style.SupportsShortOption;
        SupportsShortOptionCombination = Style.SupportsShortOptionCombination;
        SupportsMultiCharShortOption = Style.SupportsMultiCharShortOption;
        SupportsShortOptionValueWithoutSeparator = Style.SupportsShortOptionValueWithoutSeparator;
        SupportsSpaceSeparatedOptionValue = Style.SupportsSpaceSeparatedOptionValue;
        SupportsExplicitBooleanOptionValue = Style.SupportsExplicitBooleanOptionValue;
        SupportsSpaceSeparatedCollectionValues = Style.SupportsSpaceSeparatedCollectionValues;
        UnknownOptionTakesValue = Style.UnknownOptionTakesValue;
        UnknownArgumentsHandling = commandLine.ParsingOptions.UnknownArgumentsHandling;
    }

    /// <summary>
    /// 获取解析命令行时所使用的各种选项。
    /// </summary>
    internal CommandLineStyle Style { get; }

    /// <inheritdoc cref="CommandLineStyle.OptionPrefix"/>
    internal CommandOptionPrefix OptionPrefix { get; }

    /// <inheritdoc cref="CommandLineStyle.UnknownOptionTakesValue"/>
    public UnknownOptionBehavior UnknownOptionTakesValue { get; }

    /// <inheritdoc cref="CommandLineStyle.SupportsLongOption"/>
    internal bool SupportsLongOption { get; }

    /// <inheritdoc cref="CommandLineStyle.SupportsShortOption"/>
    internal bool SupportsShortOption { get; }

    /// <inheritdoc cref="CommandLineStyle.SupportsShortOptionCombination"/>
    internal bool SupportsShortOptionCombination { get; }

    /// <inheritdoc cref="CommandLineStyle.SupportsMultiCharShortOption"/>
    internal bool SupportsMultiCharShortOption { get; }

    /// <inheritdoc cref="CommandLineStyle.SupportsShortOptionValueWithoutSeparator"/>
    internal bool SupportsShortOptionValueWithoutSeparator { get; }

    /// <inheritdoc cref="CommandLineStyle.SupportsSpaceSeparatedOptionValue"/>
    internal bool SupportsSpaceSeparatedOptionValue { get; }

    /// <inheritdoc cref="CommandLineStyle.SupportsExplicitBooleanOptionValue"/>
    internal bool SupportsExplicitBooleanOptionValue { get; }

    /// <inheritdoc cref="CommandLineStyle.SupportsSpaceSeparatedCollectionValues"/>
    internal bool SupportsSpaceSeparatedCollectionValues { get; }

    /// <inheritdoc cref="CommandLineParsingOptions.UnknownArgumentsHandling"/>
    public UnknownCommandArgumentHandling UnknownArgumentsHandling { get; }

    /// <summary>
    /// 获取默认的选项值处理器（默认的选项处理器仅为了避免代码错误产生误用，实际永远不会被使用）。
    /// </summary>
    private static OptionValueMatch DefaultOptionValueHandler => new OptionValueMatch(-1, OptionValueType.Normal);

    /// <summary>
    /// 解析命令行参数，并返回解析结果。
    /// </summary>
    /// <returns>命令行参数解析结果。</returns>
    public CommandLineParsingResult Parse()
    {
        var builder = _builder!;
        return ParseCore(ref builder);
    }

    /// <summary>
    /// 供源生成器调用。按引用向结构体命令对象创建器写入解析结果，避免装箱以及在值拷贝上赋值。
    /// </summary>
    /// <typeparam name="TBuilder">实现 <see cref="ICommandObjectBuilder"/> 的结构体命令对象创建器类型。</typeparam>
    /// <param name="commandLine">要解析的命令行参数。</param>
    /// <param name="builder">配合此解析器使用，用于接收解析结果并构造命令对象的创建器。</param>
    /// <param name="commandObjectName">正在解析此参数的命令对象的名称。</param>
    /// <param name="commandCount">主命令/子命令/多级子命令的数量。在解析时，要跳过这些命令。</param>
    /// <returns>命令行参数解析结果。</returns>
    [EditorBrowsable(EditorBrowsableState.Never)]
    public static CommandLineParsingResult ParseGenerated<TBuilder>(CommandLine commandLine, ref TBuilder builder, string commandObjectName, int commandCount)
        where TBuilder : struct, ICommandObjectBuilder
    {
        return new CommandLineParser(commandLine, commandObjectName, commandCount).ParseCore(ref builder);
    }

    /// <summary>
    /// 执行命令行参数解析的核心状态机，并将解析结果写入指定的命令对象创建器。
    /// </summary>
    /// <typeparam name="TBuilder">实现 <see cref="ICommandObjectBuilder"/> 的命令对象创建器类型。</typeparam>
    /// <param name="builder">按引用传递的命令对象创建器，用于承接解析过程中写入的字段状态。</param>
    /// <returns>命令行参数解析结果。</returns>
    /// <remarks>
    /// 整个解析调用链（包括 <see cref="AssignOptionValue{TBuilder}"/>）必须全程以 <see langword="ref"/> 传递 <paramref name="builder"/>：
    /// 当 <typeparamref name="TBuilder"/> 为结构体（如源生成器生成的栈上解析状态或全栈创建器）时，按值传递会导致对结构体字段的赋值落在临时副本上，无法写回原实例；
    /// 通过接口引用传递则会触发装箱并重新引入堆分配与虚调用。
    /// </remarks>
    private CommandLineParsingResult ParseCore<TBuilder>(ref TBuilder builder)
        where TBuilder : ICommandObjectBuilder
    {
        var result = CommandLineParsingResult.Success;
        var arguments = _commandLine.CommandLineArguments;
        var currentOption = OptionValueMatch.NotMatch;
        var currentPositionArgumentIndex = 0;
        var lastState = Cat.Start;

        for (var index = _commandCount; index < arguments.Count; index++)
        {
            var argument = arguments[index];

            // 状态机状态转移。
            var part = new CommandArgumentPart(this, argument, lastState, currentOption.ValueType);
            part.Parse();
            var (state, optionName, value) = part;
            lastState = state;

            // 应用新状态下的值。
            switch (state)
            {
                case Cat.LongOption or Cat.ShortOption or Cat.Option:
                {
                    // 如果当前是一个选项，则记录下来，供后面解析选项值时使用。
                    var optionMatch = state switch
                    {
                        Cat.LongOption => builder.MatchLongOption(optionName, _caseSensitive, _namingPolicy),
                        Cat.ShortOption => builder.MatchShortOption(optionName, _caseSensitive),
                        _ => builder.MatchLongOption(optionName, _caseSensitive, _namingPolicy) switch
                        {
                            { ValueType: OptionValueType.NotExist } => builder.MatchShortOption(optionName, _caseSensitive),
                            var t => t,
                        },
                    };
                    if (optionMatch.ValueType is OptionValueType.NotExist)
                    {
                        // 如果选项不存在，则报告错误。
                        optionMatch = optionMatch.HandleNotExist(UnknownOptionTakesValue);
                        result = CommandLineParsingResult.OptionalArgumentNotFound(_commandLine, index, _commandObjectName, optionName, state.IsLongOption())
                            .Combine(result, UnknownArgumentsHandling);
                    }
                    if (optionMatch.ValueType is OptionValueType.Boolean)
                    {
                        // 布尔选项必须立即赋值，因为后面是不一定需要跟值的。
                        result = AssignOptionValue(ref builder, optionMatch, []).Combine(result, UnknownArgumentsHandling);
                    }
                    currentOption = optionMatch;
                    break;
                }
                case Cat.OptionValue:
                {
                    result = AssignOptionValue(ref builder, currentOption, value, argument).Combine(result, UnknownArgumentsHandling);
                    if (currentOption.ValueType is not OptionValueType.List)
                    {
                        // 如果不是集合，那么此选项已经结束。
                        // 清空上一个选项，避免误用。
                        currentOption = DefaultOptionValueHandler;
                    }
                    break;
                }
                case Cat.PositionalArgument or Cat.PostPositionalArgument:
                {
                    var positionalArgumentMatch = builder.MatchPositionalArguments(value, currentPositionArgumentIndex);
                    if (positionalArgumentMatch.ValueType is PositionalArgumentValueType.NotExist)
                    {
                        // 如果位置参数不存在，则报告错误。
                        result = CommandLineParsingResult.PositionalArgumentNotFound(_commandLine, index, _commandObjectName, currentPositionArgumentIndex)
                            .Combine(result, UnknownArgumentsHandling);
                    }
                    currentPositionArgumentIndex++;
                    if (positionalArgumentMatch.ValueType is not PositionalArgumentValueType.NotExist)
                    {
                        builder.AssignPropertyValue(positionalArgumentMatch.PropertyIndex, [], value, argument);
                    }
                    break;
                }
                case Cat.LongOptionWithValue or Cat.ShortOptionWithValue or Cat.OptionWithValue:
                {
                    var optionMatch = state switch
                    {
                        Cat.LongOptionWithValue => builder.MatchLongOption(optionName, _caseSensitive, _namingPolicy),
                        Cat.ShortOptionWithValue => builder.MatchShortOption(optionName, _caseSensitive),
                        _ => builder.MatchLongOption(optionName, _caseSensitive, _namingPolicy) switch
                        {
                            { ValueType: OptionValueType.NotExist } => builder.MatchShortOption(optionName, _caseSensitive),
                            var t => t,
                        },
                    };
                    if (optionMatch.ValueType is OptionValueType.NotExist)
                    {
                        // 如果选项不存在，则报告错误。
                        result = CommandLineParsingResult.OptionalArgumentNotFound(_commandLine, index, _commandObjectName, optionName, state.IsLongOption())
                            .Combine(result, UnknownArgumentsHandling);
                    }
                    else
                    {
                        result = AssignOptionValue(ref builder, optionMatch, value).Combine(result, UnknownArgumentsHandling);
                    }
                    break;
                }
                case Cat.ErrorOption:
                {
                    // 如果当前参数疑似选项但解析失败，则报告错误。
                    result = CommandLineParsingResult.OptionalArgumentParseError(_commandLine, index, _commandObjectName)
                        .Combine(result, UnknownArgumentsHandling);
                    break;
                }
                case Cat.MultiShortOptions:
                {
                    var name = optionName;
                    if (SupportsMultiCharShortOption)
                    {
                        // 如果支持多字符短选项，则优先作为多字符短选项处理。
                        var optionMatch = builder.MatchShortOption(name, _caseSensitive);
                        if (optionMatch.ValueType is not OptionValueType.NotExist)
                        {
                            // 多字符短选项存在，则作为多字符短选项处理。
                            if (optionMatch.ValueType is OptionValueType.Boolean)
                            {
                                // 布尔选项必须立即赋值，因为后面是不一定需要跟值的。
                                result = AssignOptionValue(ref builder, optionMatch, []).Combine(result, UnknownArgumentsHandling);
                            }
                            // 短选项已经无歧义地确定为了正常短选项了。
                            lastState = Cat.ShortOption;
                            currentOption = optionMatch;
                            break;
                        }
                        // 如果选项不存在，则可能是其他短选项类型。
                    }
                    if (!SupportsShortOptionCombination && !SupportsShortOptionValueWithoutSeparator)
                    {
                        // 如果既不支持组合短选项，也不支持无分隔符带值的短选项，则报告错误。
                        result = CommandLineParsingResult.OptionalArgumentNotFound(_commandLine, index, _commandObjectName, name, false)
                            .Combine(result, UnknownArgumentsHandling);
                        break;
                    }
                    var first = name[..1];
                    var others = name[1..];
                    var firstOptionMatch = builder.MatchShortOption(first, _caseSensitive);
                    if (SupportsShortOptionCombination && firstOptionMatch.ValueType is OptionValueType.Boolean)
                    {
                        // 第一个字符是布尔选项，则可能是组合，也可能跟值。
                        var parsedBoolean = ParseBoolean(others);
                        // 后面是一个布尔值。
                        if (parsedBoolean is { } @bool)
                        {
                            result = AssignOptionValue(ref builder, firstOptionMatch, @bool.ToBooleanSpan()).Combine(result, UnknownArgumentsHandling);
                            break;
                        }
                        // 后面不是布尔值。而由于第一个是布尔值，所以后面必须全是布尔值才能组合。
                        AssignOptionValue(ref builder, firstOptionMatch, []);
                        for (var i = 0; i < others.Length; i++)
                        {
                            var n = others.Slice(i, 1);
                            var optionMatch = builder.MatchShortOption(n, _caseSensitive);
                            if (optionMatch.ValueType is OptionValueType.Boolean)
                            {
                                // 仍是布尔选项，继续赋值。
                                AssignOptionValue(ref builder, optionMatch, []);
                            }
                            else if (optionMatch.ValueType is OptionValueType.NotExist)
                            {
                                // 后面的某个组合选项不存在了，报告错误。
                                result = CommandLineParsingResult.OptionalArgumentNotFound(_commandLine, index, _commandObjectName, n, false)
                                    .Combine(result, UnknownArgumentsHandling);
                                break;
                            }
                            else
                            {
                                // 后面的某个组合选项不是布尔选项，报告不可组合错误。
                                result = CommandLineParsingResult.OptionalArgumentCombinationIsNotBoolean(_commandLine, index, _commandObjectName, n)
                                    .Combine(result, UnknownArgumentsHandling);
                                break;
                            }
                        }
                        // 所有字符都处理完毕，组合成功或失败。
                        break;
                    }
                    if (SupportsShortOptionValueWithoutSeparator && firstOptionMatch.ValueType is not OptionValueType.Boolean and not OptionValueType.NotExist)
                    {
                        // 第一个字符不是布尔选项，则不允许组合，后面只可能是值（无分隔符带值的短选项）。
                        result = AssignOptionValue(ref builder, firstOptionMatch, others).Combine(result, UnknownArgumentsHandling);
                        break;
                    }
                    // 能进到这里，说明短选项的上述三种情况都不满足，应该报告错误。
                    result = CommandLineParsingResult.OptionalArgumentNotFound(_commandLine, index, _commandObjectName, name, false)
                        .Combine(result, UnknownArgumentsHandling);
                    break;
                }
                // 其他状态要么已经处理过了，要不还未处理，要么不需要处理，所以不需要做任何事情。
            }
        }

        return result;
    }

    /// <summary>
    /// 配合源生成器生成的匹配结果，将选项值赋值给指定索引处的属性。
    /// </summary>
    /// <typeparam name="TBuilder">实现 <see cref="ICommandObjectBuilder"/> 的命令对象创建器类型。</typeparam>
    /// <param name="builder">接收解析结果的命令对象创建器。</param>
    /// <param name="match">源生成器生成的匹配结果。</param>
    /// <param name="value">选项值。</param>
    /// <param name="originalValue">
    /// 独立参数对应的原始字符串实例；对于选项名与值位于同一参数中的选项（如 <c>--scene=motion</c>）或短选项组合则为 <see langword="null"/>。
    /// 注意：在显式布尔值场景（如 <c>--verbose true</c>）下，<paramref name="value"/> 已被规范化为 <c>"1"</c> 或 <c>"0"</c>，此时本参数仍为原始参数字符串，不会直接透传给 <see cref="ICommandObjectBuilder.AssignPropertyValue"/>。
    /// </param>
    /// <returns>命令行参数解析结果。</returns>
    /// <remarks>
    /// 将最常见的普通值与无显式值的布尔选项保留在内联热路径中，其余需要解析或切分的选项类型拆分到
    /// <see cref="AssignSpecialOptionValue{TBuilder}"/>，以控制内联代码规模，提高常见路径的执行效率。
    /// </remarks>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private CommandLineParsingResult AssignOptionValue<TBuilder>(ref TBuilder builder, OptionValueMatch match, ReadOnlySpan<char> value, string? originalValue = null)
        where TBuilder : ICommandObjectBuilder
    {
        // 普通值
        if (match.ValueType is OptionValueType.Normal)
        {
            builder.AssignPropertyValue(match.PropertyIndex, [], value, originalValue);
            return CommandLineParsingResult.Success;
        }
        // 未显式指定值的布尔选项
        if (match.ValueType is OptionValueType.Boolean && value.IsEmpty)
        {
            builder.AssignPropertyValue(match.PropertyIndex, [], true.ToBooleanSpan());
            return CommandLineParsingResult.Success;
        }
        return AssignSpecialOptionValue(ref builder, match, value, originalValue);
    }

    /// <summary>
    /// 处理除普通值与无显式值布尔选项之外的特殊选项值（显式布尔值、集合、字典以及未知选项占位）。
    /// </summary>
    /// <typeparam name="TBuilder">实现 <see cref="ICommandObjectBuilder"/> 的命令对象创建器类型。</typeparam>
    /// <param name="builder">接收解析结果的命令对象创建器。</param>
    /// <param name="match">源生成器生成的匹配结果。</param>
    /// <param name="value">选项值。</param>
    /// <param name="originalValue">
    /// 独立参数对应的原始字符串实例；对于选项名与值位于同一参数中的选项（如 <c>--scene=motion</c>）或短选项组合则为 <see langword="null"/>。
    /// 仅在未发生值规范化与分隔符切分时才会透传给 <see cref="ICommandObjectBuilder.AssignPropertyValue"/>。
    /// </param>
    /// <returns>命令行参数解析结果。</returns>
    private CommandLineParsingResult AssignSpecialOptionValue<TBuilder>(ref TBuilder builder, OptionValueMatch match, ReadOnlySpan<char> value, string? originalValue)
        where TBuilder : ICommandObjectBuilder
    {
        var result = CommandLineParsingResult.Success;
        switch (match.ValueType)
        {
            // 布尔值
            case OptionValueType.Boolean:
            {
                var booleanValue = ParseBoolean(value);
                if (booleanValue is { } @bool)
                {
                    var finalValue = @bool.ToBooleanSpan();
                    builder.AssignPropertyValue(match.PropertyIndex, [], finalValue);
                }
                else
                {
                    result = CommandLineParsingResult.BooleanValueParseError(_commandLine, value).Combine(result, UnknownArgumentsHandling);
                }
                break;
            }
            case OptionValueType.List:
            {
                var separators = Style.CollectionValueSeparators;
                var start = 0;
                while (start < value.Length)
                {
                    var index = value[start..].IndexOfAny(separators);
                    if (index < 0)
                    {
                        // 剩余部分没有分隔符，全部作为一个值；若未经过切分（start == 0），可直接复用原始字符串。
                        builder.AssignPropertyValue(match.PropertyIndex, [], value[start..], start == 0 ? originalValue : null);
                        break;
                    }
                    if (index > 0)
                    {
                        // 截取分隔符前的部分作为一个值。
                        builder.AssignPropertyValue(match.PropertyIndex, [], value.Slice(start, index));
                    }
                    // 跳过分隔符，继续处理后续部分。
                    start += index + 1;
                }
                break;
            }
            case OptionValueType.Dictionary:
            {
                var separators = Style.CollectionValueSeparators;
                var start = 0;
                while (start < value.Length)
                {
                    var index = value[start..].IndexOfAny(separators);
                    if (index < 0)
                    {
                        // 剩余部分没有分隔符，全部作为一个值。
                        result = SplitKeyValue(value[start..], out var k, out var v).Combine(result, UnknownArgumentsHandling);
                        builder.AssignPropertyValue(match.PropertyIndex, k, v);
                        break;
                    }
                    if (index > 0)
                    {
                        // 截取分隔符前的部分作为一个值。
                        result = SplitKeyValue(value.Slice(start, index), out var k, out var v).Combine(result, UnknownArgumentsHandling);
                        builder.AssignPropertyValue(match.PropertyIndex, k, v);
                    }
                    // 跳过分隔符，继续处理后续部分。
                    start += index + 1;
                }
                break;
            }
            case OptionValueType.NotExistButTakesOptionalValue or OptionValueType.NotExistButTakesAllValues:
            {
                // 不存在的选项，但允许接受值。
                // 此时不能做任何事，等全部解析完成后报告异常。
                break;
            }
            default:
            {
                throw new CommandLineException("Unreachable code.");
            }
        }
        return result;
    }

    private CommandLineParsingResult SplitKeyValue(ReadOnlySpan<char> item,
        out ReadOnlySpan<char> key, out ReadOnlySpan<char> value)
    {
        // 截至目前，所有的字典类型都使用 key=value 形式，如果将来新增的风格有其他符号，我们再用一样的分隔符方式来配置。
        var index = item.IndexOf('=');
        if (index < 0)
        {
            key = item;
            value = [];
            return CommandLineParsingResult.DictionaryValueParseError(_commandLine, item);
        }
        key = item[..index];
        value = item[(index + 1)..];
        return CommandLineParsingResult.Success;
    }

    internal static bool? ParseBoolean(ReadOnlySpan<char> value)
    {
        if (value.Length <= 4 && (
                value.Equals("true".AsSpan(), StringComparison.OrdinalIgnoreCase) ||
                value.Equals("yes".AsSpan(), StringComparison.OrdinalIgnoreCase) ||
                value.Equals("on".AsSpan(), StringComparison.OrdinalIgnoreCase) ||
                value.Equals("1".AsSpan(), StringComparison.OrdinalIgnoreCase) ||
                value.Length is 0))
        {
            return true;
        }
        if (value.Length is > 0 and <= 5 && (
                value.Equals("false".AsSpan(), StringComparison.OrdinalIgnoreCase) ||
                value.Equals("no".AsSpan(), StringComparison.OrdinalIgnoreCase) ||
                value.Equals("off".AsSpan(), StringComparison.OrdinalIgnoreCase) ||
                value.Equals("0".AsSpan(), StringComparison.OrdinalIgnoreCase)))
        {
            return false;
        }
        return null;
    }
}

/// <summary>
/// 这是命令行解析状态机中的其中一个状态。当调用 <see cref="Parse"/> 方法后，此对象会被修改以转移到新的状态。
/// </summary>
internal ref struct CommandArgumentPart
{
    private readonly CommandLineParser _parser;
    private readonly string _argument;
    private readonly Cat _lastType;
    private readonly OptionValueType _lastOptionType;

    /// <summary>
    /// 辅助解析命令行参数中的其中一个参数。
    /// </summary>
    /// <param name="parser">正在使用的命令行参数解析器。</param>
    /// <param name="argument">要解析的参数。</param>
    /// <param name="lastType">上一个参数的类型，初始为 <see cref="CommandArgumentType.Start"/>。</param>
    /// <param name="lastOptionType">上一个参数的选项值类型，如果上一个参数不是选项，则为默认值。</param>
    public CommandArgumentPart(CommandLineParser parser, string argument, Cat lastType, OptionValueType lastOptionType)
    {
        _parser = parser;
        _argument = argument;
        _lastType = lastType;
        _lastOptionType = lastOptionType;
    }

    /// <summary>
    /// 解析完成后，发现此参数的类型。
    /// </summary>
    public Cat Type { get; private set; }

    /// <summary>
    /// 如果此参数是一个选项（长选项或短选项），则为此选项的名称；否则为默认值。
    /// </summary>
    public ReadOnlySpan<char> Option { get; private set; }

    /// <summary>
    /// 如果此参数包含值（位置参数或选项值），则为此值；否则为默认值。
    /// </summary>
    public ReadOnlySpan<char> Value { get; private set; }

    /// <summary>
    /// 将此参数解构为各个部分。
    /// </summary>
    /// <param name="type">此参数的类型。</param>
    /// <param name="optionName">如果此参数是一个选项（长选项或短选项），则为此选项的名称；否则为默认值。</param>
    /// <param name="value">如果此参数包含值（位置参数或选项值），则为此值；否则为默认值。</param>
    public void Deconstruct(out Cat type, out ReadOnlySpan<char> optionName, out ReadOnlySpan<char> value)
    {
        type = Type;
        optionName = Option;
        value = Value;
    }

    /// <summary>
    /// 以上一个状态为基准，解析当前参数，并转移到新的状态。
    /// </summary>
    /// <returns>
    /// 返回值没有意义，纯粹为了使用 switch 表达式。
    /// </returns>
    public void Parse() => _ = _lastType switch
    {
        Cat.Start or Cat.Command => ParseCommandRegion(),
        Cat.PositionalArgumentSeparator or Cat.PostPositionalArgument => ParsePostPositionalArgumentRegion(),
        _ => ParseOptionAndPositionalArgumentRegion(),
    };

    /// <summary>
    /// 起点/命令/子命令区 --> 命令/子命令区
    /// 起点/命令/子命令区 --> 选项和位置参数混合区
    /// </summary>
    private bool ParseCommandRegion()
    {
        // 由于命令已提前跳过，所以这里直接进入选项和位置参数混合区。
        return ParseOptionAndPositionalArgumentRegion();
    }

    /// <summary>
    /// 选项和位置参数混合区 --> 后置位置参数区
    /// 选项和位置参数混合区 --> 选项和位置参数混合区
    /// </summary>
    private bool ParseOptionAndPositionalArgumentRegion()
    {
        // 只有使用双前缀的风格才支持后置位置参数区。
        var isPostPositionalArgument = _parser.OptionPrefix is CommandOptionPrefix.DoubleDash or CommandOptionPrefix.Any
                                       && string.Equals(_argument, "--", StringComparison.Ordinal);
        if (isPostPositionalArgument)
        {
            Type = Cat.PositionalArgumentSeparator;
            return true;
        }

        var isManyValueType = _lastOptionType is OptionValueType.List or OptionValueType.Dictionary or OptionValueType.NotExistButTakesAllValues;
        return _lastType switch
        {
            // 上一个是起点或命令，后面只能是新的选项或位置参数。
            Cat.Start or Cat.Command => ParseOptionOrPositionalArgument(),
            // 值已经被上一个选项消费掉了，必须是新的选项或位置参数。
            Cat.PositionalArgument or Cat.LongOptionWithValue or Cat.ShortOptionWithValue or Cat.OptionWithValue => ParseOptionOrPositionalArgument(),
            // 多个短选项，后面不允许带值。
            Cat.MultiShortOptions => ParseOptionOrPositionalArgument(),
            // 上一个是选项。
            Cat.LongOption or Cat.ShortOption or Cat.Option => (_lastOptionType switch
            {
                // 如果是布尔选项，则后面只能跟布尔值，否则只能是新的选项或位置参数。
                OptionValueType.Boolean when _parser.SupportsExplicitBooleanOptionValue => ParseBooleanOptionValueOrNewOptionOrPositionalArgument(),
                // 如果是布尔选项，但不支持显式布尔值，则只能是新的选项或位置参数。
                OptionValueType.Boolean => ParseOptionOrPositionalArgument(),
                // 如果是集合选项，则后面可以跟多个值，直到遇到新的选项或位置参数分隔符为止。
                OptionValueType.List or OptionValueType.Dictionary => ParseOptionValueOrNewOptionOrPositionalArgument(isManyValueType),
                // 如果是不存在的选项，则根据后面能否接受值来决定。
                OptionValueType.NotExistAndTakesNoValue => ParseOptionOrPositionalArgument(),
                OptionValueType.NotExistButTakesOptionalValue or OptionValueType.NotExistButTakesAllValues =>
                    ParseOptionValueOrNewOptionOrPositionalArgument(isManyValueType),
                // 如果是普通选项，则后面只能是选项值。
                _ => ParseOptionValue(_argument.AsSpan()),
            }),
            // 上一个是选项的值。
            Cat.OptionValue => (_lastOptionType switch
            {
                // 只有集合才可以继续跟值（且必须允许），其他都要解析为新的选项或位置参数。
                OptionValueType.List or OptionValueType.Dictionary when _parser.SupportsSpaceSeparatedCollectionValues =>
                    ParseOptionValueOrNewOptionOrPositionalArgument(isManyValueType),
                // 如果是不存在的选项，则只有在允许后面跟值，且允许空格分隔值的情况下，才可以继续跟值。
                OptionValueType.NotExistButTakesAllValues when _parser.SupportsSpaceSeparatedCollectionValues =>
                    ParseOptionValueOrNewOptionOrPositionalArgument(isManyValueType),
                // 解析为新的选项或位置参数。
                _ => ParseOptionOrPositionalArgument(),
            }),
            _ => throw new InvalidOperationException($"解析上一个参数时已进入错误的状态：{_lastType}。"),
        };
    }

    /// <summary>
    /// 后置位置参数区 --> 后置位置参数区
    /// </summary>
    private bool ParsePostPositionalArgumentRegion()
    {
        Type = Cat.PostPositionalArgument;
        Value = _argument.AsSpan();
        return true;
    }

    /// <summary>
    /// 选项和位置参数混合区（状态内部）
    /// 起点 --> 位置参数
    /// 起点 --> 选项
    /// </summary>
    /// <returns></returns>
    private bool ParseOptionOrPositionalArgument()
    {
        var argument = _argument.AsSpan();
        if (argument.Length is 0)
        {
            // 空字符串，视为位置参数。
            Type = Cat.PositionalArgument;
            Value = argument;
            return true;
        }
        if (argument.Length is 1)
        {
            // 单个字符，确定一下是否是选项分隔符，如果是则要报错。
            var separators = _parser.Style.OptionValueSeparators;
            if (argument.IndexOfAny(separators) >= 0)
            {
                // 仅包含分隔符，视为错误选项。
                Type = Cat.ErrorOption;
                return true;
            }
            // 单个字符（无法组成选项），视为位置参数。
            Type = Cat.PositionalArgument;
            Value = argument;
            return true;
        }

        return _parser.OptionPrefix switch
        {
            CommandOptionPrefix.DoubleDash => (argument[0], argument[1]) switch
            {
                ('-', '-') => ParseLongOptionOrLongOptionWithValue(argument[2..]),
                ('-', _) => ParseShortOptionOrMultiShortOptions(argument[1..]),
                _ => ParsePositionalArgument(argument),
            },
            CommandOptionPrefix.SingleDash => argument[0] switch
            {
                '-' => ParseLongShortOptionOrLongShortOptionWithValue(argument[1..]),
                _ => ParsePositionalArgument(argument),
            },
            CommandOptionPrefix.Slash => argument[0] switch
            {
                '/' => ParseLongShortOptionOrLongShortOptionWithValue(argument[1..]),
                _ => ParsePositionalArgument(argument),
            },
            CommandOptionPrefix.SlashOrDash => argument[0] switch
            {
                '-' or '/' => ParseLongShortOptionOrLongShortOptionWithValue(argument[1..]),
                _ => ParsePositionalArgument(argument),
            },
            CommandOptionPrefix.Any => (argument[0], argument[1]) switch
            {
                ('-', '-') => ParseLongOptionOrLongOptionWithValue(argument[2..]),
                ('-', _) or ('/', _) => ParseLongShortOptionOrLongShortOptionWithValue(argument[1..]),
                _ => ParsePositionalArgument(argument),
            },
            _ => throw new ArgumentOutOfRangeException(),
        };
    }

    private bool ParseLongOptionOrLongOptionWithValue(ReadOnlySpan<char> argument)
    {
        var separators = _parser.Style.OptionValueSeparators;
        var index = argument.IndexOfAny(separators);
        if (index is 0)
        {
            // 没有选项名，报告错误。
            Type = Cat.ErrorOption;
            return true;
        }
        if (index > 0)
        {
            // 带值的长选项。
            Type = Cat.LongOptionWithValue;
            Option = argument[..index];
            Value = argument[(index + 1)..];
            return true;
        }
        // 不带值的长选项。
        Type = Cat.LongOption;
        Option = argument;
        return true;
    }

    private bool ParseShortOptionOrMultiShortOptions(ReadOnlySpan<char> argument)
    {
        var separators = _parser.SupportsShortOptionValueWithoutSeparator
            ? CommandSeparatorChars.Empty
            : _parser.Style.OptionValueSeparators;
        var index = argument.IndexOfAny(separators);
        if (index is 0)
        {
            // 没有选项名，报告错误。
            Type = Cat.ErrorOption;
            return true;
        }
        if (argument.Length is 1)
        {
            // 单独的短选项。
            Type = Cat.ShortOption;
            Option = argument;
            return true;
        }
        if (index > 0)
        {
            if (index is 1 || _parser.SupportsMultiCharShortOption)
            {
                // 带值的短选项。
                Type = Cat.ShortOptionWithValue;
                Option = argument[..index];
                Value = argument[(index + 1)..];
                return true;
            }
            // 分隔符出现在第二个字符之后，但不支持多字符短选项，报告错误。
            Type = Cat.ErrorOption;
            return true;
        }

        // 直接返回，延迟处理。
        Type = Cat.MultiShortOptions;
        Option = argument;
        return true;
    }

    private bool ParseLongShortOptionOrLongShortOptionWithValue(ReadOnlySpan<char> argument)
    {
        var separators = _parser.Style.OptionValueSeparators;
        var index = argument.IndexOfAny(separators);
        if (index is 0)
        {
            // 没有选项名，报告错误。
            Type = Cat.ErrorOption;
            return true;
        }
        if (index > 0)
        {
            // 带值的选项。
            Type = Cat.OptionWithValue;
            Option = argument[..index];
            Value = argument[(index + 1)..];
            return true;
        }
        // 不带值的选项。
        Type = Cat.Option;
        Option = argument;
        return true;
    }

    /// <summary>
    /// 尝试解析布尔值。解析成功则视为选项值，失败则视为新的选项或位置参数。
    /// </summary>
    /// <returns></returns>
    private bool ParseBooleanOptionValueOrNewOptionOrPositionalArgument()
    {
        var argument = _argument;
        var booleanValue = CommandLineParser.ParseBoolean(argument.AsSpan());
        if (booleanValue is true)
        {
            Type = Cat.OptionValue;
            Value = "1".AsSpan();
            return true;
        }
        if (booleanValue is false)
        {
            Type = Cat.OptionValue;
            Value = "0".AsSpan();
            return true;
        }
        return ParseOptionOrPositionalArgument();
    }

    private bool ParseOptionValueOrNewOptionOrPositionalArgument(bool acceptMoreValues)
    {
        var argument = _argument.AsSpan();
        if (argument.Length is 0 or 1)
        {
            // 空参数或单个字符（无法组成选项），视为选项值。
            Type = Cat.OptionValue;
            Value = argument;
            return true;
        }

        var optionPrefix = _parser.OptionPrefix;
        return optionPrefix switch
        {
            CommandOptionPrefix.DoubleDash => (argument[0], argument[1]) switch
            {
                ('-', '-') => ParseLongOptionOrLongOptionWithValue(argument[2..]),
                ('-', _) => ParseShortOptionOrMultiShortOptions(argument[1..]),
                _ when acceptMoreValues => ParseOptionValue(argument),
                _ => ParsePositionalArgument(argument),
            },
            CommandOptionPrefix.SingleDash => argument[0] switch
            {
                '-' => ParseLongShortOptionOrLongShortOptionWithValue(argument[1..]),
                _ when acceptMoreValues => ParseOptionValue(argument),
                _ => ParsePositionalArgument(argument),
            },
            CommandOptionPrefix.Slash => argument[0] switch
            {
                '/' => ParseLongShortOptionOrLongShortOptionWithValue(argument[1..]),
                _ when acceptMoreValues => ParseOptionValue(argument),
                _ => ParsePositionalArgument(argument),
            },
            CommandOptionPrefix.SlashOrDash => argument[0] switch
            {
                '-' or '/' => ParseLongShortOptionOrLongShortOptionWithValue(argument[1..]),
                _ when acceptMoreValues => ParseOptionValue(argument),
                _ => ParsePositionalArgument(argument),
            },
            CommandOptionPrefix.Any => (argument[0], argument[1]) switch
            {
                ('-', '-') => ParseLongOptionOrLongOptionWithValue(argument[2..]),
                ('-', _) or ('/', _) => ParseLongShortOptionOrLongShortOptionWithValue(argument[1..]),
                _ when acceptMoreValues => ParseOptionValue(argument),
                _ => ParsePositionalArgument(argument),
            },
            _ => throw new ArgumentOutOfRangeException(),
        };
    }

    private bool ParseOptionValue(ReadOnlySpan<char> argument)
    {
        Type = Cat.OptionValue;
        Value = argument;
        return true;
    }

    private bool ParsePositionalArgument(ReadOnlySpan<char> argument)
    {
        Type = Cat.PositionalArgument;
        Value = argument;
        return true;
    }
}

file static class Extensions
{
    internal static bool? IsLongOption(this Cat type) => type switch
    {
        Cat.LongOption or Cat.LongOptionWithValue => true,
        Cat.ShortOption or Cat.ShortOptionWithValue or Cat.MultiShortOptions => false,
        _ => null,
    };

    internal static ReadOnlySpan<char> ToBooleanSpan(this bool value) => value switch
    {
        // 用户输入明确指定为 true。
        true => ['1'],
        // 用户输入明确指定为 false。
        false => ['0'],
    };

    internal static OptionValueMatch HandleNotExist(this OptionValueMatch match, UnknownOptionBehavior behavior) => behavior switch
    {
        UnknownOptionBehavior.TakesNoValue => match with { ValueType = OptionValueType.NotExistAndTakesNoValue },
        UnknownOptionBehavior.TakesOptionalValue => match with { ValueType = OptionValueType.NotExistButTakesOptionalValue },
        UnknownOptionBehavior.TakesAllValues => match with { ValueType = OptionValueType.NotExistButTakesAllValues },
        _ => throw new ArgumentOutOfRangeException(nameof(behavior), behavior, null),
    };
}
