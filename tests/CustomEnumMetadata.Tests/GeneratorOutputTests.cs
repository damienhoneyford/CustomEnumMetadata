namespace Dahonoss.CustomEnumMetadata.Tests;

[TestClass]
public class GeneratorOutputTests : GeneratorTestsBase
{
    [TestMethod(DisplayName = "Generator Output Tests")]
    [GeneratorTestData("SimpleEnumWithoutStandardMethods")]
    [GeneratorTestData("SimpleEnumWithStandardMethods")]
    [GeneratorTestData("SimpleEnumWithoutMetadataProviders")]
    [GeneratorTestData("SimpleEnumWithOnlyPublicMetadataProperties")]
    [GeneratorTestData("SimpleEnumWithSingleAltId")]
    [GeneratorTestData("SimpleEnumWithSingleAltIdAndExplicitPluralName")]
    [GeneratorTestData("SimpleEnumWithMultipleAltIds")]
    [GeneratorTestData("SimpleEnumWithMultipleAltIdsAndExplicitSingularName")]
    [GeneratorTestData("SimpleEnumWithDateTimeConversion")]
    [GeneratorTestData("SimpleEnumWithBigIntegerConversionAndSpecificCulture")]
    [GeneratorTestData("SimpleEnumWithRuntimeConversionToDecimal")]
    [GeneratorTestData("SimpleEnumInsideGenericClass")]
    public void Generator_EmitsCorrectCode(string dataId, string inputCode, string? expectedOutputCode)
    {
        var result = ExecuteGenerator(inputCode);
        var generatedContent = result.GeneratedTrees.SingleOrDefault(t => t.FilePath.StartsWith(BaseGeneratorOutputPath) && t.FilePath.EndsWith($"{dataId}.g.cs"));
        var expectedOutput = expectedOutputCode is not null
            ? CreateSyntaxTree(expectedOutputCode)
            : null;

        Assert.IsEmpty(result.Diagnostics);
        if (expectedOutputCode is null)
            Assert.IsNull(generatedContent);
        else
        {
            Assert.IsNotNull(generatedContent);
            Assert.IsTrue(expectedOutput!.IsEquivalentTo(generatedContent));
        }
    }

    [TestMethod(DisplayName = "Native Attribute Data Type Tests")]
    [GeneratorTestAttributeDataTypes]
    public void NativeAttributeDataTypes_EmitCorrectCode(string dataTypeName, string input, string output)
    {
        var result = ExecuteGenerator(input);
        var generatedContent = result.GeneratedTrees.SingleOrDefault(static t => t.FilePath == $"{BaseGeneratorOutputPath}\\SimpleEnumToTestDataType.g.cs");
        var expectedOutput = CreateSyntaxTree(output);

        Assert.IsEmpty(result.Diagnostics);
        Assert.IsNotNull(generatedContent);
        Assert.IsTrue(expectedOutput.IsEquivalentTo(generatedContent));
    }

    [TestMethod(DisplayName = "Conversion Data Type Tests")]
    [GeneratorTestConversionTypes]
    public void InBuiltConversionDataTypes_EmitCorrectCode(string _, string input, string output)
    {
        var result = ExecuteGenerator(input);
        var generatedContent = result.GeneratedTrees.SingleOrDefault(static t => t.FilePath == $"{BaseGeneratorOutputPath}\\SimpleEnumToTestDataType.g.cs");
        var expectedOutput = CreateSyntaxTree(output);

        Assert.IsEmpty(result.Diagnostics);
        Assert.IsNotNull(generatedContent);
        Assert.IsTrue(expectedOutput.IsEquivalentTo(generatedContent));
    }

    [TestMethod]
    public void Generator_CachesIncrementalContent()
    {
        var syntaxTree = CreateSyntaxTree(File.ReadAllText(".\\Data\\SimpleEnumInsideGenericClass\\Input.cs"));

        var compilation = CreateCompilation(syntaxTree);
        compilation = compilation.WithOptions(compilation.Options.WithNullableContextOptions(Microsoft.CodeAnalysis.NullableContextOptions.Enable));

        var driver = CreateDriver(trackSteps: true)
            .RunGenerators(compilation, TestContext.CancellationToken);

        var firstResult = driver.GetRunResult().Results.Single();

        compilation = compilation.AddSyntaxTrees(CreateSyntaxTree("// Non-affecting Source Code"));

        driver = driver.RunGenerators(compilation, TestContext.CancellationToken);

        var result = driver.GetRunResult().Results.Single();
        var modifiedOutputs = result
            .TrackedOutputSteps
            .SelectMany(static outputStep => outputStep.Value)
            .SelectMany(static output => output.Outputs)
            .Where(static output => output.Reason == Microsoft.CodeAnalysis.IncrementalStepRunReason.Modified);

        Assert.IsEmpty(modifiedOutputs);
    }

    [TestMethod]
    public void Generator_WithExternallyDeclaredCustomMetadataProvider_EmitsCorrectCode()
    {
        var (input, output) = GeneratorTestDataAttribute.GetData("ExternallyDeclaredMetadataProvider");

        var compilation = CreateCompilation(CreateSyntaxTree(input))
            .AddReferences(Microsoft.CodeAnalysis.MetadataReference.CreateFromFile(".\\Dahonoss.CustomEnumMetadata.Tests.Common.dll"));

        var driver = CreateDriver()
            .RunGenerators(compilation, TestContext.CancellationToken);

        var result = driver.GetRunResult();
        var generatedContent = result.GeneratedTrees.SingleOrDefault(static t => t.FilePath == $"{BaseGeneratorOutputPath}\\TestEnum.g.cs");
        var expectedOutput = CreateSyntaxTree(output!);

        Assert.IsEmpty(result.Diagnostics);
        Assert.IsNotNull(generatedContent);
        Assert.IsTrue(expectedOutput.IsEquivalentTo(generatedContent));
    }
}
