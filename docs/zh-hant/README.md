# 命令列解析

| [English][en] | [简体中文][zh-hans] | [繁體中文][zh-hant] |
| ------------- | ------------------- | ------------------- |

[en]: /docs/en/README.md
[zh-hans]: /docs/zh-hans/README.md
[zh-hant]: /docs/zh-hant/README.md

DotNetCampus.CommandLine 提供簡單且高效能的命令列解析功能。得益於原始碼產生器（以及攔截器），它現在提供更高效率的解析能力與更友善的開發體驗。所有功能均位於 `DotNetCampus.Cli` 命名空間下。

## 快速使用

```csharp
class Program
{
    static void Main(string[] args)
    {
        // 從命令列參數建立一個新的 CommandLine 執行個體
        var commandLine = CommandLine.Parse(args);

        // 將命令列解析為 Options 型別的執行個體
        // 原始碼產生器會自動處理解析過程，無需手動建立解析器
        var options = commandLine.As<Options>();

        // 接下來，使用 options 物件撰寫其他功能
    }
}
```

你需要定義一個包含命令列參數對應的型別：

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

然後在命令列中使用不同風格的命令填充這個型別的執行個體。程式庫支援多種命令列風格：

| 風格            | 範例                                                                                       |
| --------------- | ------------------------------------------------------------------------------------------ |
| DotNet          | `demo.exe 1.txt 2.txt -c:20 --test-name:BenchmarkTest --detail-level=High --debug`         |
| Windows 经典    | `demo.exe 1.txt 2.txt 3.txt -c 20 -TestName BenchmarkTest -DetailLevel High -Debug`        |
| CMD             | `demo.exe 1.txt 2.txt 3.txt /c 20 /TestName BenchmarkTest /DetailLevel High /Debug`        |
| Gnu             | `demo.exe 1.txt 2.txt 3.txt -c 20 --test-name BenchmarkTest --detail-level High --debug`   |
| 彈性 (Flexible) | `demo.exe 1.txt 2.txt 3.txt --count:20 /TestName BenchmarkTest --detail-level=High -Debug` |

## 命令列風格

DotNetCampus.CommandLine 支援多種命令列風格，你可以在解析時指定使用哪種風格：

```csharp
// 使用 .NET CLI 風格解析命令列參數
var commandLine = CommandLine.Parse(args, CommandLineParsingOptions.DotNet);
```

支援的風格包含：

- `CommandLineStyle.Flexible`（預設）：彈性風格，於各種風格間提供最大相容性，大小寫不敏感
- `CommandLineStyle.DotNet`：.NET CLI 風格，大小寫敏感
- `CommandLineStyle.Gnu`：符合 GNU 規範，大小寫敏感
- `CommandLineStyle.Posix`：符合 POSIX 規範，大小寫敏感
- `CommandLineStyle.Windows`：Windows 風格，大小寫不敏感，混用 `-` 和 `/` 作为选项前缀

預設情況下，這些風格的詳細差異如下：

