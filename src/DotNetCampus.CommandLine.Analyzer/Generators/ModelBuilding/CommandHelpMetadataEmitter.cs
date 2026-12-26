using DotNetCampus.Cli.Utils;
using DotNetCampus.CommandLine.Generators.Builders;
using DotNetCampus.CommandLine.Generators.Models;

namespace DotNetCampus.CommandLine.Generators.ModelBuilding;

/// <summary>
/// 生成命令对象创建器的嵌套 <c>Metadata</c> 类型及其帮助元数据（<c>GetHelp</c>）。
/// </summary>
internal static class CommandHelpMetadataEmitter
{
    public static void EmitMetadataType(TypeDeclarationSourceTextBuilder builder, CommandObjectGeneratingModel model)
    {
        var modifier = model.IsPublic ? "public" : "internal";
        builder.AddTypeDeclaration(
            $"{modifier} sealed class Metadata : global::DotNetCampus.Cli.Compiler.ICommandObjectMetadata",
            metadata => metadata
                .AddMethodDeclaration("public object Build(global::DotNetCampus.Cli.Compiler.CommandRunningContext context)", m => m
                    .AddRawStatement($"return {model.GetGlobalBuilderTypeName()}.__Create(context);"))
                .AddMethodDeclaration("public global::DotNetCampus.Cli.Compiler.CommandHelpMetadata? GetHelp()", m => m
                    .AddRawStatement(GenerateGetHelpReturnStatement(model))));
    }

    private static string GenerateGetHelpReturnStatement(CommandObjectGeneratingModel model)
    {
        var commandName = model.CommandNames.ToStringLiteral();
        var description = model.Description.ToStringLiteral();
        var options = string.Join("\n", model.OptionProperties.Select(x => $"{GenerateOptionHelpInfo(x)},"));
        var positionals = string.Join("\n", model.PositionalArgumentProperties.Select(x => $"{GeneratePositionalHelpInfo(x)},"));

        return $$"""
            return new global::DotNetCampus.Cli.Compiler.CommandHelpMetadata
            {
                CommandName = {{commandName}},
                Description = {{description}},
                Options =
                [
            {{options}}
                ],
                PositionalArguments =
                [
            {{positionals}}
                ],
            };
            """;
    }

    private static string GenerateOptionHelpInfo(OptionalArgumentPropertyGeneratingModel option)
    {
        var shortNames = string.Join(", ", option.ShortNames.Select(x => x.ToStringLiteral()));
        var longNames = string.Join(", ", option.OrdinalLongNames.Select(x => x.ToStringLiteral()));
        var valueName = option.ValueName.ToStringLiteral();
        var description = option.Description.ToStringLiteral();
        var valueType = option.Type.AsCommandValueKind().ToCommandValueTypeName();
        return $$"""
                    new global::DotNetCampus.Cli.Compiler.OptionHelpInfo
                    {
                        ShortNames = [{{shortNames}}],
                        LongNames = [{{longNames}}],
                        ValueName = {{valueName}},
                        Description = {{description}},
                        IsRequired = {{(option.IsRequired ? "true" : "false")}},
                        ValueType = {{valueType}},
                    }
            """;
    }

    private static string GeneratePositionalHelpInfo(PositionalArgumentPropertyGeneratingModel positional)
    {
        var argumentName = NamingHelper.MakeKebabCase(positional.PropertyName, true, true).Replace('-', '_');
        var description = positional.Description.ToStringLiteral();
        var count = positional.Length == int.MaxValue ? "null" : positional.Length.ToString();
        return $$"""
                    new global::DotNetCampus.Cli.Compiler.ValueHelpInfo
                    {
                        Index = {{positional.Index}},
                        Count = {{count}},
                        Name = "{{argumentName}}",
                        Description = {{description}},
                        IsRequired = {{(positional.IsRequired ? "true" : "false")}},
                    }
            """;
    }
}
