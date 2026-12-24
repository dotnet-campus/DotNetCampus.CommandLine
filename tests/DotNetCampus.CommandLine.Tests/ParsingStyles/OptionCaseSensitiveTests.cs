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
    [DataRow("PRINT", false, CommandNamingPolicy.Both, nameof(MixedOptions.Exact))]
    [DataRow("pRiNt", false, CommandNamingPolicy.Both, nameof(MixedOptions.Default))]
    [DataRow("pRiNt", true, CommandNamingPolicy.Both, nameof(MixedOptions.Insensitive))]
    [DataRow("Print", true, CommandNamingPolicy.PascalCase, nameof(MixedOptions.Default))]
    [DataRow("Print", true, CommandNamingPolicy.Both, nameof(MixedOptions.Insensitive))]
    [DataRow("Alias", true, CommandNamingPolicy.Both, nameof(MixedOptions.Default))]
    [DataRow("Alias", true, CommandNamingPolicy.Ordinal, "")]
    [DataRow("TwoWords", false, CommandNamingPolicy.Both, nameof(MixedOptions.Exact))]
    [DataRow("TwoWords", false, CommandNamingPolicy.PascalCase, nameof(MixedOptions.Default))]
    [DataRow("twowords", true, CommandNamingPolicy.Both, "")]
    [DataRow("unknown", false, CommandNamingPolicy.Both, "")]
    public void LongOptionPriority(string name, bool caseSensitive, CommandNamingPolicy policy, string expected)
    {
        var builder = new OptionCaseSensitiveTests_MixedOptionsBuilder();
        Assert.AreEqual(expected, builder.MatchLongOption(name, caseSensitive, policy).PropertyName);
    }

    [TestMethod]
    [DataRow("P", false, nameof(MixedOptions.Exact))]
    [DataRow("A", true, "")]
    [DataRow("A", false, nameof(MixedOptions.Default))]
    [DataRow("I", true, nameof(MixedOptions.Insensitive))]
    [DataRow("e", false, "")]
    public void ShortOptionPriority(string name, bool caseSensitive, string expected)
    {
        var builder = new OptionCaseSensitiveTests_MixedOptionsBuilder();
        Assert.AreEqual(expected, builder.MatchShortOption(name, caseSensitive).PropertyName);
    }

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
