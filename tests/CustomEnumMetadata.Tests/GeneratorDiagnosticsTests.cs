namespace Dahonoss.CustomEnumMetadata.Tests;

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

[TestClass]
public sealed class GeneratorDiagnosticsTests : GeneratorTestsBase
{
    private const string SimpleEnumWithNoCustomMetadata = """
        using Dahonoss.CustomEnumMetadata.Attributes;

        [HasCustomMetadata(IncludeStandardEnumMethods = false)]
        public enum TestEnum { AValue };
        """;

    [TestMethod]
    public void LanguageVersion13OrLower_RaisesError_CEM000()
    {
        var result = ExecuteGenerator(SimpleEnumWithNoCustomMetadata, LanguageVersion.CSharp13);

        Assert.IsTrue(result.Diagnostics.Any(static d => d.Severity == DiagnosticSeverity.Error && d.Id == "CEM000"));
        Assert.IsFalse(result.GeneratedTrees.Any(static t => t.FilePath == $"{BaseGeneratorOutputPath}\\TestEnum.g.cs"));
    }

    [TestMethod]
    public void LanguageVersion14OrHigher_DoesNotRaise_CEM000()
    {
        var result = ExecuteGenerator(SimpleEnumWithNoCustomMetadata, LanguageVersion.CSharp14);

        Assert.IsFalse(result.Diagnostics.Any(static d => d.Severity == DiagnosticSeverity.Error && d.Id == "CEM000"));
        Assert.IsTrue(result.GeneratedTrees.Any(static t => t.FilePath == $"{BaseGeneratorOutputPath}\\TestEnum.g.cs"));
    }

    [TestMethod]
    public void MultipleMetadataProviderPropertiesWithSameName_RaisesWarning_CEM001()
    {
        const string Code = """
            using Dahonoss.CustomEnumMetadata.Attributes;
            using System.ComponentModel;

            [CustomMetadataProvider]
            public class MyDescriptionAttribute(string description) : System.Attribute
            {
                public required string Description { get; set; } = description;
            }

            [HasCustomMetadata(ExplicitMetadataProviders = [typeof(DescriptionAttribute)], IncludeStandardEnumMethods = false)]
            public enum MyEnum
            {
                [Description("The First One")]
                [MyDescription("Lorien")]
                First,
                [Description("The Second One")]
                [MyDescription("Vorlon")]
                Second
            }
            """;

        var result = ExecuteGenerator(Code);

        Assert.IsTrue(result.Diagnostics.Any(static d => d.Severity == DiagnosticSeverity.Warning && d.Id == "CEM001"));
        Assert.IsTrue(result.GeneratedTrees.Any(static t => t.FilePath == $"{BaseGeneratorOutputPath}\\MyEnum.g.cs"));
    }

    [TestMethod]
    public void UniqueMetadataProviderProperties_DoesNotRaise_CEM001()
    {
        const string Code = """
            using Dahonoss.CustomEnumMetadata.Attributes;
            using System.ComponentModel;

            [CustomMetadataProvider]
            public class MyDescriptionAttribute(string altDescription) : System.Attribute
            {
                public required string AltDescription { get; set; } = altDescription;
            }

            [HasCustomMetadata(ExplicitMetadataProviders = [typeof(DescriptionAttribute)], IncludeStandardEnumMethods = false)]
            public enum MyEnum
            {
                [Description("The First One")]
                [MyDescription("Lorien")]
                First,
                [Description("The Second One")]
                [MyDescription("Vorlon")]
                Second
            }
            """;

        var result = ExecuteGenerator(Code);

        Assert.IsFalse(result.Diagnostics.Any(static d => d.Severity == DiagnosticSeverity.Warning && d.Id == "CEM001"));
        Assert.IsTrue(result.GeneratedTrees.Any(static t => t.FilePath == $"{BaseGeneratorOutputPath}\\MyEnum.g.cs"));
    }

