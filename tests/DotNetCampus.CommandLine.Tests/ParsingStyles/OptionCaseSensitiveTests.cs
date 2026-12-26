using DotNetCampus.Cli.Compiler;
using DotNetCampus.Cli.Exceptions;
using DotNetCampus.Cli.Utils.Parsers;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace DotNetCampus.Cli.Tests.ParsingStyles;

[TestClass]
public class OptionCaseSensitiveTests
{
    [TestMethod]
    [DataRow(new[] { "--Option-Name1=value" }, TestCommandLineStyle.DotNet, DisplayName = "[DotNet] --Option-Name1=value")]
    [DataRow(new[] { "--OPTION-NAME1=value" }, TestCommandLineStyle.DotNet, DisplayName = "[DotNet] --OPTION-NAME1=value")]
    [DataRow(new[] { "--Option-Name1=value" }, TestCommandLineStyle.Gnu, DisplayName = "[Gnu] --Option-Name1=value")]
    [DataRow(new[] { "--OPTION-NAME1=value" }, TestCommandLineStyle.Gnu, DisplayName = "[Gnu] --OPTION-NAME1=value")]
    public void CaseSensitive(string[] args, TestCommandLineStyle style)
    {
        // Arrange
        var commandLine = CommandLine.Parse(args, style.ToParsingOptions());

        // Act
        var exception = Assert.ThrowsExactly<CommandLineParseException>(() => commandLine.As<TestOptions>());

        // Assert
        Assert.AreEqual(CommandLineParsingError.OptionalArgumentNotFound, exception.Reason);
    }

    [TestMethod]
    [DataRow(new[] { "--Option-Name1=value" }, TestCommandLineStyle.Flexible, DisplayName = "[Flexible] --Option-Name1=value")]
    [DataRow(new[] { "--OPTION-NAME1=value" }, TestCommandLineStyle.Flexible, DisplayName = "[Flexible] --OPTION-NAME1=value")]
    [DataRow(new[] { "-optionName1=value" }, TestCommandLineStyle.Flexible, DisplayName = "[Flexible] -optionName1=value")]
    [DataRow(new[] { "-optionname1=value" }, TestCommandLineStyle.Flexible, DisplayName = "[Flexible] -optionname1=value")]
    [DataRow(new[] { "-optionname1=value" }, TestCommandLineStyle.Windows, DisplayName = "[Windows] -optionname1=value")]
    [DataRow(new[] { "-OPTIONNAME1=value" }, TestCommandLineStyle.Windows, DisplayName = "[Windows] -OPTIONNAME1=value")]
    [DataRow(new[] { "-optionName1=value" }, TestCommandLineStyle.Windows, DisplayName = "[Windows] -optionName1=value")]
    [DataRow(new[] { "test://?Option-Name1=value" }, TestCommandLineStyle.Url, DisplayName = "[Url] test://?Option-Name1=value")]
    [DataRow(new[] { "test://?OPTION-NAME1=value" }, TestCommandLineStyle.Url, DisplayName = "[Url] test://?OPTION-NAME1=value")]
    public void CaseInsensitive(string[] args, TestCommandLineStyle style)
    {
        // Arrange
        var commandLine = CommandLine.Parse(args, style.ToParsingOptions());

        // Act
        var options = commandLine.As<TestOptions>();

        // Assert
        Assert.AreEqual("value", options.OptionName1);
    }

    [TestMethod]
    [DataRow(new[] { "test://?option-name1=value" }, TestCommandLineStyle.Url, DisplayName = "[Url] test://?option-name1=value")]
    [DataRow(new[] { "Test://?option-name1=value" }, TestCommandLineStyle.Url, DisplayName = "[Url] Test://?option-name1=value")]
    [DataRow(new[] { "TEST://?option-name1=value" }, TestCommandLineStyle.Url, DisplayName = "[Url] TEST://?option-name1=value")]
    public void UrlCaseInsensitive(string[] args, TestCommandLineStyle style)
    {
        // Arrange
        var commandLine = CommandLine.Parse(args, style.ToParsingOptions());

        // Act
        var options = commandLine.As<TestOptions>();

        // Assert
        Assert.AreEqual("value", options.OptionName1);
    }

