using System.Collections.Generic;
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
        Assert.AreEqual(0, options.Items.Count);
        Assert.AreEqual(0, options.Set.Count);
        Assert.AreEqual(0, options.Sorted.Count);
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
    }
}