    [TestMethod]
    public void CustomMetadataProviderWithUnmatchablePositionalArgs_RaisesWarning_CEM002()
    {
        const string Code = """
            using Dahonoss.CustomEnumMetadata.Attributes;

            [CustomMetadataProvider]
            public class MyDescriptionAttribute(string desc) : System.Attribute
            {
                public required string Description { get; set; } = desc;
            }

            [HasCustomMetadata(IncludeStandardEnumMethods = false)]
            public enum MyEnum
            {
                [MyDescription("The First One")]
                First
            }
            """;

        var result = ExecuteGenerator(Code);

        Assert.IsTrue(result.Diagnostics.Any(static d => d.Severity == DiagnosticSeverity.Warning && d.Id == "CEM002"));
        Assert.IsTrue(result.GeneratedTrees.Any(static t => t.FilePath == $"{BaseGeneratorOutputPath}\\MyEnum.g.cs"));
    }

    [TestMethod]
    public void CustomMetadataProviderWithMatchedNonArrayPositionalArg_DoesNotRaise_CEM002()
    {
        const string Code = """
            using Dahonoss.CustomEnumMetadata.Attributes;

            [CustomMetadataProvider]
            public class MyDescriptionAttribute(string description) : System.Attribute
            {
                public required string Description { get; set; } = desc;
            }

            [HasCustomMetadata(IncludeStandardEnumMethods = false)]
            public enum MyEnum
            {
                [MyDescription("The First One")]
                First
            }
            """;

        var result = ExecuteGenerator(Code);

        Assert.IsFalse(result.Diagnostics.Any(static d => d.Severity == DiagnosticSeverity.Warning && d.Id == "CEM002"));
        Assert.IsTrue(result.GeneratedTrees.Any(static t => t.FilePath == $"{BaseGeneratorOutputPath}\\MyEnum.g.cs"));
    }

    [TestMethod]
    public void CustomMetadataProviderWithMatchedArrayPositionalArg_DoesNotRaise_CEM002()
    {
        const string Code = """
            using Dahonoss.CustomEnumMetadata.Attributes;

            [CustomMetadataProvider]
            public class MyDescriptionAttribute(params string[] description) : System.Attribute
            {
                public required string[] Description { get; set; } = desc;
            }

            [HasCustomMetadata(IncludeStandardEnumMethods = false)]
            public enum MyEnum
            {
                [MyDescription("The First One")]
                First
            }
            """;

        var result = ExecuteGenerator(Code);

        Assert.IsFalse(result.Diagnostics.Any(static d => d.Severity == DiagnosticSeverity.Warning && d.Id == "CEM002"));
        Assert.IsTrue(result.GeneratedTrees.Any(static t => t.FilePath == $"{BaseGeneratorOutputPath}\\MyEnum.g.cs"));
    }

    [TestMethod]
    public void AlternateIdentifierWithWrongDataType_RaisesError_CEM003()
    {
        const string Code = """
            using Dahonoss.CustomEnumMetadata.Attributes;

            [CustomMetadataProvider]
            public class MyIdentifierAttribute : System.Attribute
            {
                [AlternativeIdentifier]
                public int Value { get; set; }
            }

            [HasCustomMetadata(IncludeStandardEnumMethods = false)]
            public enum MyEnum
            {
                [MyIdentifier(Value = 99)]
                First
            }
            """;

        var result = ExecuteGenerator(Code);

        Assert.IsTrue(result.Diagnostics.Any(static d => d.Severity == DiagnosticSeverity.Error && d.Id == "CEM003"));
        Assert.IsTrue(result.GeneratedTrees.Any(static t => t.FilePath == $"{BaseGeneratorOutputPath}\\MyEnum.g.cs"));
    }

    [TestMethod]
    public void AlternateIdentifierWithNonNullStringValue_DoesNotRaise_CEM003_Or_CEM004()
    {
        const string Code = """
            using Dahonoss.CustomEnumMetadata.Attributes;

            [CustomMetadataProvider]
            public class MyIdentifierAttribute : System.Attribute
            {
                [AlternativeIdentifier]
                public string Value { get; set; }
            }

            [HasCustomMetadata(IncludeStandardEnumMethods = false)]
            public enum MyEnum
            {
                [MyIdentifier(Value = "1st")]
                First
            }
            """;

        var result = ExecuteGenerator(Code);

        Assert.IsFalse(result.Diagnostics.Any(static d => d.Severity == DiagnosticSeverity.Error && (d.Id == "CEM003" || d.Id == "CEM004")));
        Assert.IsTrue(result.GeneratedTrees.Any(static t => t.FilePath == $"{BaseGeneratorOutputPath}\\MyEnum.g.cs"));
    }

