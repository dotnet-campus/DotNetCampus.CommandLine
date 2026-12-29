using System.Collections.Generic;
using System.Collections.Immutable;
using System.Collections.ObjectModel;
using System.Linq;
using DotNetCampus.Cli.Compiler;
using DotNetCampus.Cli.Exceptions;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace DotNetCampus.Cli.Tests.ParsingStyles;

[TestClass]
public class ArgumentAssignmentTests
{
    [TestMethod]
    [DataRow(new[] { "--letter", "invalid", "--letter", "字" }, TestCommandLineStyle.DotNet, DisplayName = "[DotNet] --letter invalid --letter 字")]
    [DataRow(new[] { "--letter=字" }, TestCommandLineStyle.Gnu, DisplayName = "[Gnu] --letter=字")]
    [DataRow(new[] { "/Letter:字" }, TestCommandLineStyle.Windows, DisplayName = "[Windows] /Letter:字")]
    public void Char_LastValueWins(string[] args, TestCommandLineStyle style)
    {
        // Arrange
        var commandLine = CommandLine.Parse(args, style.ToParsingOptions());

        // Act
        var options = commandLine.As<TestOptions>();

        // Assert
        Assert.AreEqual('字', options.Letter);
    }

    [TestMethod]
    [DataRow(new[] { "--letter", "x", "--letter", "xy" }, TestCommandLineStyle.DotNet, DisplayName = "[DotNet] --letter x --letter xy")]
    [DataRow(new[] { "--pair", "a=x,A=y" }, TestCommandLineStyle.DotNet, DisplayName = "[DotNet] --pair a=x,A=y")]
    [DataRow(new[] { "--pair", "a=x", "--pair", "b=y" }, TestCommandLineStyle.Flexible, DisplayName = "[Flexible] --pair a=x --pair b=y")]
    [DataRow(new[] { "--level", "unknown" }, TestCommandLineStyle.Gnu, DisplayName = "[Gnu] --level unknown")]
    public void InvalidValue_ThrowsException(string[] args, TestCommandLineStyle style)
    {
        // Arrange
        var commandLine = CommandLine.Parse(args, style.ToParsingOptions());

        // Act & Assert
        Assert.ThrowsExactly<CommandLineParseValueException>(() => commandLine.As<TestOptions>());
    }

    [TestMethod]
    [DataRow(new[] { "--pair", "a=x,a=y" }, TestCommandLineStyle.DotNet, DisplayName = "[DotNet] --pair a=x,a=y")]
    [DataRow(new[] { "--pair", "a=x", "--pair", "a=y" }, TestCommandLineStyle.Flexible, DisplayName = "[Flexible] --pair a=x --pair a=y")]
    public void KeyValuePair_SameKeyOverwritesValue(string[] args, TestCommandLineStyle style)
    {
        // Arrange
        var commandLine = CommandLine.Parse(args, style.ToParsingOptions());

        // Act
        var options = commandLine.As<TestOptions>();

        // Assert
        Assert.AreEqual(new KeyValuePair<string, string>("a", "y"), options.Pair);
    }

    [TestMethod]
    [DataRow(new[] { "--items", "b,a,b", "--set", "b,a,b", "--sorted", "b,a,b" }, TestCommandLineStyle.DotNet, DisplayName = "[DotNet] --items b,a,b --set b,a,b --sorted b,a,b")]
    public void Collection_OrderAndDuplicates(string[] args, TestCommandLineStyle style)
    {
        // Arrange
        var commandLine = CommandLine.Parse(args, style.ToParsingOptions());

        // Act
        var options = commandLine.As<TestOptions>();

        // Assert
        CollectionAssert.AreEqual(new[] { "b", "a", "b" }, options.Items);
        CollectionAssert.AreEquivalent(new[] { "a", "b" }, options.Set.ToArray());
        CollectionAssert.AreEqual(new[] { "a", "b" }, options.Sorted.ToArray());
    }

