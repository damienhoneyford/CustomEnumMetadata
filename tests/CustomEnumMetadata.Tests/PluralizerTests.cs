using Dahonoss.CustomEnumMetadata.Infrastructure;

namespace Dahonoss.CustomEnumMetadata.Tests;

[TestClass]
public class PluralizerTests
{
    [TestMethod]
    [DataRow("Name", "Names")]
    [DataRow("Life", "Lives")]
    [DataRow("Leaf", "Leaves")]
    [DataRow("Child", "Children")]
    [DataRow("Index", "Indexes")]
    [DataRow("Sheep", "Sheep")]
    [DataRow("Story", "Stories")]
    [DataRow("Tornado", "Tornadoes")]
    [DataRow("Push", "Pushes")]
    [DataRow("Church", "Churches")]
    public void Pluralize_ResultsCorrectResult(string singular, string plural)
    {
        Assert.AreEqual(plural, Pluralizer.Pluralize(singular));
    }

    [TestMethod]
    [DataRow("Names", "Name")]
    [DataRow("Lives", "Life")]
    [DataRow("Leaves", "Leaf")]
    [DataRow("Children", "Child")]
    [DataRow("Indexes", "Index")]
    [DataRow("Sheep", "Sheep")]
    [DataRow("Stories", "Story")]
    [DataRow("Tornadoes", "Tornado")]
    [DataRow("Pushes", "Push")]
    [DataRow("Churches", "Church")]
    public void Singularize_ReturnsCorrectResult(string plural, string singular)
    {
        Assert.IsTrue(Pluralizer.TrySingularize(plural, out var result));
        Assert.AreEqual(singular, result);
    }

    [TestMethod]
    [DataRow("TableName", "TableNames")]
    [DataRow("UserLife", "UserLives")]
    [DataRow("BTreeLeaf", "BTreeLeaves")]
    [DataRow("SelectedChild", "SelectedChildren")]
    [DataRow("ActiveRadio", "ActiveRadios")]
    [DataRow("HTMLCollection", "HTMLCollections")]
    [DataRow("NewPDFFile", "NewPDFFiles")]
    [DataRow("ChosenDB", "ChosenDBs")]
    public void PluralizePascalCaseIdentifier_ReturnsCorrectResult(string pascalCaseIdentifier, string expectedIdentifier)
    {
        Assert.AreEqual(expectedIdentifier, Pluralizer.PluralizePascalCaseIdentifier(pascalCaseIdentifier));
    }

    [TestMethod]
    [DataRow("TableNames", "TableName")]
    [DataRow("UserLives", "UserLife")]
    [DataRow("BTreeLeaves", "BTreeLeaf")]
    [DataRow("SelectedChildren", "SelectedChild")]
    [DataRow("ActiveRadios", "ActiveRadio")]
    [DataRow("HTMLCollections", "HTMLCollection")]
    [DataRow("NewPDFFiles", "NewPDFFile")]
    [DataRow("ChosenDBs", "ChosenDB")]
    public void SingularizePascalCaseIdentifier_ReturnsCorrectResult(string plural, string singular)
    {
        Assert.IsTrue(Pluralizer.TrySingularizePascalCaseIdentifier(plural, out var result));
        Assert.AreEqual(singular, result);
    }
}
