using DotNetCampus.CommandLine.Generators.ModelBuilding;
using DotNetCampus.CommandLine.Generators.ModelProviding;
using DotNetCampus.CommandLine.Generators.Models;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace DotNetCampus.CommandLine.Generators;

/// <summary>
/// 为命令行参数的模型对象生成创建器代码。
/// </summary>
[Generator(LanguageNames.CSharp)]
public class ModelBuilderGenerator : IIncrementalGenerator
{
    public void Initialize(IncrementalGeneratorInitializationContext context)
    {
        var commandOptionsProvider = context.SelectCommandObjects();
        context.RegisterSourceOutput(commandOptionsProvider, Execute);
    }

    private static void Execute(SourceProductionContext context, CommandObjectGeneratingModel model)
    {
        if (ReportDiagnostics(context, model))
        {
            return;
        }

        var code = CommandObjectBuilderCodeGenerator.Generate(model);
        context.AddSource($"CommandLine.Models/{model.CommandObjectType.ToDisplayString()}.cs", code);
    }

    private static bool ReportDiagnostics(SourceProductionContext context, CommandObjectGeneratingModel model)
    {
        var fileName = model.CommandObjectType.ToDisplayString();
        if (fileName.Contains('<'))
        {
            context.ReportDiagnostic(Diagnostic.Create(
                Diagnostics.DCL301_GenericCommandObjectTypeNotSupported,
                model.CommandObjectType.DeclaringSyntaxReferences.FirstOrDefault()?
                    .GetSyntax().DescendantNodesAndSelf().OfType<TypeDeclarationSyntax>().FirstOrDefault()?
                    .Identifier.GetLocation(),
                fileName));
            return true;
        }

        if (model.OptionProperties.FindFirstDuplicateName() is ({ } name, { } location))
        {
            context.ReportDiagnostic(Diagnostic.Create(
                Diagnostics.DCL204_DuplicateOptionNames,
                location,
                name));
            return true;
        }

        return false;
    }
}
