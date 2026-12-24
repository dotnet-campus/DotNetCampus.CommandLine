using DotNetCampus.Cli.Compiler;
using DotNetCampus.Cli.Utils.Parsers;
using DotNetCampus.CommandLine.FakeObjects;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace DotNetCampus.Cli.Tests;

/// <summary>
/// 测试命令对象创建器在不同解析路径（跨程序集调用、结构体栈上解析、元数据复用、实例创建器衔接及参数数量阈值边界）下的行为。
/// </summary>
[TestClass]
public class BuilderParsingTests
{
    [TestMethod]
    [DataRow(new[] { "--option", "abc" }, "abc", TestCommandLineStyle.Flexible, DisplayName = "[Flexible] --option abc")]
    [DataRow(new string[] { }, null, TestCommandLineStyle.Flexible, DisplayName = "[Flexible] (empty)")]
    public void As_BuildsModelFromAnotherAssembly(string[] args, string? expectedOption, TestCommandLineStyle style)
    {
        // Arrange
        var commandLine = CommandLine.Parse(args, style.ToParsingOptions());

        // Act
        var options = commandLine.As<CommandObject0InAnotherAssembly>();

        // Assert
        Assert.AreEqual(expectedOption, options.Option);
    }

    [TestMethod]
    [DataRow(new[] { "--count", "42", "-v", "input" }, TestCommandLineStyle.Flexible, DisplayName = "[Flexible] --count 42 -v input")]
    public void StructBuilder_PreservesAssignmentsAcrossArguments(string[] args, TestCommandLineStyle style)
    {
        // Arrange
        var commandLine = CommandLine.Parse(args, style.ToParsingOptions());

        // Act
        var options = commandLine.As<StackOptions>();

        // Assert
        Assert.AreEqual(42, options.Count);
        Assert.IsTrue(options.Verbose);
        Assert.AreEqual("input", options.Input);
    }

    [TestMethod]
    public void Metadata_CreatesIndependentModelsIncludingEmptyArguments()
    {
        // Arrange
        ICommandObjectMetadata metadata = new BuilderParsingTests_DefaultOptionsBuilder.Metadata();
        var countContext = new CommandRunningContext
        {
            CommandLine = CommandLine.Parse(["--count", "42"], CommandLineParsingOptions.Flexible),
        };
        var emptyContext = new CommandRunningContext
        {
            CommandLine = CommandLine.Parse([], CommandLineParsingOptions.Flexible),
        };
        var verboseContext = new CommandRunningContext
        {
            CommandLine = CommandLine.Parse(["-v"], CommandLineParsingOptions.Flexible),
        };

        // Act
        var countOptions = (DefaultOptions)metadata.Build(countContext);
        var emptyOptions = (DefaultOptions)metadata.Build(emptyContext);
        var verboseOptions = (DefaultOptions)metadata.Build(verboseContext);

        // Assert
        Assert.AreEqual(42, countOptions.Count);
        Assert.IsFalse(countOptions.Verbose);
        Assert.AreEqual(7, emptyOptions.Count);
        Assert.IsFalse(emptyOptions.Verbose);
        Assert.AreEqual(7, verboseOptions.Count);
        Assert.IsTrue(verboseOptions.Verbose);
    }

    [TestMethod]
    public void PublicBuilder_KeepsStateWrittenThroughParserInterface()
    {
        // Arrange
        var builder = new BuilderParsingTests_DefaultOptionsBuilder();
        var initialCommandLine = CommandLine.Parse(["--count", "42"], CommandLineParsingOptions.Flexible);
        new CommandLineParser(initialCommandLine, builder, nameof(DefaultOptions), 0).Parse().ThrowIfError();
        var context = new CommandRunningContext
        {
            CommandLine = CommandLine.Parse(["-v"], CommandLineParsingOptions.Flexible),
        };

        // Act
        var options = builder.Build(context);

        // Assert
        Assert.AreEqual(42, options.Count);
        Assert.IsTrue(options.Verbose);
    }

