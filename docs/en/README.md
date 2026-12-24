# Command Line Parser

| [English][en] | [简体中文][zh-hans] | [繁體中文][zh-hant] |
| ------------- | ------------------- | ------------------- |

[en]: /docs/en/README.md
[zh-hans]: /docs/zh-hans/README.md
[zh-hant]: /docs/zh-hant/README.md

DotNetCampus.CommandLine provides simple and high-performance command line parsing. Benefiting from source generators (and interceptors), it now delivers more efficient parsing and a friendlier development experience. All features live under the `DotNetCampus.Cli` namespace.

## Quick Usage

```csharp
class Program
{
    static void Main(string[] args)
    {
        // Create a new CommandLine instance from the command line arguments
        var commandLine = CommandLine.Parse(args);

        // Parse the command line into an instance of the Options type
        // The source generator automatically performs the parsing; no manual parser creation needed
        var options = commandLine.As<Options>();

        // Next, use your options object to implement other functionality
    }
}
```

You need to define a type that contains the mapping for command line arguments:

```csharp
public class Options
{
    [Option("debug")]
    public required bool IsDebugMode { get; init; }

    [Option('c', "count")]
    public required int TestCount { get; init; }

    [Option('n', "test-name")]
    public string? TestName { get; set; }

    [Option("test-category")]
    public string? TestCategory { get; set; }

    [Option('d', "detail-level")]
    public DetailLevel DetailLevel { get; set; } = DetailLevel.Medium;

    [Value(0, int.MaxValue)]
    public IReadOnlyList<string> TestItems { get; init; } = null!;
}

public enum DetailLevel
{
    Low,
    Medium,
    High,
}
```

Then use different styles of command lines to populate an instance. The library supports multiple styles:

| Style           | Example                                                                                    |
| --------------- | ------------------------------------------------------------------------------------------ |
| DotNet          | `demo.exe 1.txt 2.txt -c:20 --test-name:BenchmarkTest --detail-level=High --debug`         |
| Windows Classic | `demo.exe 1.txt 2.txt 3.txt -c 20 -TestName BenchmarkTest -DetailLevel High -Debug`        |
| CMD             | `demo.exe 1.txt 2.txt 3.txt /c 20 /TestName BenchmarkTest /DetailLevel High /Debug`        |
| Gnu             | `demo.exe 1.txt 2.txt 3.txt -c 20 --test-name BenchmarkTest --detail-level High --debug`   |
| Flexible        | `demo.exe 1.txt 2.txt 3.txt --count:20 /TestName BenchmarkTest --detail-level=High -Debug` |

## Command Line Styles

DotNetCampus.CommandLine supports multiple styles; you can specify one when parsing:

```csharp
// Parse using the .NET CLI style
var commandLine = CommandLine.Parse(args, CommandLineParsingOptions.DotNet);
```

Supported styles include:

- `CommandLineStyle.Flexible` (default): Flexible style offering broad compatibility among styles; case-insensitive
- `CommandLineStyle.DotNet`: .NET CLI style; case-sensitive
- `CommandLineStyle.Gnu`: GNU-compliant style; case-sensitive
- `CommandLineStyle.Posix`: POSIX-compliant style; case-sensitive
- `CommandLineStyle.Windows`: Windows style; case-insensitive, mixing `-` and `/` as option prefixes

By default, their detailed differences are:

