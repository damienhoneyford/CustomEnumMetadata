#pragma warning disable CA1861 // Avoid constant arrays as arguments

using Dahonoss.CustomEnumMetadata.Attributes;

namespace Dahonoss.CustomEnumMetadata.Tests;

[TestClass]
public class MetadataMethodTests
{
    [CustomMetadataProvider]
    [AttributeUsage(AttributeTargets.Field)]
    internal sealed class ColorMetadataAttribute(params string[] shades) : Attribute
    {
        public string[] Shades { get; set; } = shades;
    }

    [HasCustomMetadata(IncludeStandardEnumMethods = false)]
    public enum Color
    {
        [ColorMetadata("Crimson", "Burgundy", "Scarlet")]
        Red,
        [ColorMetadata("Lime", "Mint")]
        Green,
        [ColorMetadata("Aqua", "Royal", "Sapphire", "Teal")]
        Blue,
        Black
    }

    [TestMethod]
    public void GetMetadataValue_ForDefinedValue_Returns_CorrectMetadataValue()
    {
        CollectionAssert.AreEqual(new[] { "Lime", "Mint" }, Color.Green.GetShades());
    }

    [TestMethod]
    public void GetMetadataValue_ForDefinedValueWithoutMetadata_Throws()
    {
        Assert.ThrowsExactly<InvalidOperationException>(() => Color.Black.GetShades());
    }

    [TestMethod]
    public void GetMetadataValue_ForUndefinedValue_Throws()
    {
        Assert.ThrowsExactly<InvalidOperationException>(() => ((Color)43).GetShades());
    }

    [TestMethod]
    public void GetMetadataValueOrDefault_ForDefinedValue_Returns_CorrectMetadataValue()
    {
        CollectionAssert.AreEqual(new[] { "Aqua", "Royal", "Sapphire", "Teal" }, Color.Blue.GetShades());
    }

    [TestMethod]
    public void GetMetadataValueOrDefault_ForDefinedValueWithoutMetadata_Returns_Default()
    {
        CollectionAssert.AreEqual(new[] { "Dark", "Knight" }, Color.Black.GetShadesOrDefault(["Dark", "Knight"]));
    }

    [TestMethod]
    public void GetMetadataValueOrDefault_ForUndefinedValue_Returns_Default()
    {
        CollectionAssert.AreEqual(new[] { "Life", "Universe", "Everything" }, ((Color)43).GetShadesOrDefault(["Life", "Universe", "Everything"]));
    }

    [TestMethod]
    public void TryGetMetadataValue_ForDefinedValue_Returns_TrueWithCorrectMetadataValue()
    {
        Assert.IsTrue(Color.Red.TryGetShades(out var shades));
        CollectionAssert.AreEqual(new[] { "Crimson", "Burgundy", "Scarlet" }, shades);
    }

    [TestMethod]
    public void TryGetMetadataValue_ForDefinedValueWithoutMetadata_Returns_False()
    {
        Assert.IsFalse(Color.Black.TryGetShades(out var _));
    }

    [TestMethod]
    public void TryGetMetadataValue_ForUndefinedValue_Returns_False()
    {
        Assert.IsFalse(((Color)43).TryGetShades(out var _));
    }
}