| 風格              | Flexible       | DotNet         | Gnu               | Posix      | Windows      | URL               |
| ----------------- | -------------- | -------------- | ----------------- | ---------- | ------------ | ----------------- |
| 位置參數          | 支援           | 支援           | 支援              | 支援       | 支援         | 支援              |
| 後置位置參數 `--` | 支援           | 支援           | 支援              | 支援       | 不支援       | 不支援            |
| 大小寫            | 不敏感         | 敏感           | 敏感              | 敏感       | 不敏感       | 不敏感            |
| 長選項            | 支援           | 支援           | 支援              | 不支援     | 支援         | 支援              |
| 短選項            | 支援           | 支援           | 支援              | 支援       | 支援         | 不支援            |
| 長選項前綴        | `--` `-` `/`   | `--`           | `--`              | (無)       | `-` `/`      |                   |
| 短選項前綴        | `-` `/`        | `-`            | `-`               | `-`        | `-` `/`      |                   |
| 長選項 ` `        | --option value | --option value | --option value    | -o value   | -o value     |                   |
| 長選項 `=`        | --option=value | --option=value | --option=value    |            | -o=value     | option=value      |
| 長選項 `:`        | --option:value | --option:value |                   |            | -o:value     |                   |
| 短選項 ` `        | -o value       | -o value       | -o value          | -o value   | -o value     |                   |
| 短選項 `=`        | -o=value       | -o=value       |                   |            | -o=value     | option=value      |
| 短選項 `:`        | -o:value       | -o:value       |                   |            | -o:value     |                   |
| 短選項 `null`     |                |                | -ovalue           |            |              |                   |
| 多字元短選項      | -abc value     | -abc value     |                   |            | -abc value   |                   |
| 長布林選項        | --option       | --option       | --option          |            | -Option      | option            |
| 長布林選項 ` `    | --option true  | --option true  |                   |            | -Option true |                   |
| 長布林選項 `=`    | --option=true  | --option=true  | --option=true[^1] |            | -Option=true |                   |
| 長布林選項 `:`    | --option:true  | --option:true  |                   |            | -Option:true |                   |
| 短布林選項        | -o             | -o             | -o                | -o         | -o           |                   |
| 短布林選項 ` `    | -o true        | -o true        |                   |            | -o true      |                   |
| 短布林選項 `=`    | -o=true        | -o=true        |                   |            | -o=true      | option=true       |
| 短布林選項 `:`    | -o:true        | -o:true        |                   |            | -o:true      |                   |
| 短布林選項 `null` |                |                | -o1               |            |              |                   |
| 布林/開關值       | true/false     | true/false     | true/false        | true/false | true/false   | true/false        |
| 布林/開關值       | yes/no         | yes/no         | yes/no            | yes/no     | yes/no       | yes/no            |
| 布林/開關值       | on/off         | on/off         | on/off            | on/off     | on/off       | on/off            |
| 布林/開關值       | 1/0            | 1/0            | 1/0               | 1/0        | 1/0          | 1/0               |
| 多短布林合併      |                |                | -abc              | -abc       |              |                   |
| 集合選項          | -o A -o B      | -o A -o B      | -o A -o B         | -o A -o B  | -o A -o B    | option=A&option=B |
| 集合選項 ` `[^2]  |                |                |                   |            |              |                   |
| 集合選項 `,`      | -o A,B,C       | -o A,B,C       | -o A,B,C          | -o A,B,C   | -o A,B,C     |                   |
| 集合選項 `;`      | -o A;B;C       | -o A;B;C       | -o A;B;C          | -o A;B;C   | -o A;B;C     |                   |
| 字典選項          | -o:A=X;B=Y     | -o:A=X;B=Y     |                   |            | -o:A=X;B=Y   |                   |
| 命名法            | --kebab-case   | --kebab-case   | --kebab-case      |            |              | kebab-case        |
| 命名法            | -PascalCase    |                |                   |            | -PascalCase  |                   |
| 命名法            | -camelCase     |                |                   |            | -camelCase   |                   |
| 命名法            | /PascalCase    |                |                   |            | /PascalCase  |                   |
| 命名法            | /camelCase     |                |                   |            | /camelCase   |                   |

[^1]: GNU 風格並不支援布林選項顯式帶值，但因為這種情況沒有歧義，所以我們額外支援它。
[^2]: 所有風格預設都不支援空格分隔集合，以儘可能避免與位置參數的歧義。但如果你需要，可以透過 `CommandLineParsingOptions.Style.SupportsSpaceSeparatedCollectionValues` 啟用它。

說明：

1. 除 Windows 風格外，其他風格都支援使用 `--` 作為後置位置參數標記，其後所有參數皆視為位置參數；另外，URL 風格無法表達後置位置參數。
2. 在 `--` 之前，選項與位置參數可以交錯出現，規則如下。

選項會優先取得緊跟的值；凡是能放進該選項的值都會被取走。一旦放不下，後面若還有值，就視為位置參數。

例如，`--option` 是布林選項時，`--option true text` 或 `--option 1 text` 中的 `true` 與 `1` 會被 `--option` 取走，之後的 `text` 為位置參數。
再例如，`--option` 是布林選項時，`--option text` 因為 `text` 不是布林值，所以 `text` 直接視為位置參數。
再例如，若風格支援空白分隔集合（見上表），則當 `--option a b c` 是集合選項時，`a` `b` `c` 都會被取走，直到遇到下一個選項或 `--`。GNU 不支援空白分隔集合。

## 命名法

