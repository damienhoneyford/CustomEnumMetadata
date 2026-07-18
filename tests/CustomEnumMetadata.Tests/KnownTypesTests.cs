using static Dahonoss.CustomEnumMetadata.CustomEnumMetadataGenerator;

namespace Dahonoss.CustomEnumMetadata.Tests;

[TestClass]
public class KnownTypesTests : GeneratorTestsBase
{
    [TestMethod]
    public void Ctor_WithEmptyCompilation_Throws()
    {
        var compilation = Microsoft.CodeAnalysis.CSharp.CSharpCompilation.Create("Test");

        Assert.ThrowsExactly<InvalidOperationException>(() => new KnownTypes(compilation));
    }

    [TestMethod]
    public void Equals_FromIdenticalCompilations_ReturnsTrue()
    {
        _ = CreateDriver()
            .RunGeneratorsAndUpdateCompilation(CreateCompilation(), out var firstCompilation, out _, TestContext.CancellationToken);

        _ = CreateDriver()
            .RunGeneratorsAndUpdateCompilation(CreateCompilation(), out var secondCompilation, out _, TestContext.CancellationToken);

        var kt1 = new KnownTypes(firstCompilation);
        var kt2 = new KnownTypes(secondCompilation);

        Assert.AreEqual(kt1, kt2);
    }

    [TestMethod]
    public void Equals_FromNonIdenticalCompilations_ReturnsFalse()
    {
        var compilation = CreateCompilation();

        _ = CreateDriver()
            .RunGeneratorsAndUpdateCompilation(compilation, out var firstCompilation, out _, TestContext.CancellationToken);

        compilation = compilation
            .WithOptions(compilation.Options.WithNullableContextOptions(Microsoft.CodeAnalysis.NullableContextOptions.Disable));

        _ = CreateDriver()
            .RunGeneratorsAndUpdateCompilation(compilation, out var secondCompilation, out _, TestContext.CancellationToken);

        var kt1 = new KnownTypes(firstCompilation);
        var kt2 = new KnownTypes(secondCompilation);

        Assert.AreEqual(kt1, kt2);
    }
}