    [TestMethod]
    [DataRow(new[] { "--opt1", "v1", "--opt16", "v16" }, "v1", "v16", TestCommandLineStyle.Flexible, DisplayName = "[Flexible] 16 options (stack state)")]
    [DataRow(new string[] { }, null, null, TestCommandLineStyle.Flexible, DisplayName = "[Flexible] 16 options (empty)")]
    public void SixteenArgumentModel_UsesNestedParseStateCorrectly(string[] args, string? expectedOpt1, string? expectedOpt16, TestCommandLineStyle style)
    {
        // Arrange
        var commandLine = CommandLine.Parse(args, style.ToParsingOptions());

        // Act
        var options = commandLine.As<SixteenOptionModel>();

        // Assert
        Assert.AreEqual(expectedOpt1, options.Opt1);
        Assert.AreEqual(expectedOpt16, options.Opt16);
    }

    [TestMethod]
    [DataRow(new[] { "--opt1", "v1", "--opt17", "v17" }, "v1", "v17", TestCommandLineStyle.Flexible, DisplayName = "[Flexible] 17 options (class builder fallback)")]
    [DataRow(new string[] { }, null, null, TestCommandLineStyle.Flexible, DisplayName = "[Flexible] 17 options (empty)")]
    public void SeventeenArgumentModel_FallsBackToClassBuilderCorrectly(string[] args, string? expectedOpt1, string? expectedOpt17, TestCommandLineStyle style)
    {
        // Arrange
        var commandLine = CommandLine.Parse(args, style.ToParsingOptions());

        // Act
        var options = commandLine.As<SeventeenOptionModel>();

        // Assert
        Assert.AreEqual(expectedOpt1, options.Opt1);
        Assert.AreEqual(expectedOpt17, options.Opt17);
    }

    [Command(ExperimentalUseFullStackParser = true)]
    public readonly record struct StackOptions
    {
        [Option("count")]
        public required int Count { get; init; }

        [Option('v')]
        public bool Verbose { get; init; }

        [Value(0)]
        public string? Input { get; init; }
    }

    public sealed class DefaultOptions
    {
        [Option("count")]
        public int Count { get; set; } = 7;

        [Option('v')]
        public bool Verbose { get; set; }
    }

    public sealed class SixteenOptionModel
    {
        [Option("opt1")] public string? Opt1 { get; init; }
        [Option("opt2")] public string? Opt2 { get; init; }
        [Option("opt3")] public string? Opt3 { get; init; }
        [Option("opt4")] public string? Opt4 { get; init; }
        [Option("opt5")] public string? Opt5 { get; init; }
        [Option("opt6")] public string? Opt6 { get; init; }
        [Option("opt7")] public string? Opt7 { get; init; }
        [Option("opt8")] public string? Opt8 { get; init; }
        [Option("opt9")] public string? Opt9 { get; init; }
        [Option("opt10")] public string? Opt10 { get; init; }
        [Option("opt11")] public string? Opt11 { get; init; }
        [Option("opt12")] public string? Opt12 { get; init; }
        [Option("opt13")] public string? Opt13 { get; init; }
        [Option("opt14")] public string? Opt14 { get; init; }
        [Option("opt15")] public string? Opt15 { get; init; }
        [Option("opt16")] public string? Opt16 { get; init; }
    }

    public sealed class SeventeenOptionModel
    {
        [Option("opt1")] public string? Opt1 { get; init; }
        [Option("opt2")] public string? Opt2 { get; init; }
        [Option("opt3")] public string? Opt3 { get; init; }
        [Option("opt4")] public string? Opt4 { get; init; }
        [Option("opt5")] public string? Opt5 { get; init; }
        [Option("opt6")] public string? Opt6 { get; init; }
        [Option("opt7")] public string? Opt7 { get; init; }
        [Option("opt8")] public string? Opt8 { get; init; }
        [Option("opt9")] public string? Opt9 { get; init; }
        [Option("opt10")] public string? Opt10 { get; init; }
        [Option("opt11")] public string? Opt11 { get; init; }
        [Option("opt12")] public string? Opt12 { get; init; }
        [Option("opt13")] public string? Opt13 { get; init; }
        [Option("opt14")] public string? Opt14 { get; init; }
        [Option("opt15")] public string? Opt15 { get; init; }
        [Option("opt16")] public string? Opt16 { get; init; }
        [Option("opt17")] public string? Opt17 { get; init; }
    }
}