    [TestMethod]
    public void AlternateIdentifierWithExistingValue_RaisesError_CEM005()
    {
        const string Code = """
            using Dahonoss.CustomEnumMetadata.Attributes;

            [CustomMetadataProvider]
            public class MyIdentifierAttribute : System.Attribute
            {
                [AlternativeIdentifier]
                public string Value { get; set; }
            }

            [HasCustomMetadata(IncludeStandardEnumMethods = false)]
            public enum MyEnum
            {
                [MyIdentifier(Value = "1st")]
                First,
                [MyIdentifier(Value = "1st")]
                Second
            }
            """;

        var result = ExecuteGenerator(Code);

        Assert.IsTrue(result.Diagnostics.Any(static d => d.Severity == DiagnosticSeverity.Error && d.Id == "CEM005"));
        Assert.IsTrue(result.GeneratedTrees.Any(static t => t.FilePath == $"{BaseGeneratorOutputPath}\\MyEnum.g.cs"));
    }

    [TestMethod]
    public void AlternateIdentifierWithUniqueValue_DoesNotRaise_CEM005()
    {
        const string Code = """
            using Dahonoss.CustomEnumMetadata.Attributes;

            [CustomMetadataProvider]
            public class MyIdentifierAttribute : System.Attribute
            {
                [AlternativeIdentifier]
                public string Value { get; set; }
            }

            [HasCustomMetadata(IncludeStandardEnumMethods = false)]
            public enum MyEnum
            {
                [MyIdentifier(Value = "1st")]
                First,
                [MyIdentifier(Value = "2st")]
                Second
            }
            """;

        var result = ExecuteGenerator(Code);

        Assert.IsFalse(result.Diagnostics.Any(static d => d.Severity == DiagnosticSeverity.Error && d.Id == "CEM005"));
        Assert.IsTrue(result.GeneratedTrees.Any(static t => t.FilePath == $"{BaseGeneratorOutputPath}\\MyEnum.g.cs"));
    }

    [TestMethod]
    public void ExplicitMetadataProviderWhenNotAttributeClass_RaisesError_CEM006()
    {
        const string Code = """
            using Dahonoss.CustomEnumMetadata.Attributes;

            [HasCustomMetadata(ExplicitMetadataProviders = [typeof(System.DateTime)], IncludeStandardEnumMethods = false)]
            public enum MyEnum
            {
                First
            }
            """;

        var result = ExecuteGenerator(Code);

        Assert.IsTrue(result.Diagnostics.Any(static d => d.Severity == DiagnosticSeverity.Error && d.Id == "CEM006"));
        Assert.IsTrue(result.GeneratedTrees.Any(static t => t.FilePath == $"{BaseGeneratorOutputPath}\\MyEnum.g.cs"));
    }

    [TestMethod]
    public void ExplicitMetadataProviderWhenIsAttributeClass_DoesNotRaise_CEM006()
    {
        const string Code = """
            using Dahonoss.CustomEnumMetadata.Attributes;

            [HasCustomMetadata(ExplicitMetadataProviders = [typeof(System.ComponentModel.DescriptionAttribute)], IncludeStandardEnumMethods = false)]
            public enum MyEnum
            {
                First
            }
            """;

        var result = ExecuteGenerator(Code);

        Assert.IsFalse(result.Diagnostics.Any(static d => d.Severity == DiagnosticSeverity.Error && d.Id == "CEM006"));
        Assert.IsTrue(result.GeneratedTrees.Any(static t => t.FilePath == $"{BaseGeneratorOutputPath}\\MyEnum.g.cs"));
    }

