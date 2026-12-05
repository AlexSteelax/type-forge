using System.Reflection;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Steelax.TypeForge.Generator;

namespace Steelax.TypeForge.Generator.Tests;

/// <summary>Drives the <see cref="TypeForgeGenerator"/> directly from source snippets.</summary>
public static class TestMarshal
{
    public static string GetNoCompilationSource(string name)
    {
        var assembly = Assembly.GetExecutingAssembly();
        var resourceName = $"{typeof(TestMarshal).Namespace}.NoCompilationSources.{name}.cs";

        using var stream = assembly.GetManifestResourceStream(resourceName);

        if (stream == null)
        {
            throw new FileNotFoundException($"Resource '{resourceName}' not found.");
        }

        using var reader = new StreamReader(stream);

        return reader.ReadToEnd();
    }

    public static GeneratorDriverRunResult RunGenerator(params string[] sourceCodes)
    {
        var generator = new TypeForgeGenerator();
        var driver = CSharpGeneratorDriver.Create(generator);

        var compilation = CSharpCompilation.Create(
            "Test",
            sourceCodes.Select(static s => CSharpSyntaxTree.ParseText(s)),
            [
                MetadataReference.CreateFromFile(typeof(object).Assembly.Location),
                MetadataReference.CreateFromFile(typeof(Enumerable).Assembly.Location)
            ]);

        return driver.RunGenerators(compilation).GetRunResult();
    }
}
