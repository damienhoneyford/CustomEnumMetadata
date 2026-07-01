using Dahonoss.CustomEnumMetadata.Attributes;

namespace Dahonoss.CustomEnumMetadata.Tests;

[TestClass]
public class StandardEnumMethodTests
{
    [HasCustomMetadata]
    public enum MyEnum
    {
        First, Second, Third, Fourth, Fifth
    }

    // Only need test the methods we've re-implemented

    [TestMethod]
    public void GetNames_ReturnsCorrectValues()
    {
        CollectionAssert.AreEqual(Enum.GetNames<MyEnum>(), MyEnum.GetNames());
    }

    [TestMethod]
    public void GetValues_ReturnsCorrectValues()
    {
        CollectionAssert.AreEqual(Enum.GetValues<MyEnum>(), MyEnum.GetValues());
    }

    [TestMethod]
    public void IsDefined_ForDefinedValue_ReturnsCorrectValue()
    {
        Assert.AreEqual(Enum.IsDefined(MyEnum.Fifth), MyEnum.Fifth.IsDefined());
    }

    [TestMethod]
    public void IsDefined_ForUndefinedValue_ReturnsCorrectValue()
    {
        Assert.AreEqual(Enum.IsDefined((MyEnum)6), ((MyEnum)6).IsDefined());
    }

    [TestMethod]
    public void GetName_ForDefinedValue_ReturnsCorrectValue()
    {
        Assert.AreEqual(Enum.GetName(MyEnum.Third), MyEnum.Third.GetName());
    }

    [TestMethod]
    public void GetName_ForUndefinedValue_ReturnsCorrectValue()
    {
        Assert.AreEqual(Enum.GetName((MyEnum)9), ((MyEnum)9).GetName());
    }
}