1. 在程式碼中定義選項時，應使用 kebab-case 命名法
   - [為什麼要這麼做？](https://github.com/dotnet-campus/DotNetCampus.CommandLine/blob/main/docs/analyzers/DCL101.md)
   - 若推測你寫的不是 kebab-case，會提供警告 DCL101
   - 你可以忽略該警告；無論實際字串為何，都當作 kebab-case（提供無歧義的單詞邊界資訊，見下例）
2. 當你定義了被視為 kebab-case 的字串後
   - 依據設定的解析風格，可使用 kebab-case / PascalCase / camelCase 三種風格

範例：

```csharp
[Command("open command-line")]
public class Options
{
    [Option('o', "option-name")]
    public required string OptionName { get; init; }
}
```

此處有兩個 kebab-case：`Command` 特性與 `Option` 特性。可接受：

- DotNet/Gnu：`demo.exe open command-line --option-name value`
- Windows：`demo.exe Open CommandLine -OptionName value`
- CMD：`demo.exe Open CommandLine /optionName value`

若改寫為其他風格，可能出現與預期不同（或是刻意的）結果：

```csharp
#pragma warning disable DCL101
[Command("Open CommandLine")]
public class Options
{
    // 分析器警告：OptionName 不是 kebab-case，可視需要抑制 DCL101。
    [Option('o', "OptionName")]
    public required string OptionName { get; init; }
}
#pragma warning restore DCL101
```

因為仍視為 kebab-case，於是可接受：

- DotNet/Gnu：`demo.exe Open CommandLine --OptionName value`
- Windows：`demo.exe Open CommandLine -OptionName value`
- CMD：`demo.exe Open CommandLine /optionName value`

## 資料型別

程式庫支援多種資料型別：

1. **基本型別**：字串、整數、布林、列舉等
2. **集合型別**：陣列、List、唯讀集合、不可變集合
3. **字典型別**：`IDictionary`、`IReadOnlyDictionary`、`ImmutableDictionary` 等

如何透過命令列傳入，詳見前面的大型表格。

## 必需選項與預設值

定義屬性時，可用下列標記：

1. 使用 `required` 標記選項為必需
2. 使用 `init` 標記選項為唯讀（初始化後不可改）
3. 使用 `?` 標記選項可為 null

實際指派的值依下表行為：

| required | init | nullable | 集合屬性 | 行為         | 說明                             |
| -------- | ---- | -------- | -------- | ------------ | -------------------------------- |
| 1        | _    | _        | _        | 擲出例外     | 必須傳入，缺少則擲出例外         |
| 0        | 1    | 1        | _        | null         | 可為 null，缺少則給 null         |
| 0        | 1    | 0        | 1        | 空集合       | 集合永不為 null，缺少則給空集合  |
| 0        | 1    | 0        | 0        | 預設值／空值 | 不可為 null，缺少則給預設值[^2]  |
| 0        | 0    | _        | _        | 保留初始值   | 非必需或非立即，保留定義時初始值 |

[^2]: 如果是值型別，則會賦值其預設值；如果是參考型別，目前只有一種情況，就是字串，會賦值為空字串 `""`。

- 1 = 標記過
- 0 = 未標記
- _ = 不論是否標記

1. 可空行為對參考與值型別一致（差別只是預設值對參考型別為 null）
2. 缺少必需選項會擲出 `RequiredPropertyNotAssignedException`
3. 「保留初始值」表示可直接在屬性定義時給初值：

```csharp
// 注意：只有未使用 required 與 init 時，初值才會生效。
[Option('o', "option-name")]
public string OptionName { get; set; } = "Default Value";
```

## 異常

命令列程式庫的異常分為以下幾種：

1. 命令列解析異常 `CommandLineParseException`
    - 選項或位置參數未匹配異常
    - 命令列參數格式異常
    - 命令列值轉換異常
2. 命令列物件建立異常
    - 僅此一個 `RequiredPropertyNotAssignedException`，當屬性標記了 `required` 而未在命令列中傳入時發生異常
3. 命令與子命令匹配異常
    - 多次匹配異常 `CommandNameAmbiguityException`
    - 未匹配異常 `CommandNameNotFoundException`

一個很常見的情況是多個協同工作的應用程式未同步升級時，可能某程式使用了新的命令列選項呼叫了本程式，本程式當前版本不可能認識這種「下個版本」才會出現的選項。此時有可能需要忽略這種相容性錯誤（選項或位置參數未匹配異常）。如果你預感到這種情況會經常發生，你可以忽略這種錯誤：

```csharp
var commandLine = CommandLine.Parse(args, CommandLineParsingOptions.DotNet with
{
    // 可以只忽略選項，也可以只忽略位置參數；也可以像這樣都忽略。
    UnknownArgumentsHandling = UnknownCommandArgumentHandling.IgnoreAllUnknownArguments,
});
```

## 命令與子命令

可使用命令處理器模式處理不同命令，類似 `git commit`、`git remote add`。提供多種方式：

### 1. 使用委派處理

```csharp
var commandLine = CommandLine.Parse(args)
    .AddHandler<AddOptions>(options => { /* 處理 add */ })
    .AddHandler<RemoveOptions>(options => { /* 處理 remove */ })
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

### 2. `ICommandHandler` 介面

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
        // 命令處理邏輯
        Console.WriteLine($"Converting {InputFile} to {Format} format");
        // ...
        return Task.FromResult(0); // 結束代碼
    }
}
```

```csharp
var commandLine = CommandLine.Parse(args)
    .AddHandler<ConvertCommandHandler>()
    .AddHandler<FooHandler>()
    .AddHandler<BarHandler>(options => { /* 處理 remove */ })
    .RunAsync();
```

### 3. 使用 ICommandHandler<TState> 介面

有時候，程式的狀態不完全由命令列決定，程式內部也會有一些狀態會影響到命令列處理器的執行。由於我們前面使用 `AddHandler<T>` 沒有辦法傳入任何參數，所以我們還有其他方法傳入狀態進去：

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
        // 這時，你可以額外使用這個傳入的 state。
    }
}
```

如果對同一個狀態可以執行多個處理器，可以一直鏈式呼叫 `AddHandler`；而如果不同的命令處理器要處理不同的狀態，可以再次使用 `ForState`；如果後面不再需要狀態，則 `ForState` 中不要傳入參數。一個更複雜的例子如下：

```csharp
commandLine
    .AddHandler<Handler0>()
    .ForState(state1).AddHandler<Handler1>().AddHandler<Handler2>()
    .ForState(state2).AddHandler<Handler3>()
    .ForState().AddHandler<Handler4>()
    .RunAsync();
