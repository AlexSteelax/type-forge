using System.Reflection;
using System.Text;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Text;

namespace Steelax.TypeForge.Generator;

/// <summary>
///     Emits the <c>Steelax.TypeForge</c> marker attributes and, for every
///     <c>[TypeForgeBuilder]</c>-annotated struct, the typed fluent stage chain.
/// </summary>
[Generator(LanguageNames.CSharp)]
public sealed class TypeForgeGenerator : IIncrementalGenerator
{
    private const string AttributesResourceName = "Steelax.TypeForge.Generator.Templates.Attributes.txt";

    /// <inheritdoc />
    public void Initialize(IncrementalGeneratorInitializationContext context)
    {
        context.RegisterPostInitializationOutput(static ctx =>
        {
            var assembly = Assembly.GetExecutingAssembly();
            using var stream = assembly.GetManifestResourceStream(AttributesResourceName);

            if (stream is null)
            {
                return;
            }

            using var reader = new StreamReader(stream, Encoding.UTF8);
            var source = reader.ReadToEnd();

            ctx.AddSource("TypeForge.Attributes.g.cs", SourceText.From(source, Encoding.UTF8));
        });

        var candidates = context.SyntaxProvider.ForAttributeWithMetadataName(
            TypeForgeAnalyzer.BuilderAttributeFullyQualified,
            predicate: static (node, _) =>
                node is Microsoft.CodeAnalysis.CSharp.Syntax.StructDeclarationSyntax
                    or Microsoft.CodeAnalysis.CSharp.Syntax.ClassDeclarationSyntax
                    or Microsoft.CodeAnalysis.CSharp.Syntax.RecordDeclarationSyntax,
            transform: static (ctx, ct) => (INamedTypeSymbol)ctx.TargetSymbol);

        IncrementalValuesProvider<TypeForgeResult> results = candidates.Select(
            static (INamedTypeSymbol symbol, CancellationToken ct) => TypeForgeAnalyzer.Analyze(symbol, ct));

        context.RegisterSourceOutput(results, static (spc, result) =>
        {
            foreach (var diagnostic in result.Diagnostics)
            {
                spc.ReportDiagnostic(diagnostic);
            }

            var model = result.Model;
            if (model is null)
            {
                return;
            }

            var source = TypeForgeEmitter.Emit(model);
            spc.AddSource(model.HintName, SourceText.From(source, Encoding.UTF8));
        });
    }
}