    [TestMethod]
    public void MetadataConversionWhenValueIsNotStringBased_RaisesError_CEM007()
    {
        const string Code = """
            using Dahonoss.CustomEnumMetadata.Attributes;

            [CustomMetadataProvider]
            public class MyMetadataAttribute : System.Attribute
            {
                [MetadataValue(Type = typeof(System.DateTime))]
                public long AssociatedValue { get; set; }
            }

            [HasCustomMetadata(IncludeStandardEnumMethods = false)]
            public enum BigEvents
            {
                [MyMetadata(AssociatedValue = 639337536000000000L)]
                Christmas
            }
            """;

        var result = ExecuteGenerator(Code);

        Assert.IsTrue(result.Diagnostics.Any(static d => d.Severity == DiagnosticSeverity.Error && d.Id == "CEM007"));
        Assert.IsTrue(result.GeneratedTrees.Any(static t => t.FilePath == $"{BaseGeneratorOutputPath}\\BigEvents.g.cs"));
    }

    [TestMethod]
    public void MetadataConversionWhenValueIsNotIParsable_RaisesError_CEM008()
    {
        const string Code = """
            using Dahonoss.CustomEnumMetadata.Attributes;
            
            [CustomMetadataProvider]
            public class LocationReferenceAttribute : System.Attribute
            {
                [MetadataValue(Type = typeof(System.Uri))]
                public string? Location { get; set; }
            }
            
            [HasCustomMetadata(IncludeStandardEnumMethods = false)]
            public enum GoodPlaces
            {
                [LocationReference(Location = "https://github.com/")]
                Github
            }
            """;

        var result = ExecuteGenerator(Code);

        Assert.IsTrue(result.Diagnostics.Any(static d => d.Severity == DiagnosticSeverity.Error && d.Id == "CEM008"));
        Assert.IsTrue(result.GeneratedTrees.Any(static t => t.FilePath == $"{BaseGeneratorOutputPath}\\GoodPlaces.g.cs"));
    }

    [TestMethod]
    [DataRow("System.DateOnly", "Date", "12/25/2026", "en-GB")]
    [DataRow("System.DateTime", "DateTime", "31/02/2026 19:17", "en-GB")]
    [DataRow("System.DateTimeOffset", "DateTimeOffset", "26/04/2026 19:17+99:99", "en-GB")]
    [DataRow("decimal", "Number", "999.999.999,999999", "en-GB")]
    [DataRow("System.Guid", "Id", "7FB482281BCD468C9143A37E2E7E9xC0", "")]
    [DataRow("System.Half", "Value", "999.999.999,999999", "en-GB")]
    [DataRow("System.Net.IPAddress", "Address", "292.556.123.7", "")]
    [DataRow("sbyte", "Value", "999", "")]
    [DataRow("System.TimeOnly", "Time", "29:99:13", "")]
    [DataRow("System.TimeSpan", "Time", "1.29", "en-GB")]
    [DataRow("ushort", "Value", "-4", "")]
    [DataRow("uint", "Value", "-42", "")]
    [DataRow("ulong", "Value", "999,999,999,999,999", "en-GB")]
    public void MetadataConversionWhenValueCannotBeParsed_RaisesError_CEM009(string dataType, string metadataName, string metadataValue, string cultureName)
    {
        string Code = $$"""
            using Dahonoss.CustomEnumMetadata.Attributes;

            [CustomMetadataProvider]
            public class MyMetadataAttribute : System.Attribute
            {
                [MetadataValue(Type = typeof({{dataType}}))]
                public string {{metadataName}} { get; set; }
            }

            [HasCustomMetadata(IncludeStandardEnumMethods = false)]
            public enum MyEnum
            {
                [MyMetadata({{metadataName}} = "{{metadataValue}}", CultureName = "{{cultureName}}")]
                First
            }
            """;

        var result = ExecuteGenerator(Code);

        Assert.IsTrue(result.Diagnostics.Any(static d => d.Severity == DiagnosticSeverity.Error && d.Id == "CEM009"));
        Assert.IsTrue(result.GeneratedTrees.Any(static t => t.FilePath == $"{BaseGeneratorOutputPath}\\MyEnum.g.cs"));
    }