```

### 說明

1. `[Command]` 支援多個單字，表示子命令（例：`[Command("remote add")]`）。
2. 未標記 `[Command]`，或標記為 null / 空字串，表示預設命令（`[Command("")]`）。
3. 多個處理器匹配同一命令會擲出 `CommandNameAmbiguityException`。
4. 若有任何處理器為非同步，必須使用 `RunAsync`（否則編譯失敗）。

## 幫助資訊

DotNetCampus.CommandLine 內建了幫助資訊產生機制。當使用者傳入 `--help`、`-h`、`/?` 等幫助旗標時，程式會自動輸出幫助資訊並結束。

### 啟用幫助

呼叫 `AddHelpHandler()` 即可啟用幫助（建議放在處理器鏈末尾以保持格式統一，但實際上放在任意位置均可）：

```csharp
await CommandLine.Parse(args)
    .AddHandler<DefaultOptions>(o => o.Run())
    .AddHandler<ConvertHandler>()
    .AddHandler<EditHandler>()
    .AddHelpHandler()
    .RunAsync();
```

### 為選項和命令新增描述

透過 `Description` 屬性為命令、選項和位置參數新增描述文字：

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

`OptionAttribute` 還有一個 `ValueName` 屬性，用於在幫助中顯示值佔位符：

```csharp
[Option(Description = "Pass any directory into this option.", ValueName = "directory_path")]
public string? DefaultDirectory { get; set; }
```

這會在幫助輸出中顯示為 `--default-directory <directory_path>` 而非預設的 `--default-directory <value>`。

未設定 `ValueName` 時，幫助中的值佔位符根據選項型別自動產生：

| 選項型別 | 預設佔位符         |
| -------- | ------------------ |
| 布林選項 | （無）             |
| 普通選項 | `<value>`          |
| 集合選項 | `<value>...`       |
| 字典選項 | `<key>=<value>...` |

設定 `ValueName` 後，佔位符中的 `value` 會被替換為你指定的名稱（集合和字典仍保留 `...` 後綴）。

### 幫助旗標的自動偵測

程式庫會根據目前的命令列風格自動偵測對應的幫助旗標：

| 風格              | 支援的幫助旗標                           |
| ----------------- | ---------------------------------------- |
| Flexible（預設）  | `--help` `-h` `/help` `/h` `/?` `-?`    |
| DotNet / Gnu      | `--help` `-h`                            |
| Posix             | `-h`                                     |
| Windows           | `/help` `/h` `/?` `-help` `-h` `-?`     |
| URL               | 不支援幫助偵測                           |

當使用者傳入子命令 + 幫助旗標時（如 `myapp convert --help`），只顯示該子命令的幫助；當直接傳入幫助旗標時（如 `myapp --help`），則顯示全域幫助，包含所有子命令列表。

幫助輸出完成後程式會回傳結束代碼 `0`，不會繼續執行命令處理器。

### 自訂幫助行為

透過 `HelpConfigurations` 可以自訂幫助的各個面向：

```csharp
.AddHelpHandler(new HelpConfigurations
{
    // 選項/命令名稱欄的最大寬度（預設 30），超過此寬度的項目其描述會換行顯示
    MaxColumnWidth = 40,

    // 本地化：以 Description 的值為鍵，回傳本地化文字
    HelpTextLocalizer = key => MyResources.ResourceManager.GetString(key) ?? key,

    // 自訂輸出目標（預設寫入 Console.Out）
    HelpMessageWriter = text => File.WriteAllText("help.txt", text),

    // 完全自訂幫助處理器（實作 IHelpHandler 介面）
    HelpHandler = new MyCustomHelpHandler(),
})
```

#### 幫助文字本地化

如果你的程式需要多語言支援，可以將 `Description` 設定為資源鍵，然後透過 `HelpTextLocalizer` 委派進行翻譯：

```csharp
// 定義命令時使用資源鍵作為 Description
[Command(Description = nameof(LocalizableStrings.SampleCommandDescription))]
internal class DefaultOptions
{
    [Option(Description = nameof(LocalizableStrings.SamplePropertyDescription))]
    public string? DefaultText { get; set; }
}

