using Dahonoss.CustomEnumMetadata.Infrastructure;
using Microsoft.CodeAnalysis;
using System.Diagnostics.CodeAnalysis;
using static Dahonoss.CustomEnumMetadata.CustomEnumMetadataGenerator;

namespace Dahonoss.CustomEnumMetadata.Tests;

[TestClass]
public class MetadataProviderParserTests : GeneratorTestsBase
{
    private SyntaxNode GetSyntaxNodeFromSymbol(ISymbol symbol)
    {
        return symbol.DeclaringSyntaxReferences[0].GetSyntax(TestContext.CancellationToken);
    }

    [TestMethod]
    public void TryParse_WithNonAttributeType_ReturnsFalse()
    {
        var syntaxTree = CreateSyntaxTree("""
            public class MyDescription
            {
                public string Description { get; set; }
            }
            """);
        Compilation compilation = CreateCompilation(syntaxTree);

        var driver = CreateDriver()
            .RunGeneratorsAndUpdateCompilation(compilation, out compilation, out _, TestContext.CancellationToken);

        var knownTypes = new KnownTypes(compilation);
        var type = compilation.GetTypeByMetadataName("MyDescription");

        Assert.IsNotNull(type);

        var result = MetadataProviderParser.TryParse(type, GetSyntaxNodeFromSymbol(type), knownTypes, out _);

        Assert.IsFalse(result);
    }

    [TestMethod]
    public void TryParse_WithAttributeTypeNotDecoratedWithCustomMetadataProviderAttribute_ReturnsFalse()
    {
        var syntaxTree = CreateSyntaxTree("""
            public class MyDescriptionAttribute : Attribute
            {
                public string Description { get; set; }
            }
            """);
        Compilation compilation = CreateCompilation(syntaxTree);

        var driver = CreateDriver()
            .RunGeneratorsAndUpdateCompilation(compilation, out compilation, out _, TestContext.CancellationToken);

        var knownTypes = new KnownTypes(compilation);
        var type = compilation.GetTypeByMetadataName("MyDescriptionAttribute");

        Assert.IsNotNull(type);

        var result = MetadataProviderParser.TryParse(type, GetSyntaxNodeFromSymbol(type), knownTypes, out _);

        Assert.IsFalse(result);
    }