    [TestMethod]
    [DataRow("PRINT", false, CommandNamingPolicy.Both, nameof(MixedOptions.Exact), DisplayName = "[Both, IgnoreCase] PRINT -> Exact")]
    [DataRow("pRiNt", false, CommandNamingPolicy.Both, nameof(MixedOptions.Default), DisplayName = "[Both, IgnoreCase] pRiNt -> Default")]
    [DataRow("pRiNt", true, CommandNamingPolicy.Both, nameof(MixedOptions.Insensitive), DisplayName = "[Both, CaseSensitive] pRiNt -> Insensitive")]
    [DataRow("Print", true, CommandNamingPolicy.PascalCase, nameof(MixedOptions.Default), DisplayName = "[PascalCase, CaseSensitive] Print -> Default")]
    [DataRow("Print", true, CommandNamingPolicy.Both, nameof(MixedOptions.Insensitive), DisplayName = "[Both, CaseSensitive] Print -> Insensitive")]
    [DataRow("Alias", true, CommandNamingPolicy.Both, nameof(MixedOptions.Default), DisplayName = "[Both, CaseSensitive] Alias -> Default")]
    [DataRow("Alias", true, CommandNamingPolicy.Ordinal, "", DisplayName = "[Ordinal, CaseSensitive] Alias -> NotMatch")]
    [DataRow("TwoWords", false, CommandNamingPolicy.Both, nameof(MixedOptions.Exact), DisplayName = "[Both, IgnoreCase] TwoWords -> Exact")]
    [DataRow("TwoWords", false, CommandNamingPolicy.PascalCase, nameof(MixedOptions.Default), DisplayName = "[PascalCase, IgnoreCase] TwoWords -> Default")]
    [DataRow("twowords", true, CommandNamingPolicy.Both, "", DisplayName = "[Both, CaseSensitive] twowords -> NotMatch")]
    [DataRow("unknown", false, CommandNamingPolicy.Both, "", DisplayName = "[Both, IgnoreCase] unknown -> NotMatch")]
    public void LongOptionPriority(string name, bool caseSensitive, CommandNamingPolicy policy, string expected)
    {
        // Arrange
        var builder = new OptionCaseSensitiveTests_MixedOptionsBuilder();

        // Act
        var match = builder.MatchLongOption(name, caseSensitive, policy);

        // Assert
        Assert.AreEqual(expected, GetMatchedPropertyName(match));
    }

    [TestMethod]
    [DataRow("P", false, nameof(MixedOptions.Exact), DisplayName = "[IgnoreCase] P -> Exact")]
    [DataRow("A", true, "", DisplayName = "[CaseSensitive] A -> NotMatch")]
    [DataRow("A", false, nameof(MixedOptions.Default), DisplayName = "[IgnoreCase] A -> Default")]
    [DataRow("I", true, nameof(MixedOptions.Insensitive), DisplayName = "[CaseSensitive] I -> Insensitive")]
    [DataRow("e", false, "", DisplayName = "[IgnoreCase] e -> NotMatch")]
    public void ShortOptionPriority(string name, bool caseSensitive, string expected)
    {
        // Arrange
        var builder = new OptionCaseSensitiveTests_MixedOptionsBuilder();

        // Act
        var match = builder.MatchShortOption(name, caseSensitive);

        // Assert
        Assert.AreEqual(expected, GetMatchedPropertyName(match));
    }

    // 属性索引按 MixedOptions 中的选项声明顺序分配。
    private static string GetMatchedPropertyName(OptionValueMatch match) => match.PropertyIndex switch
    {
        -1 => "",
        0 => nameof(MixedOptions.Default),
        1 => nameof(MixedOptions.Insensitive),
        2 => nameof(MixedOptions.Exact),
        _ => throw new AssertFailedException($"未知属性索引 {match.PropertyIndex}"),
    };

    public record MixedOptions
    {
        [Option(new[] { "p", "a" }, new[] { "print", "alias", "two-words" })]
        public bool Default { get; init; }

        [Option('i', "PrInt", CaseSensitive = false)]
        public bool Insensitive { get; init; }

        [Option(new[] { "P", "E" }, new[] { "PRINT", "TwoWords" }, CaseSensitive = true)]
        public bool Exact { get; init; }
    }

    public record TestOptions
    {
        [Option("option-name1")]
        public string? OptionName1 { get; set; }

        [Option("OptionName2")]
        public string? OptionName2 { get; set; }
    }
}
