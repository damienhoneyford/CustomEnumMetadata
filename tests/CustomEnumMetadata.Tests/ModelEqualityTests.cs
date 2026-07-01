using static Dahonoss.CustomEnumMetadata.CustomEnumMetadataGenerator;

namespace Dahonoss.CustomEnumMetadata.Tests;

[TestClass]
public class ModelEqualityTests : GeneratorTestsBase
{
    [TestMethod]
    public void KnownTypes_Equals_ReturnsTrue()
    {
        _ = CreateDriver()
            .RunGeneratorsAndUpdateCompilation(CreateCompilation(), out var firstCompilation, out _, TestContext.CancellationToken);

        _ = CreateDriver()
            .RunGeneratorsAndUpdateCompilation(CreateCompilation(), out var secondCompilation, out _, TestContext.CancellationToken);

        var kt1 = new KnownTypes(firstCompilation);
        var kt2 = new KnownTypes(secondCompilation);

        Assert.AreEqual(kt1, kt2);
    }
}