    internal static IEnumerable<TestDataRow<(string FullTypeName, string Input, string? Description, Action<MetadataProvider, KnownTypes> Validator)>> GetParseTestData()
    {
        yield return Build("MyDescriptionAttribute", """
            public class MyDescriptionAttribute : System.Attribute
            {
                public string Description { get; set; }
            }
            """, "Basic Metadata Provider",
            (model, knownTypes) =>
            {
                ValidateCommonProperties(model, MetadataDataType.SystemString, knownTypes.SystemString,
                    MetadataDataType.SystemString, null, "MyDescriptionAttribute", "Description", null,
                    null, EnumMemberMetadataFlags.None, out _);
            });

        yield return Build("MyMetadataAttribute", """
            using Dahonoss.CustomEnumMetadata.Attributes;

            public class MyMetadataAttribute : System.Attribute
            {
                [MetadataValue<System.DateOnly>]
                public string SpecialDate { get; set; }
            }
            """, "Metadata Provider with Inbuilt Conversion",
            (model, knownTypes) =>
            {
                ValidateCommonProperties(model, MetadataDataType.SystemString, knownTypes.SystemString,
                    MetadataDataType.SystemDateOnly, knownTypes.SystemDateOnly, "MyMetadataAttribute",
                    "SpecialDate", null, System.Globalization.CultureInfo.CurrentCulture.Name,
                    EnumMemberMetadataFlags.HasConversion, out _);
            });

        yield return Build("MyMetadataAttribute", """
            using Dahonoss.CustomEnumMetadata.Attributes;

            public class MyMetadataAttribute : System.Attribute
            {
                [MetadataValue<System.DateOnly>(CultureName = "de-DE")]
                public string SpecialDate { get; set; }
            }
            """, "Metadata Provider with Inbuilt Conversion and Explicit Culture Name",
            (model, knownTypes) =>
            {
                ValidateCommonProperties(model, MetadataDataType.SystemString, knownTypes.SystemString,
                    MetadataDataType.SystemDateOnly, knownTypes.SystemDateOnly, "MyMetadataAttribute",
                    "SpecialDate", null, "de-DE", EnumMemberMetadataFlags.HasConversion, out _);
            });

        yield return Build("MyMetadataAttribute", """
            using Dahonoss.CustomEnumMetadata.Attributes;

            public class MyMetadataAttribute : System.Attribute
            {
                [MetadataValue<System.DateOnly>(RuntimeOnlyConversion = true)]
                public string SpecialDate { get; set; }
            }
            """, "Metadata Provider with Runtime Conversion",
            (model, knownTypes) =>
            {
                ValidateCommonProperties(model, MetadataDataType.SystemString, knownTypes.SystemString,
                    MetadataDataType.SystemIParsable, knownTypes.SystemDateOnly, "MyMetadataAttribute",
                    "SpecialDate", null, null, EnumMemberMetadataFlags.HasConversion, out _);
            });

        yield return Build("MyMetadataAttribute", """
            using Dahonoss.CustomEnumMetadata.Attributes;

            public class MyMetadataAttribute : System.Attribute
            {
                [MetadataValue<System.DateOnly>(RuntimeOnlyConversion = true, CultureName = "de-DE")]
                public string SpecialDate { get; set; }
            }
            """, "Metadata Provider with Runtime Conversion and Explicit Culture Name",
            (model, knownTypes) =>
            {
                ValidateCommonProperties(model, MetadataDataType.SystemString, knownTypes.SystemString,
                    MetadataDataType.SystemIParsable, knownTypes.SystemDateOnly, "MyMetadataAttribute",
                    "SpecialDate", null, "de-DE", EnumMemberMetadataFlags.HasConversion, out _);
            });

        yield return Build("MyIdentityAttribute", """
            using Dahonoss.CustomEnumMetadata.Attributes;

            public class MyIdentityAttribute : System.Attribute
            {
                [AlternativeIdentifier]
                public string Id { get; set; }
            }
            """, "Metadata Provider with Single AltId",
            (model, knownTypes) =>
            {
                ValidateCommonProperties(model, MetadataDataType.SystemString, knownTypes.SystemString,
                    MetadataDataType.SystemString, null, "MyIdentityAttribute", "Id", "Ids", null,
                    EnumMemberMetadataFlags.IsAlternateId, out _);
            });

        yield return Build("MyIdentityAttribute", """
            using Dahonoss.CustomEnumMetadata.Attributes;

            public class MyIdentityAttribute : System.Attribute
            {
                [AlternativeIdentifier(ExplicitSingularOrPluralName = "Things")]
                public string Id { get; set; }
            }
            """, "Metadata Provider with Single AltId and Explicit Plural Name",
            (model, knownTypes) =>
            {
                ValidateCommonProperties(model, MetadataDataType.SystemString, knownTypes.SystemString,
                    MetadataDataType.SystemString, null, "MyIdentityAttribute", "Id", "Things", null,
                    EnumMemberMetadataFlags.IsAlternateId, out _);
            });

        yield return Build("MyIdentityAttribute", """
            using Dahonoss.CustomEnumMetadata.Attributes;

            public class MyIdentityAttribute : System.Attribute
            {
                [AlternativeIdentifier]
                public string[] Ids { get; set; }
            }
            """, "Metadata Provider with Multiple AltIds",
            (model, knownTypes) =>
            {
                ValidateCommonProperties(model, MetadataDataType.SystemString, knownTypes.SystemStringArray,
                    MetadataDataType.SystemString, null, "MyIdentityAttribute", "Ids", "Id",
                    null, EnumMemberMetadataFlags.IsAlternateId, out _);
            });

        yield return Build("MyIdentityAttribute", """
            using Dahonoss.CustomEnumMetadata.Attributes;

            public class MyIdentityAttribute : System.Attribute
            {
                [AlternativeIdentifier(ExplicitSingularOrPluralName = "Thing")]
                public string[] Ids { get; set; }
            }
            """, "Metadata Provider with Multiple AltIds and Explicit Singular Name",
            (model, knownTypes) =>
            {
                ValidateCommonProperties(model, MetadataDataType.SystemString, knownTypes.SystemStringArray,
                    MetadataDataType.SystemString, null, "MyIdentityAttribute", "Ids", "Thing",
                    null, EnumMemberMetadataFlags.IsAlternateId, out _);
            });

        static TestDataRow<(string, string, string?, Action<MetadataProvider, KnownTypes>)> Build(string fullTypeName, string input, string? description, Action<MetadataProvider, KnownTypes> validator)
        {
            return new((fullTypeName, input, description, validator))
            {
                DisplayName = description
            };
        }

        static void ValidateCommonProperties(MetadataProvider model,
            MetadataDataType expectedInputDataType, TypeName expectedInputTypeName,
            MetadataDataType expectedOutputDataType, TypeName? expectedOutputTypeName,
            string expectedProviderTypeName, string expectedValueName,
            string? expectedAlternateName, string? expectedCultureName,
            EnumMemberMetadataFlags expectedFlags,
            [NotNull] out MetadataProviderValue? firstValue)
        {
            Assert.AreEqual(expectedProviderTypeName, model.FullTypeName);
            Assert.AreEqual(1, model.Values.Count);
            firstValue = model.Values[0];
            Assert.AreEqual(expectedValueName, firstValue.Name);
            Assert.AreEqual(expectedAlternateName, firstValue.AlternateName);
            Assert.AreEqual(expectedInputTypeName, firstValue.InputTypeName);
            Assert.AreEqual(expectedInputDataType, firstValue.InputDataType);
            Assert.AreEqual(expectedOutputDataType, firstValue.OutputDataType);
            Assert.AreEqual(expectedOutputTypeName, firstValue.OverrideTypeName);
            Assert.AreEqual(expectedCultureName, firstValue.CultureName);
            Assert.AreEqual(expectedFlags, firstValue.Flags);
        }
    }