    [TestMethod]
    [DataRow(new string[] { }, TestCommandLineStyle.DotNet, DisplayName = "[DotNet]")]
    [DataRow(new[] { "abc" }, TestCommandLineStyle.Flexible, DisplayName = "[Flexible] abc")]
    public void MissingOptions_DefaultValues(string[] args, TestCommandLineStyle style)
    {
        // Arrange
        var commandLine = CommandLine.Parse(args, style.ToParsingOptions());

        // Act
        var options = commandLine.As<TestOptions>();

        // Assert
        Assert.AreEqual(default(char), options.Letter);
        Assert.AreEqual(default(KeyValuePair<string, string>), options.Pair);
        Assert.IsNull(options.Level);
        Assert.IsEmpty(options.Items);
        Assert.IsEmpty(options.Set);
        Assert.IsEmpty(options.Sorted);
    }

    [TestMethod]
    [DataRow(new[] { "--level", "vAlUeB", "--other", "valuea", "abc" }, TestCommandLineStyle.DotNet, DisplayName = "[DotNet] --level vAlUeB --other valuea abc")]
    public void Enum_NullableAndNonNullable(string[] args, TestCommandLineStyle style)
    {
        // Arrange
        var commandLine = CommandLine.Parse(args, style.ToParsingOptions());

        // Act
        var options = commandLine.As<TestOptions>();

        // Assert
        Assert.AreEqual(TestEnum.ValueB, options.Level);
        Assert.AreEqual(TestEnum.ValueA, options.Other);
        Assert.AreEqual("abc", options.Name);
    }

    [TestMethod]
    [DataRow("default", TestEnum.@default, TestCommandLineStyle.DotNet, DisplayName = "[DotNet] --level default")]
    [DataRow("ÉTÉ", TestEnum.Été, TestCommandLineStyle.DotNet, DisplayName = "[DotNet] --level ÉTÉ")]
    [DataRow("σ", TestEnum.Σ, TestCommandLineStyle.DotNet, DisplayName = "[DotNet] --level σ")]
    [DataRow("Σ", TestEnum.Σ, TestCommandLineStyle.DotNet, DisplayName = "[DotNet] --level Σ")]
    public void Enum_UsesInvariantLowercase(string value, TestEnum expected, TestCommandLineStyle style)
    {
        // Arrange
        var commandLine = CommandLine.Parse(["--level", value], style.ToParsingOptions());

        // Act
        var options = commandLine.As<TestOptions>();

        // Assert
        Assert.AreEqual(expected, options.Level);
    }

    [TestMethod]
    // 词尾 sigma（ς）与 Σ 的大写相同，但逐字符转小写后不同。
    [DataRow("ς", TestCommandLineStyle.DotNet, DisplayName = "[DotNet] --level ς")]
    [DataRow("ValueC", TestCommandLineStyle.DotNet, DisplayName = "[DotNet] --level ValueC")]
    [DataRow("1", TestCommandLineStyle.DotNet, DisplayName = "[DotNet] --level 1")]
    public void Enum_InvalidValueThrowsEvenWhenIgnoringUnknownArguments(string value, TestCommandLineStyle style)
    {
        // Arrange
        var commandLine = CommandLine.Parse(["--level", value], style.ToParsingOptions() with
        {
            UnknownArgumentsHandling = UnknownCommandArgumentHandling.IgnoreAllUnknownArguments,
        });

        // Act
        var exception = Assert.ThrowsExactly<CommandLineParseValueException>(() => commandLine.As<TestOptions>());

        // Assert
        StringAssert.Contains(exception.Message, $"'{value}'");
    }

    [TestMethod]
    public void Enum_VeryLongInvalidValueThrowsParseException()
    {
        // Arrange
        var value = new string('x', 4 * 1024 * 1024);
        var commandLine = CommandLine.Parse(["--level", value], CommandLineParsingOptions.DotNet);

        // Act & Assert
        Assert.ThrowsExactly<CommandLineParseValueException>(() => commandLine.As<TestOptions>());
    }

