using Dahonoss.CustomEnumMetadata.Extensions;
using System.Globalization;

namespace Dahonoss.CustomEnumMetadata.Tests;

[TestClass]
public class MiscTests
{
    [TestMethod]
    [DataRow("en-GB", true)]
    [DataRow("Dave", false)]
    [DataRow(null, false)]
    public void CultureInfo_TryGetCultureInfo_ReturnsCorrectResult(string? cultureName, bool expectedResult)
    {
        var actualResult = CultureInfo.TryGetCultureInfo(cultureName, out var culture);

        Assert.AreEqual(expectedResult, actualResult);

        if (expectedResult)
            Assert.AreEqual(cultureName, culture?.Name);
    }

    [TestMethod]
    [DataRow("ABC", true)]
    [DataRow("_~@:3240{}_)!!y236(*Q£&$(&", true)]
    [DataRow("123424987", false)]
    [DataRow("", false)]
    public void String_HasOneOrMoreLetters_ReturnsCorrectResult(string input, bool expectedResult)
    {
        var actualResult = input.HasOneOrMoreLetters();

        Assert.AreEqual(expectedResult, actualResult);
    }

    [TestMethod]
    public void String_HasOneOrMoreLetters_WhenInputNull_Throws()
    {
        Assert.ThrowsExactly<ArgumentNullException>(() => ((string?)null).HasOneOrMoreLetters());
    }
}