| Style                  | Flexible       | DotNet         | Gnu               | Posix         | Windows       | URL               |
| ---------------------- | -------------- | -------------- | ----------------- | ------------- | ------------- | ----------------- |
| Positional args        | Supported      | Supported      | Supported         | Supported     | Supported     | Supported         |
| Trailing args `--`     | Supported      | Supported      | Supported         | Supported     | Not supported | Not supported     |
| Case                   | Insensitive    | Sensitive      | Sensitive         | Sensitive     | Insensitive   | Insensitive       |
| Long options           | Supported      | Supported      | Supported         | Not supported | Supported     | Supported         |
| Short options          | Supported      | Supported      | Supported         | Supported     | Supported     | Not supported     |
| Long option prefixes   | `--` `-` `/`   | `--`           | `--`              | (None)        | `-` `/`       |                   |
| Short option prefixes  | `-` `/`        | `-`            | `-`               | `-`           | `-` `/`       |                   |
| Long option (space)    | --option value | --option value | --option value    | -o value      | -o value      |                   |
| Long option `=`        | --option=value | --option=value | --option=value    |               | -o=value      | option=value      |
| Long option `:`        | --option:value | --option:value |                   |               | -o:value      |                   |
| Short option (space)   | -o value       | -o value       | -o value          | -o value      | -o value      |                   |
| Short option `=`       | -o=value       | -o=value       |                   |               | -o=value      | option=value      |
| Short option `:`       | -o:value       | -o:value       |                   |               | -o:value      |                   |
| Short option inline    |                |                | -ovalue           |               |               |                   |
| Multi-char short opt   | -abc value     | -abc value     |                   |               | -abc value    |                   |
| Long boolean option    | --option       | --option       | --option          |               | -Option       | option            |
| Long boolean ` `       | --option true  | --option true  |                   |               | -Option true  |                   |
| Long boolean `=`       | --option=true  | --option=true  | --option=true[^1] |               | -Option=true  |                   |
| Long boolean `:`       | --option:true  | --option:true  |                   |               | -Option:true  |                   |
| Short boolean option   | -o             | -o             | -o                | -o            | -o            |                   |
| Short boolean ` `      | -o true        | -o true        |                   |               | -o true       |                   |
| Short boolean `=`      | -o=true        | -o=true        |                   |               | -o=true       | option=true       |
| Short boolean `:`      | -o:true        | -o:true        |                   |               | -o:true       |                   |
| Short boolean inline   |                |                | -o1               |               |               |                   |
| Boolean values         | true/false     | true/false     | true/false        | true/false    | true/false    | true/false        |
| Boolean values         | yes/no         | yes/no         | yes/no            | yes/no        | yes/no        | yes/no            |
| Boolean values         | on/off         | on/off         | on/off            | on/off        | on/off        | on/off            |
| Boolean values         | 1/0            | 1/0            | 1/0               | 1/0           | 1/0           | 1/0               |
| Combined short bools   |                |                | -abc              | -abc          |               |                   |
| Collection option      | -o A -o B      | -o A -o B      | -o A -o B         | -o A -o B     | -o A -o B     | option=A&option=B |
| Collection (space)[^2] |                |                |                   |               |               |                   |
| Collection `,`         | -o A,B,C       | -o A,B,C       | -o A,B,C          | -o A,B,C      | -o A,B,C      |                   |
| Collection `;`         | -o A;B;C       | -o A;B;C       | -o A;B;C          | -o A;B;C      | -o A;B;C      |                   |
| Dictionary option      | -o:A=X;B=Y     | -o:A=X;B=Y     |                   |               | -o:A=X;B=Y    |                   |
| Naming                 | --kebab-case   | --kebab-case   | --kebab-case      |               |               | kebab-case        |
| Naming                 | -PascalCase    |                |                   |               | -PascalCase   |                   |
| Naming                 | -camelCase     |                |                   |               | -camelCase    |                   |
| Naming                 | /PascalCase    |                |                   |               | /PascalCase   |                   |
| Naming                 | /camelCase     |                |                   |               | /camelCase    |                   |

[^1]: GNU style does not officially support supplying an explicit value to a boolean option, but since the syntax is unambiguous we additionally allow it.
[^2]: All styles default to not supporting space-separated collections, to avoid ambiguity with positional arguments as much as possible. If you need it, you can enable it via `CommandLineParsingOptions.Style.SupportsSpaceSeparatedCollectionValues`.

Notes:

1. Except for Windows style, all other styles support using `--` to mark the start of trailing positional arguments; everything after is treated as a positional argument. URL style cannot express trailing positionals.
2. Before `--`, options and positional arguments may be interleaved. The rule: an option greedily consumes following tokens as long as they can be accepted by that option; once it can no longer take a token, the remaining tokens (until the next option or `--`) are treated as positional arguments.