    [TestMethod]
    [DynamicData(nameof(GetParseTestData))]
    internal void Parse_ReturnsCorrectResult(string fullTypeName, string input, string description, Action<MetadataProvider, KnownTypes> validator)
    {
        var syntaxTree = CreateSyntaxTree(input);
        Compilation compilation = CreateCompilation(syntaxTree);

        var driver = CreateDriver()
            .RunGeneratorsAndUpdateCompilation(compilation, out compilation, out _, TestContext.CancellationToken);

        var knownTypes = new KnownTypes(compilation);
        var type = compilation.GetTypeByMetadataName(fullTypeName);

        Assert.IsNotNull(type);

        var result = MetadataProviderParser.Parse(type, GetSyntaxNodeFromSymbol(type), knownTypes);

        validator(result, knownTypes);
    }

    [TestMethod]
    internal void Equals_WithIdenticalMetadataProviders_ReturnsTrue()
    {
        var syntaxTree = CreateSyntaxTree("""
            public class MyDescriptionAttribute : Attribute
            {
                public string Description { get; set; }
            }
            """);
        Compilation compilation = CreateCompilation(syntaxTree);

        var driver = CreateDriver()
            .RunGeneratorsAndUpdateCompilation(compilation, out compilation, out _, TestContext.CancellationToken);

        var knownTypes = new KnownTypes(compilation);
        var type = compilation.GetTypeByMetadataName("MyDescriptionAttribute");

        Assert.IsNotNull(type);

        var firstResult = MetadataProviderParser.Parse(type, GetSyntaxNodeFromSymbol(type), knownTypes);
        var secondResult = MetadataProviderParser.Parse(type, GetSyntaxNodeFromSymbol(type), knownTypes);

        Assert.AreEqual(firstResult, secondResult);
    }

    [TestMethod]
    internal void Equals_WithDifferentMetadataProviders_ReturnsFalse()
    {
        var syntaxTree1 = CreateSyntaxTree("""
            public class MyDescriptionAttribute : Attribute
            {
                public string Description { get; set; }
            }
            """);
        var syntaxTree2 = CreateSyntaxTree("""
            public class MyIdentifierAttribute : Attribute
            {
                [Dahonoss.CustomEnumMetadata.Attributes.AlternativeIdentifier]
                public string Identifier { get; set; }
            }
            """);
        Compilation compilation = CreateCompilation(syntaxTree1, syntaxTree2);

        var driver = CreateDriver()
            .RunGeneratorsAndUpdateCompilation(compilation, out compilation, out _, TestContext.CancellationToken);

        var knownTypes = new KnownTypes(compilation);
        var type1 = compilation.GetTypeByMetadataName("MyDescriptionAttribute");
        var type2 = compilation.GetTypeByMetadataName("MyIdentifierAttribute");

        Assert.IsNotNull(type1);
        Assert.IsNotNull(type2);

        var firstResult = MetadataProviderParser.Parse(type1, GetSyntaxNodeFromSymbol(type1), knownTypes);
        var secondResult = MetadataProviderParser.Parse(type2, GetSyntaxNodeFromSymbol(type2), knownTypes);

        Assert.AreNotEqual(firstResult, secondResult);
    }
}