    [TestMethod]
    public void CustomMetadataProviderMarkedAsExplicitMetadataProvider_RaisesError_CEM010()
    {
        const string Code = """
            using Dahonoss.CustomEnumMetadata.Attributes;
            using System;

            [AttributeUsage(AttributeTargets.Field, AllowMultiple = false)]
            [CustomMetadataProvider]
            public class MyMetadataAttribute : Attribute
            {
                public string? Description { get; set; }
            }

            [HasCustomMetadata(ExplicitMetadataProviders = [typeof(MyMetadataAttribute)], IncludeStandardEnumMethods = false)]
            public enum MyEnum
            {
                [MyMetadata(Description = "The First One")]
                First
            }
            """;

        var result = ExecuteGenerator(Code);

        Assert.IsTrue(result.Diagnostics.Any(static d => d.Severity == DiagnosticSeverity.Warning && d.Id == "CEM010"));
        Assert.IsTrue(result.GeneratedTrees.Any(static t => t.FilePath == $"{BaseGeneratorOutputPath}\\MyEnum.g.cs"));
    }

    [TestMethod]
    public void CustomMetadataProviderNotMarkedAsExplicitMetadataProvider_DoesNotRaise_CEM010()
    {
        const string Code = """
            using Dahonoss.CustomEnumMetadata.Attributes;
            using System;

            [AttributeUsage(AttributeTargets.Field, AllowMultiple = false)]
            [CustomMetadataProvider]
            public class MyMetadataAttribute : Attribute
            {
                public string? Description { get; set; }
            }

            [HasCustomMetadata(IncludeStandardEnumMethods = false)]
            public enum MyEnum
            {
                [MyMetadata(Description = "The First One")]
                First
            }
            """;

        var result = ExecuteGenerator(Code);

        Assert.IsFalse(result.Diagnostics.Any(static d => d.Severity == DiagnosticSeverity.Warning && d.Id == "CEM010"));
        Assert.IsTrue(result.GeneratedTrees.Any(static t => t.FilePath == $"{BaseGeneratorOutputPath}\\MyEnum.g.cs"));
    }

    [TestMethod]
    [DataRow("private")]
    [DataRow("protected")]
    [DataRow("protected internal")]
    public void CustomMetadataProviderWithInvalidAccessibility_RaisesError_CEM011(string accessibility)
    {
        string Code = $$"""
            using Dahonoss.CustomEnumMetadata.Attributes;
            using System;

            [AttributeUsage(AttributeTargets.Field, AllowMultiple = false)]
            [CustomMetadataProvider]
            public class MyMetadataAttribute : Attribute
            {
                public string? Description { get; set; }
            }

            [HasCustomMetadata(IncludeStandardEnumMethods = false)]
            {{accessibility}} enum MyEnum
            {
                [MyMetadata(Description = "The First One")]
                First
            }
            """;

        var result = ExecuteGenerator(Code);

        Assert.IsTrue(result.Diagnostics.Any(static d => d.Severity == DiagnosticSeverity.Error && d.Id == "CEM011"));
        Assert.IsFalse(result.GeneratedTrees.Any(static t => t.FilePath == $"{BaseGeneratorOutputPath}\\MyEnum.g.cs"));
    }

    [TestMethod]
    [DataRow("public")]
    [DataRow("internal")]
    public void CustomMetadataProviderWithValidAccessibility_DoesNotRaise_CEM011(string accessibility)
    {
        string Code = $$"""
            using Dahonoss.CustomEnumMetadata.Attributes;
            using System;

            [AttributeUsage(AttributeTargets.Field, AllowMultiple = false)]
            [CustomMetadataProvider]
            public class MyMetadataAttribute : Attribute
            {
                public string? Description { get; set; }
            }

            [HasCustomMetadata(IncludeStandardEnumMethods = false)]
            {{accessibility}} enum MyEnum
            {
                [MyMetadata(Description = "The First One")]
                First
            }
            """;

        var result = ExecuteGenerator(Code);

        Assert.IsFalse(result.Diagnostics.Any(static d => d.Severity == DiagnosticSeverity.Error && d.Id == "CEM011"));
        Assert.IsTrue(result.GeneratedTrees.Any(static t => t.FilePath == $"{BaseGeneratorOutputPath}\\MyEnum.g.cs"));
    }
}