    [TestMethod]
    [DataRow(new string[] { }, null, TestCommandLineStyle.DotNet, DisplayName = "[DotNet]")]
    [DataRow(new[] { "--flag" }, true, TestCommandLineStyle.Flexible, DisplayName = "[Flexible] --flag")]
    public void MissingCollections_AssignEmptyOrNull(string[] args, bool? expectedFlag, TestCommandLineStyle style)
    {
        // Arrange
        var commandLine = CommandLine.Parse(args, style.ToParsingOptions());

        // Act
        var options = commandLine.As<CollectionOptions>();

        // Assert
        Assert.AreEqual(expectedFlag, options.Flag);
        Assert.IsNull(options.Values);
        Assert.IsEmpty(options.Names);
        Assert.IsEmpty(options.Map);
        Assert.IsEmpty(options.Sorted);
        Assert.IsTrue(options.Items.IsEmpty);
        Assert.IsEmpty(options.Lookup);
        Assert.IsNull(options.Tags);
    }

    [TestMethod]
    [DataRow(new[] { "--flag:false", "--values", "a,b,a", "--names", "a,b,a", "--items", "a,b,a", "--tags", "a,b,a" }, TestCommandLineStyle.DotNet, DisplayName = "[DotNet] --flag:false --values a,b,a --names a,b,a --items a,b,a --tags a,b,a")]
    public void ExplicitFalseAndRepeatedListValues(string[] args, TestCommandLineStyle style)
    {
        // Arrange
        var commandLine = CommandLine.Parse(args, style.ToParsingOptions());

        // Act
        var options = commandLine.As<CollectionOptions>();

        // Assert
        Assert.AreEqual(false, options.Flag);
        CollectionAssert.AreEqual(new[] { "a", "b", "a" }, options.Values!.ToArray());
        CollectionAssert.AreEqual(new[] { "a", "b", "a" }, options.Names);
        CollectionAssert.AreEqual(new[] { "a", "b", "a" }, options.Items.ToArray());
        CollectionAssert.AreEquivalent(new[] { "a", "b" }, options.Tags!.ToArray());
    }

    [TestMethod]
    [DataRow(new[] { "--map", "a=x,a=y", "--sorted", "a=x,a=y", "--lookup", "a=x,a=y" }, TestCommandLineStyle.DotNet, DisplayName = "[DotNet] --map a=x,a=y --sorted a=x,a=y --lookup a=x,a=y")]
    public void Dictionary_SameKeyOverwritesValue(string[] args, TestCommandLineStyle style)
    {
        // Arrange
        var commandLine = CommandLine.Parse(args, style.ToParsingOptions());

        // Act
        var options = commandLine.As<CollectionOptions>();

        // Assert
        Assert.AreEqual("y", options.Map["a"]);
        Assert.AreEqual("y", options.Sorted["a"]);
        Assert.AreEqual("y", options.Lookup["a"]);
    }

    public record CollectionOptions
    {
        [Option]
        public bool? Flag { get; init; }

        [Option]
        public IReadOnlyList<string>? Values { get; init; }

        [Option]
        public ReadOnlyCollection<string> Names { get; init; } = new([]);

        [Option]
        public IReadOnlyDictionary<string, string> Map { get; init; } = new Dictionary<string, string>();

        [Option]
        public SortedDictionary<string, string> Sorted { get; init; } = new();

        [Option]
        public ImmutableArray<string> Items { get; init; }

        [Option]
        public ImmutableDictionary<string, string> Lookup { get; init; } = ImmutableDictionary<string, string>.Empty;

        [Option]
        public IImmutableSet<string>? Tags { get; init; }
    }

    public record TestOptions
    {
        [Option]
        public char Letter { get; init; }

        [Option]
        public KeyValuePair<string, string> Pair { get; init; }

        [Option]
        public Collection<string> Items { get; init; } = [];

        [Option]
        public ISet<string> Set { get; init; } = new HashSet<string>();

        [Option]
        public SortedSet<string> Sorted { get; init; } = [];

        [Option]
        public TestEnum? Level { get; init; }

        [Option]
        public TestEnum Other { get; set; } = TestEnum.ValueB;

        [Value(0)]
        public string? Name { get; init; }
    }

    public enum TestEnum
    {
        ValueA,
        ValueB,
        Été,
        Σ,
        @default,
    }
}