An option takes the immediate values greedily:

For example, if `--option` is a boolean option, then in `--option true text` or `--option 1 text`, the `true` or `1` is consumed by `--option`, and `text` becomes a positional argument.
Another example: if `--option` is a boolean option, `--option text` leaves `text` as a positional argument because it is not a boolean value.
Another example: if a style supports space separated collections (see table), then when `--option a b c` is a collection option, `a` `b` `c` are consumed until the next option or `--`. GNU does not support space separated collections.

## Naming

1. When defining an option in code, you should use kebab-case
   - [Why do this?](https://github.com/dotnet-campus/DotNetCampus.CommandLine/blob/main/docs/analyzers/DCL101.md)
   - If we suspect you did not use kebab-case, we'll emit warning DCL101
   - You may ignore the warning; regardless of the string you write, we treat it as kebab-case (this provides unambiguous word boundary info; see example)
2. After you define a string treated as kebab-case
   - Depending on the style you set, you can use any of kebab-case, PascalCase, and camelCase

Example command line type:

```csharp
[Command("open command-line")]
public class Options
{
    [Option('o', "option-name")]
    public required string OptionName { get; init; }
}
```

Two kebab-case usages here: the `Command` attribute and the `Option` attribute. You can accept:

- DotNet/Gnu style: `demo.exe open command-line --option-name value`
- Windows style: `demo.exe Open CommandLine -OptionName value`
- CMD style: `demo.exe Open CommandLine /optionName value`

If you instead write them in other styles, you might get results different from expectations (or maybe intentional):

```csharp
#pragma warning disable DCL101
[Command("Open CommandLine")]
public class Options
{
    // Analyzer warning: OptionName is not kebab-case. Suppress DCL101 if desired.
    [Option('o', "OptionName")]
    public required string OptionName { get; init; }
}
#pragma warning restore DCL101
```

Because we treat them as kebab-case anyway, you will accept:

- DotNet/Gnu style: `demo.exe Open CommandLine --OptionName value`
- Windows style: `demo.exe Open CommandLine -OptionName value`
- CMD style: `demo.exe Open CommandLine /optionName value`

## Data Types

The library supports many data types:

1. **Basic types**: string, integer, boolean, enum, etc.
2. **Collection types**: arrays, lists, read-only collections, immutable collections
3. **Dictionary types**: `IDictionary`, `IReadOnlyDictionary`, `ImmutableDictionary`, etc.

See the big table above for how these are passed on the command line.

## Required Options and Default Values

When defining a property, these modifiers apply:

1. Use `required` to mark that an option is mandatory
2. Use `init` to mark that an option is immutable
3. Use `?` to mark that an option is nullable

What value a property ultimately receives depends on:

| required | init | nullable | Collection | Behavior            | Explanation                                        |
| -------- | ---- | -------- | ---------- | ------------------- | -------------------------------------------------- |
| 1        | _    | _        | _          | Throw               | Must be supplied; missing throws exception         |
| 0        | 1    | 1        | _          | null                | Nullable; missing => null                          |
| 0        | 1    | 0        | 1          | Empty collection    | Collections are never null; missing => empty       |
| 0        | 1    | 0        | 0          | Default/empty value | Non-nullable; missing => default value[^2]         |
| 0        | 0    | _        | _          | Keep initial        | Not required or immediate; keeps initializer value |

[^2]: If it's a value type, it receives its default value; if it's a reference type (currently only string), it becomes the empty string `""`.

- 1 = present
- 0 = absent
- _ = regardless of presence

1. Nullable behavior is the same for reference and value types (default value just yields `null` for reference types)
2. Missing required option throws `RequiredPropertyNotAssignedException`
3. "Keep initial" means you may assign an initial value at definition time:

```csharp
// Note: Initial value only applies when neither required nor init is used.
[Option('o', "option-name")]
public string OptionName { get; set; } = "Default Value";
```

## Exceptions

The command-line library's exceptions fall into several categories:

1. Command-line parsing exceptions `CommandLineParseException`
    - Option or positional argument mismatch exceptions
    - Command-line argument format exceptions
    - Command-line value conversion exceptions
2. Command-line object creation exceptions
    - Only one: `RequiredPropertyNotAssignedException`, which occurs when a property marked `required` is not provided in the command line
3. Command and subcommand matching exceptions
    - Multiple match exception `CommandNameAmbiguityException`
    - No match exception `CommandNameNotFoundException`

A common scenario occurs when multiple cooperating applications are not upgraded synchronously; one application might call this program using new command-line options, but the current version cannot recognize options that will only appear in the "next version". In such cases, you might need to ignore these compatibility errors (option or positional argument mismatch exceptions). If you anticipate this situation happening frequently, you can ignore such errors:

```csharp
var commandLine = CommandLine.Parse(args, CommandLineParsingOptions.DotNet with
{
    // You can ignore only options, only positional arguments, or both like this.
    UnknownArgumentsHandling = UnknownCommandArgumentHandling.IgnoreAllUnknownArguments,
});
```

## Commands and Subcommands

You can use the command handler pattern to process different commands, like `git commit` or `git remote add`. Multiple ways are provided:

### 1. Delegate-based handlers

```csharp
var commandLine = CommandLine.Parse(args);
commandLine
    .AddHandler<AddOptions>(options => { /* handle add */ })
    .AddHandler<RemoveOptions>(options => { /* handle remove */ })
    .Run();
```

```csharp
[Command("add")]
public class AddOptions
{
    [Value(0)]
    public string ItemToAdd { get; init; }
}

[Command("remove")]
public class RemoveOptions
{
    [Value(0)]
    public string ItemToRemove { get; init; }
}
```

### 2. `ICommandHandler` interface

```csharp
[Command("convert")]
internal class ConvertCommandHandler : ICommandHandler
{
    [Option('i', "input")]
    public required string InputFile { get; init; }

    [Option('o', "output")]
    public string? OutputFile { get; init; }

    [Option('f', "format")]
    public string Format { get; set; } = "json";

    public Task<int> RunAsync()
    {
        // Command handling logic
        Console.WriteLine($"Converting {InputFile} to {Format} format");
        // ...
        return Task.FromResult(0); // Exit code
    }
}
```

```csharp
var commandLine = CommandLine.Parse(args)
    .AddHandler<ConvertCommandHandler>()
    .AddHandler<FooHandler>()
    .AddHandler<BarHandler>(options => { /* handle remove */ })
    .RunAsync();
```

### 3. Using the ICommandHandler<TState> Interface

Sometimes, the program's state is not entirely determined by command line arguments; there may be some internal program state that affects the execution of command line handlers. Since we cannot pass any parameters when using `AddHandler<T>` as shown before, we have other methods to pass state in:

```csharp
using var scope = serviceProvider.BeginScope();
var state = scope.ServiceProvider.GetRequiredService<MyState>();
var commandLine = CommandLine.Parse(args)
    .ForState(state).AddHandler<CommandHandlerWithState>()
    .RunAsync();
```

```csharp
internal class CommandHandlerWithState : ICommandHandler
{
    [Option('o', "option")]
    public required string Option { get; init; }

    public Task<int> RunAsync(MyState state)
    {
        // At this point, you can additionally use the passed-in state.
    }
}
```

If multiple handlers can be executed for the same state, you can keep chaining `AddHandler` calls; if different command handlers need to handle different states, you can use `ForState` again; if no state is needed afterwards, don't pass parameters to `ForState`. Here's a more complex example:

```csharp
commandLine
    .AddHandler<Handler0>()
    .ForState(state1).AddHandler<Handler1>().AddHandler<Handler2>()
    .ForState(state2).AddHandler<Handler3>()
    .ForState().AddHandler<Handler4>()
    .RunAsync();
```

### Notes

1. `[Command]` supports multiple words, representing subcommands (e.g., `[Command("remote add")]`).
2. Absence of `[Command]`, or one with null/empty string, means default command (`[Command("")]`).
3. If multiple handlers match the same command, `CommandNameAmbiguityException` is thrown.
4. If any handler is asynchronous, you must use `RunAsync` instead of `Run` (otherwise compilation fails).

## Help Information

DotNetCampus.CommandLine has a built-in help message generation mechanism. When users pass help flags such as `--help`, `-h`, or `/?`, the program automatically outputs help information and exits.

### Enabling Help

Call `AddHelpHandler()` to enable help (it is recommended to place it at the end of the handler chain for consistency, but it can actually be placed at any position):

```csharp
await CommandLine.Parse(args)
    .AddHandler<DefaultOptions>(o => o.Run())
    .AddHandler<ConvertHandler>()
    .AddHandler<EditHandler>()
    .AddHelpHandler()
    .RunAsync();
```

### Adding Descriptions to Options and Commands

Use the `Description` property to add description text to commands, options, and positional arguments:

```csharp
[Command("convert", Description = "Convert input values and demonstrate type parsing.")]
internal class ConvertHandler : ICommandHandler
{
    [Value(0, Description = "The input file to convert.")]
    public required string InputFile { get; init; }

    [Option('f', "format", Description = "Output format.")]
    public OutputFormat Format { get; init; } = OutputFormat.Text;

    [Option('n', "count", Description = "Maximum number of records to convert.")]
    public int? Count { get; init; }

    public Task<int> RunAsync() { /* ... */ }
}
```

`OptionAttribute` also has a `ValueName` property for customizing the value placeholder displayed in help:

```csharp
[Option(Description = "Pass any directory into this option.", ValueName = "directory_path")]
public string? DefaultDirectory { get; set; }
```

This displays as `--default-directory <directory_path>` in help output instead of the default `--default-directory <value>`.

When `ValueName` is not set, the value placeholder is automatically generated based on the option type:

| Option Type       | Default Placeholder |
| ----------------- | ------------------- |
| Boolean option    | (none)              |
| Regular option    | `<value>`           |
| Collection option | `<value>...`        |
| Dictionary option | `<key>=<value>...`  |

After setting `ValueName`, the `value` in the placeholder is replaced with your specified name (collections and dictionaries still retain the `...` suffix).

### Automatic Detection of Help Flags

The library automatically detects help flags based on the current command line style:

| Style             | Supported Help Flags                     |
| ----------------- | ---------------------------------------- |
| Flexible (default)| `--help` `-h` `/help` `/h` `/?` `-?`    |
| DotNet / Gnu      | `--help` `-h`                            |
| Posix             | `-h`                                     |
| Windows           | `/help` `/h` `/?` `-help` `-h` `-?`     |
| URL               | Help detection not supported             |

When users pass a subcommand + help flag (e.g., `myapp convert --help`), only the help for that subcommand is displayed; when a help flag is passed directly (e.g., `myapp --help`), global help is displayed, including the list of all subcommands.

After help output completes, the program returns exit code `0` and does not continue executing command handlers.

### Customizing Help Behavior

Use `HelpConfigurations` to customize various aspects of help:

```csharp
.AddHelpHandler(new HelpConfigurations
{
    // Maximum width of the option/command name column (default 30); items exceeding this width have their description on the next line
    MaxColumnWidth = 40,

    // Localization: use the Description value as a key and return localized text
    HelpTextLocalizer = key => MyResources.ResourceManager.GetString(key) ?? key,

    // Custom output target (defaults to Console.Out)
    HelpMessageWriter = text => File.WriteAllText("help.txt", text),

    // Fully custom help handler (implement IHelpHandler interface)
    HelpHandler = new MyCustomHelpHandler(),
})
```

#### Help Text Localization

If your program needs multilingual support, you can set `Description` to a resource key and use the `HelpTextLocalizer` delegate for translation:

```csharp
// Use a resource key as Description when defining a command
[Command(Description = nameof(LocalizableStrings.SampleCommandDescription))]
internal class DefaultOptions
{
    [Option(Description = nameof(LocalizableStrings.SamplePropertyDescription))]
    public string? DefaultText { get; set; }
}

// Provide the localization delegate when enabling help
.AddHelpHandler(new HelpConfigurations
{
    HelpTextLocalizer = key => LocalizableStrings.ResourceManager.GetString(key) ?? key,
})
```

## URL Protocol Support

DotNetCampus.CommandLine can parse a URL protocol string:

```ini
// scheme://command/subcommand/positional-argument1/positional-argument2?option1=value1&option2=value2
```

The example near the top expressed as URL:

```ini
# `demo.exe 1.txt 2.txt -c:20 --test-name:BenchmarkTest --detail-level=High --debug`
dotnet-campus://1.txt/2.txt?count=20&test-name=BenchmarkTest&detail-level=High&debug
```

Details:

1. Collection options can repeat query names: `tags=csharp&tags=dotnet`
2. Special and non-ASCII characters are URL-decoded automatically

## Source Generators, Interceptors & Performance

At compile time, the source generator uses option attributes and property types to generate matching and assignment logic. An [interceptor](https://github.com/dotnet/roslyn/blob/main/docs/features/interceptors.md) routes `commandLine.As<Options>()` directly to the generated factory for `Options`.

```csharp
public class Options
{
    [Option('c', "count")]
    public required int Count { get; init; }

    [Option("name")]
    public string? Name { get; init; }
}
```

Consider `-c 20 --name Ada`. The parser maps both `-c` and `--count` to the same property index, then uses that index to select the assignment. This sketch omits error handling and required option checks.

```csharp
int? count = null;
string? name = null;

void Assign(int propertyIndex, ReadOnlySpan<char> value, string? originalValue)
{
    switch (propertyIndex)
    {
        case 0: // -c, --count
            if (int.TryParse(value, out var n))
                count = n;
            break;
        case 1: // --name
            name = originalValue ?? value.ToString();
            break;
    }
}
```

The parser reads the number directly from a `ReadOnlySpan<char>`, so it needs no intermediate string for `20`. In `--name Ada`, the parser can reuse the original argument string if it contains just `Ada`. In `--name=Ada`, it creates a string from the slice after the equals sign.

For an options class with few parameters like this one, the generated factory stores parse state in a local struct and passes it by reference to the generic parser. This saves a heap allocation for the builder.

## Performance Data

Source generator implementation yields very high parsing performance.

Parsing empty command line arguments:

| Method                        |         Mean |      Error |     StdDev |   Gen0 | Allocated |
| ----------------------------- | -----------: | ---------: | ---------: | -----: | --------: |
| 'parse [] -v=4.1 -p=flexible' |     27.25 ns |   0.485 ns |   0.454 ns | 0.0143 |     240 B |
| 'parse [] -v=4.1 -p=dotnet'   |     27.35 ns |   0.471 ns |   0.440 ns | 0.0143 |     240 B |
| 'parse [] -v=4.0 -p=flexible' |     97.16 ns |   0.708 ns |   0.628 ns | 0.0134 |     224 B |
| 'parse [] -v=4.0 -p=dotnet'   |     95.90 ns |   0.889 ns |   0.742 ns | 0.0134 |     224 B |
| 'parse [] -v=3.x -p=parser'   |     49.73 ns |   0.931 ns |   0.870 ns | 0.0239 |     400 B |
| 'parse [] -v=3.x -p=runtime'  | 19,304.17 ns | 194.337 ns | 162.280 ns | 0.4272 |    7265 B |

Parsing GNU style command line arguments:

```bash
test DotNetCampus.CommandLine.Performance.dll DotNetCampus.CommandLine.Sample.dll DotNetCampus.CommandLine.Test.dll -c 20 --test-name BenchmarkTest --detail-level High --debug
```

| Method                           | Runtime       |         Mean |       Error |      StdDev |   Gen0 | Allocated |
| -------------------------------- | ------------- | -----------: | ----------: | ----------: | -----: | --------: |
| 'parse [GNU] -v=4.1 -p=flexible' | .NET 10.0     |     355.9 ns |     4.89 ns |     4.58 ns | 0.0548 |     920 B |
| 'parse [GNU] -v=4.1 -p=gnu'      | .NET 10.0     |     339.7 ns |     6.81 ns |     7.57 ns | 0.0548 |     920 B |
| 'parse [GNU] -v=4.0 -p=flexible' | .NET 10.0     |     945.9 ns |    14.87 ns |    13.19 ns | 0.1583 |    2656 B |
| 'parse [GNU] -v=4.0 -p=gnu'      | .NET 10.0     |     882.1 ns |    11.30 ns |    10.57 ns | 0.1631 |    2736 B |
| 'parse [GNU] -v=3.x -p=parser'   | .NET 10.0     |     495.7 ns |     9.26 ns |     9.09 ns | 0.1040 |    1752 B |
| 'parse [GNU] -v=3.x -p=runtime'  | .NET 10.0     |  18,025.5 ns |   194.73 ns |   162.61 ns | 0.4883 |    8730 B |
| 'NuGet: ConsoleAppFramework'     | .NET 10.0     |     134.1 ns |     2.70 ns |     2.65 ns | 0.0215 |     360 B |
| 'NuGet: CommandLineParser'       | .NET 10.0     | 177,520.8 ns | 2,225.66 ns | 1,737.65 ns | 3.9063 |   68895 B |
| 'NuGet: System.CommandLine'      | .NET 10.0     |  66,581.6 ns | 1,323.17 ns | 3,245.76 ns | 1.0986 |   18505 B |
| 'parse [GNU] -v=4.1 -p=flexible' | NativeAOT 9.0 |     624.3 ns |     7.06 ns |     6.60 ns | 0.0505 |     856 B |
| 'parse [GNU] -v=4.1 -p=gnu'      | NativeAOT 9.0 |     600.3 ns |     6.72 ns |     6.28 ns | 0.0505 |     856 B |
| 'parse [GNU] -v=4.0 -p=flexible' | NativeAOT 9.0 |   1,395.6 ns |    20.43 ns |    19.11 ns | 0.1507 |    2529 B |
| 'parse [GNU] -v=4.0 -p=gnu'      | NativeAOT 9.0 |   1,438.1 ns |    19.84 ns |    18.55 ns | 0.1545 |    2609 B |
| 'parse [GNU] -v=3.x -p=parser'   | NativeAOT 9.0 |     720.8 ns |     7.47 ns |     6.99 ns | 0.1030 |    1737 B |
| 'parse [GNU] -v=3.x -p=runtime'  | NativeAOT 9.0 |           NA |          NA |          NA |     NA |        NA |
| 'NuGet: ConsoleAppFramework'     | NativeAOT 9.0 |     195.3 ns |     3.76 ns |     3.69 ns | 0.0234 |     392 B |
| 'NuGet: CommandLineParser'       | NativeAOT 9.0 |           NA |          NA |          NA |     NA |        NA |
| 'NuGet: System.CommandLine'      | NativeAOT 9.0 |           NA |          NA |          NA |     NA |        NA |

Notes:

1. `parse` means calling `CommandLine.Parse`
2. `handle` means calling `CommandLine.AddHandler`
3. Brackets `[Xxx]` show the style of passed arguments
4. `--flexible`, `--gnu` etc. indicate parser style used (matching improves efficiency)
5. `-v=3.x -p=parser` shows old manually-written parsers (best performance but limited syntax support)
6. `-v=3.x -p=runtime` shows old reflection-based runtime parser
7. `-v=4.0` vs `-v=4.1` illustrate performance evolution
8. `NuGet: ...` rows show performance of other libraries
9. `parse [URL]` rows (omitted above) indicate URL protocol parsing performance

Author's perspective (@walterlv):

1. Fastest library observed is [ConsoleAppFramework](https://github.com/Cysharp/ConsoleAppFramework); ours is close and same order of magnitude.
2. Great thanks to ConsoleAppFramework's pursuit of zero dependencies / allocations / reflection; it motivated the current version (`-v4.1`).
3. ConsoleAppFramework targets extreme performance (sacrificing some syntax breadth). Our goal: full-featured plus high performance—so we sit in the same tier but can't surpass it. Choose based on audience and requirements.