// 啟用幫助時提供本地化委派
.AddHelpHandler(new HelpConfigurations
{
    HelpTextLocalizer = key => LocalizableStrings.ResourceManager.GetString(key) ?? key,
})
```

## URL 協議支援

可解析 URL 協議字串：

```ini
// scheme://command/subcommand/positional-argument1/positional-argument2?option1=value1&option2=value2
```

開頭示例命令列可寫成：

```ini
# `demo.exe 1.txt 2.txt -c:20 --test-name:BenchmarkTest --detail-level=High --debug`
dotnet-campus://1.txt/2.txt?count=20&test-name=BenchmarkTest&detail-level=High&debug
```

特別說明：

1. 集合型別可重複參數名：`tags=csharp&tags=dotnet`
2. URL 中特殊與非 ASCII 字元會自動進行解碼

## 原始碼產生器、攔截器與效能

編譯時，原始碼產生器會根據選項特性與屬性型別，為每個選項產生比對與賦值邏輯。[攔截器](https://github.com/dotnet/roslyn/blob/main/docs/features/interceptors.md)讓 `commandLine.As<Options>()` 直接呼叫為 `Options` 產生的建立方法。

```csharp
public class Options
{
    [Option('c', "count")]
    public required int Count { get; init; }

    [Option("name")]
    public string? Name { get; init; }
}
```

以 `-c 20 --name Ada` 為例，剖析器會將 `-c` 和 `--count` 對應到同一個屬性編號，再依編號賦值。以下僅示意賦值過程，省略了錯誤處理與必要選項檢查。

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

數字直接從 `ReadOnlySpan<char>` 剖析，無須先為 `20` 建立字串。對於 `--name Ada`，如果 `Ada` 本身就是一個完整的原始引數，就可以直接沿用。對於 `--name=Ada`，則需要將等號後的切片轉成字串。

對於這類只有少量參數的選項類別，產生的建立方法會用區域結構保存剖析狀態，並以傳址方式傳給泛型剖析器，省去一次建立器物件的堆積配置。

## 效能數據

原始碼產生器實作提供了極高的命令列解析效能。

### JIT

| 程式庫 / 版本             |      空參數 |        整數 |     混合參數 | 混合參數配置量 |
| ------------------------- | ----------: | ----------: | -----------: | -------------: |
| 3.3.1（反射）             | 10,107.3 ns |  5,303.5 ns |   5,533.4 ns |        4,384 B |
| 3.3.1（手寫）             |     28.0 ns |    115.3 ns |     202.6 ns |        1,120 B |
| 4.0.1-alpha.1             |     15.5 ns |    151.4 ns |     273.6 ns |        1,464 B |
| 4.2.1                     |      9.8 ns |     76.2 ns |     132.8 ns |          224 B |
| **4.3**                   |  **7.4 ns** | **62.1 ns** | **112.1 ns** |      **120 B** |
| ConsoleAppFramework 5.8.1 |      8.4 ns |     16.9 ns |      20.7 ns |            0 B |
| CommandLineParser 2.9.1   | 17,653.5 ns |  7,242.4 ns |   8,919.2 ns |       29,297 B |
| System.CommandLine 3.0.1  |    397.3 ns |    679.9 ns |     949.8 ns |        3,672 B |

### NativeAOT

| 程式庫 / 版本             |      空參數 |         整數 |     混合參數 | 混合參數配置量 |
| ------------------------- | ----------: | -----------: | -----------: | -------------: |
| 3.3.1（手寫）             |     35.8 ns |     148.1 ns |     237.3 ns |        1,104 B |
| 4.0.1-alpha.1             |     28.9 ns |     199.2 ns |     349.4 ns |        1,384 B |
| 4.2.1                     |     28.0 ns |     123.7 ns |     197.2 ns |          224 B |
| **4.3**                   | **25.9 ns** | **102.1 ns** | **157.7 ns** |      **120 B** |
| ConsoleAppFramework 5.8.1 |      9.4 ns |      17.0 ns |      18.1 ns |            0 B |
| System.CommandLine 3.0.1  |    580.8 ns |     888.9 ns |   1,180.8 ns |        3,672 B |

其中：

1. 三組輸入依序為空參數 `[]`、整數參數 `--count 123456` 和混合參數 `--count 42 --name Ada --debug`，每次呼叫皆驗證解析後的整數、字串與布林值（含未指定時的預設值）
2. `3.3.1（反射）` 為舊版反射解析器效能，`3.3.1（手寫）` 為舊版手寫解析器效能（較快但語法支援較少）
3. `4.0.1-alpha.1`、`4.2.1` 與 `4.3` 顯示 4.x 原始碼產生器版本的效能演進（皆為預設解析設定）。相比 4.2.1，4.3 在混合參數下的解析時間於 JIT 減少 15.6%、NativeAOT 減少 20.0%，受控記憶體配置量減少 46.4%
4. `ConsoleAppFramework`、`CommandLineParser` 與 `System.CommandLine` 為其他 NuGet 套件在相同任務下的效能（各程式庫回傳結果的方式不同，例如 `ConsoleAppFramework` 直接將參數傳給方法，而 `DotNetCampus.CommandLine` 封裝為選項物件）
5. 測試環境為 Windows x64、Ryzen 9 9950X、.NET 10.0.16、Release；每項耗時為 5 個獨立處理程序暖機後單次呼叫的中位數（不含處理程序啟動），最後一欄為解析一次混合參數時目前執行緒配置的受控記憶體；`3.3.1（反射）` 與 `CommandLineParser` 僅測試 JIT。[重現測試並查看原始數據](../../tests/ReadmeBench/Methodology.md)

作者觀察（@walterlv）：

1. 最快的是 [ConsoleAppFramework](https://github.com/Cysharp/ConsoleAppFramework)；本庫效能非常接近，同量級。
2. 感謝其對零依賴、零配置、零反射、零分配的極致追求，激勵我們完成後續持續最佳化的版本（4.1～4.3）。
3. 它主打極致效能，犧牲部分語法支援；我們主打「全功能 + 高效能」，因此位於同級別，很難超越它。依你的受眾與需求選擇適用方案。
