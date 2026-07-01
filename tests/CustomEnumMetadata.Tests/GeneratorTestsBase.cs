using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace Dahonoss.CustomEnumMetadata.Tests;

public abstract class GeneratorTestsBase
{
    protected const string BaseGeneratorOutputPath = "Dahonoss.CustomEnumMetadata\\Dahonoss.CustomEnumMetadata.CustomEnumMetadataGenerator";

#pragma warning disable CS8618 // Non-nullable field must contain a non-null value when exiting constructor. Consider adding the 'required' modifier or declaring as nullable.
    public TestContext TestContext { get; set; }
#pragma warning restore CS8618 // Non-nullable field must contain a non-null value when exiting constructor. Consider adding the 'required' modifier or declaring as nullable.

    protected CSharpSyntaxTree CreateSyntaxTree(string source, LanguageVersion languageVersion = LanguageVersion.Default)
    {
        return (CSharpSyntaxTree)CSharpSyntaxTree.ParseText(source,
            CSharpParseOptions.Default.WithLanguageVersion(languageVersion),
            cancellationToken: TestContext.CancellationToken);
    }

    protected static CSharpCompilation CreateCompilation(params SyntaxTree[] syntaxTrees)
    {
        return CSharpCompilation.Create("Test", syntaxTrees, references: Basic.Reference.Assemblies.Net100.References.All);
    }

    protected static CSharpCompilation CreateCompilation(CSharpCompilationOptions compilationOptions, params SyntaxTree[] syntaxTrees)
    {
        return CSharpCompilation.Create("Test", syntaxTrees, references: Basic.Reference.Assemblies.Net100.References.All, compilationOptions);
    }

    protected static CSharpGeneratorDriver CreateDriver(LanguageVersion languageVersion = LanguageVersion.Default, bool trackSteps = false)
    {
        var parseOptions = CSharpParseOptions.Default;
        if (languageVersion != LanguageVersion.Default)
            parseOptions = parseOptions.WithLanguageVersion(languageVersion);

        var generator = new CustomEnumMetadataGenerator();
        var driver = CSharpGeneratorDriver.Create([generator.AsSourceGenerator()],
            parseOptions: parseOptions,
            driverOptions: new GeneratorDriverOptions(IncrementalGeneratorOutputKind.None, trackSteps));

        return driver;
    }

    protected GeneratorDriverRunResult ExecuteGenerator(string sourceCode, LanguageVersion languageVersion = default, bool trackSteps = false, NullableContextOptions nullableContext = NullableContextOptions.Enable, bool noDefaultImports = false)
    {
        var syntaxTree = CreateSyntaxTree(sourceCode, languageVersion);
        var compilation = CreateCompilation(syntaxTree);
        if (!noDefaultImports)
            compilation = compilation.WithOptions(compilation.Options.WithUsings("System", "System.Collections.Generic"));
        
        if (nullableContext != NullableContextOptions.Disable)
        {
            compilation = compilation.WithOptions(compilation.Options.WithNullableContextOptions(nullableContext));
        }

        GeneratorDriver driver = CreateDriver(compilation.LanguageVersion, trackSteps)
            .RunGenerators(compilation, TestContext.CancellationToken);

        return driver.GetRunResult();
    }
}
