using System.Globalization;
using DotNetCampus.Cli.Compiler;
using DotNetCampus.Cli.Exceptions;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace DotNetCampus.Cli.Tests.ParsingStyles;

[TestClass]
public class NumberArgumentTests
{
    private CultureInfo _originalCulture = CultureInfo.CurrentCulture;

    [TestInitialize]
    public void Initialize()
    {
        _originalCulture = CultureInfo.CurrentCulture;
        CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
    }

    [TestCleanup]
    public void Cleanup()
    {
        CultureInfo.CurrentCulture = _originalCulture;
    }

    [TestMethod]
    // int?
    [DataRow(new[] { "--fps", "1.9" }, TestCommandLineStyle.Flexible, DisplayName = "[Flexible] --fps 1.9")]
    [DataRow(new[] { "--fps", "1.9" }, TestCommandLineStyle.DotNet, DisplayName = "[DotNet] --fps 1.9")]
    [DataRow(new[] { "--fps=1.9" }, TestCommandLineStyle.Gnu, DisplayName = "[Gnu] --fps=1.9")]
    [DataRow(new[] { "/Fps:1.9" }, TestCommandLineStyle.Windows, DisplayName = "[Windows] /Fps:1.9")]
    [DataRow(new[] { "test://?fps=1.9" }, TestCommandLineStyle.Url, DisplayName = "[Url] test://?fps=1.9")]
    [DataRow(new[] { "--fps", "1.0" }, TestCommandLineStyle.DotNet, DisplayName = "[DotNet] --fps 1.0")]
    [DataRow(new[] { "--fps", "2147483648" }, TestCommandLineStyle.DotNet, DisplayName = "[DotNet] --fps 2147483648")]
    [DataRow(new[] { "--fps", "-2147483649" }, TestCommandLineStyle.DotNet, DisplayName = "[DotNet] --fps -2147483649")]
    [DataRow(new[] { "--fps", "invalid" }, TestCommandLineStyle.DotNet, DisplayName = "[DotNet] --fps invalid")]
    // byte, ulong
    [DataRow(new[] { "--count", "-1" }, TestCommandLineStyle.DotNet, DisplayName = "[DotNet] --count -1")]
    [DataRow(new[] { "--count", "256" }, TestCommandLineStyle.DotNet, DisplayName = "[DotNet] --count 256")]
    [DataRow(new[] { "--size", "18446744073709551616" }, TestCommandLineStyle.DotNet, DisplayName = "[DotNet] --size 18446744073709551616")]
    // double, float, decimal
    [DataRow(new[] { "--ratio", "1e3" }, TestCommandLineStyle.DotNet, DisplayName = "[DotNet] --ratio 1e3")]
    [DataRow(new[] { "--ratio", "NaN" }, TestCommandLineStyle.DotNet, DisplayName = "[DotNet] --ratio NaN")]
    [DataRow(new[] { "--ratio", "Infinity" }, TestCommandLineStyle.DotNet, DisplayName = "[DotNet] --ratio Infinity")]
    [DataRow(new[] { "--scale", "9999999999999999999999999999999999999999" }, TestCommandLineStyle.DotNet, DisplayName = "[DotNet] --scale 9999999999999999999999999999999999999999")]
    [DataRow(new[] { "--price", "79228162514264337593543950336" }, TestCommandLineStyle.DotNet, DisplayName = "[DotNet] --price 79228162514264337593543950336")]
    public void InvalidOptionValue_ThrowsException(string[] args, TestCommandLineStyle style)
    {
        // Arrange
        var commandLine = CommandLine.Parse(args, style.ToParsingOptions());

        // Act & Assert
        Assert.ThrowsExactly<CommandLineParseValueException>(() => commandLine.As<TestOptions>());
    }

    [TestMethod]
    [DataRow(new[] { "--fps", "0" }, TestCommandLineStyle.Flexible, DisplayName = "[Flexible] --fps 0")]
    [DataRow(new[] { "--fps", "0" }, TestCommandLineStyle.DotNet, DisplayName = "[DotNet] --fps 0")]
    [DataRow(new[] { "--fps=0" }, TestCommandLineStyle.Gnu, DisplayName = "[Gnu] --fps=0")]
    [DataRow(new[] { "/Fps:0" }, TestCommandLineStyle.Windows, DisplayName = "[Windows] /Fps:0")]
    [DataRow(new[] { "test://?fps=0" }, TestCommandLineStyle.Url, DisplayName = "[Url] test://?fps=0")]
    public void ExplicitZero_AssignsZero(string[] args, TestCommandLineStyle style)
    {
        // Arrange
        var commandLine = CommandLine.Parse(args, style.ToParsingOptions());

        // Act
        var options = commandLine.As<TestOptions>();

        // Assert
        Assert.AreEqual(0, options.Fps);
        Assert.AreEqual((byte)42, options.Count);
    }

    [TestMethod]
    [DataRow(new[] { "--count", "0" }, TestCommandLineStyle.DotNet, DisplayName = "[DotNet] --count 0")]
    public void MissingNullableOption_AssignsNull(string[] args, TestCommandLineStyle style)
    {
        // Arrange
        var commandLine = CommandLine.Parse(args, style.ToParsingOptions());

        // Act
        var options = commandLine.As<TestOptions>();

        // Assert
        Assert.IsNull(options.Fps);
        Assert.AreEqual((byte)0, options.Count);
    }

    [TestMethod]
    [DataRow(new[] { "--fps", "-2147483648", "--count", "255", "--size", "18446744073709551615" }, TestCommandLineStyle.DotNet, DisplayName = "[DotNet] --fps -2147483648 --count 255 --size 18446744073709551615")]
    public void IntegerBoundaries(string[] args, TestCommandLineStyle style)
    {
        // Arrange
        var commandLine = CommandLine.Parse(args, style.ToParsingOptions());

        // Act
        var options = commandLine.As<TestOptions>();

        // Assert
        Assert.AreEqual(int.MinValue, options.Fps);
        Assert.AreEqual(byte.MaxValue, options.Count);
        Assert.AreEqual(ulong.MaxValue, options.Size);
    }

    [TestMethod]
    [DataRow(new[] { "7" }, 7, TestCommandLineStyle.DotNet, DisplayName = "[DotNet] 7")]
    [DataRow(new[] { "2147483647" }, int.MaxValue, TestCommandLineStyle.DotNet, DisplayName = "[DotNet] 2147483647")]
    public void IntegerPositionalArgument(string[] args, int expected, TestCommandLineStyle style)
    {
        // Arrange
        var commandLine = CommandLine.Parse(args, style.ToParsingOptions());

        // Act
        var options = commandLine.As<TestOptions>();

        // Assert
        Assert.AreEqual(expected, options.Index);
    }

    [TestMethod]
    [DataRow(new[] { "1.9" }, TestCommandLineStyle.DotNet, DisplayName = "[DotNet] 1.9")]
    public void FractionalPositionalArgument_ThrowsException(string[] args, TestCommandLineStyle style)
    {
        // Arrange
        var commandLine = CommandLine.Parse(args, style.ToParsingOptions());

        // Act & Assert
        Assert.ThrowsExactly<CommandLineParseValueException>(() => commandLine.As<TestOptions>());
    }

    [TestMethod]
    [DataRow(new[] { "--fps", "1.234-", "--ratio", "1.234,5", "--price", "2,75" }, TestCommandLineStyle.DotNet, DisplayName = "[DotNet] --fps 1.234- --ratio 1.234,5 --price 2,75")]
    public void Number_UsesCurrentCulture(string[] args, TestCommandLineStyle style)
    {
        // Arrange
        CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("de-DE");
        var commandLine = CommandLine.Parse(args, style.ToParsingOptions());

        // Act
        var options = commandLine.As<TestOptions>();

        // Assert
        Assert.AreEqual(-1234, options.Fps);
        Assert.AreEqual(1234.5, options.Ratio);
        Assert.AreEqual(2.75m, options.Price);
    }

    [TestMethod]
    [DataRow(new[] { "--fps", "1,9" }, TestCommandLineStyle.DotNet, DisplayName = "[DotNet] --fps 1,9")]
    public void IntegerWithCurrentDecimalSeparator_ThrowsException(string[] args, TestCommandLineStyle style)
    {
        // Arrange
        CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("de-DE");
        var commandLine = CommandLine.Parse(args, style.ToParsingOptions());

        // Act & Assert
        Assert.ThrowsExactly<CommandLineParseValueException>(() => commandLine.As<TestOptions>());
    }

    [TestMethod]
    [DataRow(new[] { "--ratio", "0.000000000000000000000000000001", "--scale", "1000000000000000000000000000000" }, TestCommandLineStyle.DotNet, DisplayName = "[DotNet] --ratio 0.000000000000000000000000000001 --scale 1000000000000000000000000000000")]
    public void FloatingPointValue_OutsideDecimalRange(string[] args, TestCommandLineStyle style)
    {
        // Arrange
        var commandLine = CommandLine.Parse(args, style.ToParsingOptions());

        // Act
        var options = commandLine.As<TestOptions>();

        // Assert
        Assert.AreEqual(1e-30, options.Ratio);
        Assert.AreEqual(1e30f, options.Scale);
    }

    [TestMethod]
    [DataRow(null, "1.9", DisplayName = "null, 1.9")]
    [DataRow(60, "2147483648", DisplayName = "60, 2147483648")]
    public void IgnoreExceptions_PreservesPreviousValue(int? previousValue, string value)
    {
        // Arrange
        var fps = previousValue;

        // Act
        NumberArgument.AssignTo(ref fps, value, ignoreExceptions: true);

        // Assert
        Assert.AreEqual(previousValue, fps);
    }

    public record TestOptions
    {
        [Option]
        public int? Fps { get; init; }

        [Option]
        public byte Count { get; set; } = 42;

        [Option]
        public ulong Size { get; init; }

        [Option]
        public double Ratio { get; set; }

        [Option]
        public float Scale { get; set; }

        [Option]
        public decimal Price { get; set; }

        [Value(0)]
        public int? Index { get; set; }
    }
}
