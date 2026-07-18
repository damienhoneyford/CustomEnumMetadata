using Dahonoss.CustomEnumMetadata.Extensions;
using Dahonoss.CustomEnumMetadata.Infrastructure;
using System.CodeDom.Compiler;
using System.Runtime.CompilerServices;

namespace Dahonoss.CustomEnumMetadata.Tests;

[TestClass]
public class IndentedTextWriterExtensionsTests : IDisposable
{
    private readonly StringWriter _writer;
    private readonly IndentedTextWriter _codeWriter;

    public IndentedTextWriterExtensionsTests()
    {
        _writer = new StringWriter();
        _codeWriter = new IndentedTextWriter(_writer);
    }

    public void Dispose()
    {
        _codeWriter.Dispose();
        _writer.Dispose();
    }

    public string GetContent() => _writer.ToString();

    [TestMethod]
    [DataRow(false, false)]
    [DataRow(true, false)]
    [DataRow(false, true)]
    [DataRow(true, true)]
    public void WriteBlock_WritesCorrectContent(bool includeTrailingSemicolon, bool includeEndingNewLine)
    {
        using (_codeWriter.WriteBlock(includeTrailingSemicolon, includeEndingNewLine))
        {
            _codeWriter.WriteLine("// Test");
        }

        Assert.AreEqual(0, _codeWriter.Indent);
        Assert.AreEqual($$"""
            {
                // Test
            }{{GetExpectedTail()}}
            """, GetContent());

        string GetExpectedTail() => includeTrailingSemicolon switch
        {
            false when includeEndingNewLine => "\r\n",
            false => "",
            true when includeEndingNewLine => ";\r\n",
            true => ";"
        };
    }

    [TestMethod]
    [DataRow(false, false)]
    [DataRow(true, false)]
    [DataRow(false, true)]
    [DataRow(true, true)]
    public void WriteBlock_WithExplicitBlockSymbols_WritesCorrectContent(bool includeTrailingSemicolon, bool includeEndingNewLine)
    {
        _codeWriter.WriteLine("var test =");
        using (_codeWriter.WriteBlock('[', ']', includeTrailingSemicolon, includeEndingNewLine))
        {
            _codeWriter.WriteLine("\"Test\"");
        }

        Assert.AreEqual(0, _codeWriter.Indent);
        Assert.AreEqual($$"""
            var test =
            [
                "Test"
            ]{{GetExpectedTail()}}
            """, GetContent());

        string GetExpectedTail() => includeTrailingSemicolon switch
        {
            false when includeEndingNewLine => "\r\n",
            false => "",
            true when includeEndingNewLine => ";\r\n",
            true => ";"
        };
    }

    [TestMethod]
    public void IndentBlock_IncreasesIndentByOneAndDecreasesByOneOnDispose()
    {
        using (_codeWriter.IndentBlock())
        {
            Assert.AreEqual(1, _codeWriter.Indent);

            _codeWriter.Indent++;
        }
        Assert.AreEqual(1, _codeWriter.Indent);

        Assert.AreEqual("", GetContent());
    }

    [TestMethod]
    [DataRow(new[] { "SingleLine" }, "SingleLine\r\n")]
    [DataRow(new[] { "Multi", "Line" }, "Multi\r\n    Line\r\n")]
    public void WriteLines_WritesFirstAtCurrentIndentAndSubsequentAtNextIndent(string[] lines, string expected)
    {
        _codeWriter.WriteLines(lines);

        Assert.AreEqual(0, _codeWriter.Indent);
        Assert.AreEqual(expected, GetContent());
    }

    [TestMethod]
    public void WriteEmptyLine_WritesEmptyLine()
    {
        using (_codeWriter.IndentBlock())
        {
            _codeWriter.WriteLine("First");
            _codeWriter.WriteEmptyLine();
            _codeWriter.WriteLine("Second");
        }
        Assert.AreEqual("    First\r\n\r\n    Second\r\n", GetContent());
    }

    [TestMethod]
    public void WriteAsByte_WritesCorrectValue()
    {
        _codeWriter.WriteAsByte(59);

        Assert.AreEqual("(byte)59", GetContent());
    }

    [TestMethod]
    public void WriteAsBool_WritesCorrectValue()
    {
        _codeWriter.WriteAsBool(true);

        Assert.AreEqual("true", GetContent());
    }

    [TestMethod]
    public void WriteAsChar_WritesCorrectValue()
    {
        _codeWriter.WriteAsChar('S');

        Assert.AreEqual("'S'", GetContent());
    }

    [TestMethod]
    public void WriteAsString_WritesCorrectValue()
    {
        _codeWriter.WriteAsString("Testing");

        Assert.AreEqual("\"Testing\"", GetContent());
    }

    [TestMethod]
    public void WriteAsDouble_WritesCorrectValue()
    {
        _codeWriter.WriteAsDouble(472.441);

        Assert.AreEqual("472.441D", GetContent());
    }

    [TestMethod]
    public void WriteAsInt16_WritesCorrectValue()
    {
        _codeWriter.WriteAsInt16(9971);

        Assert.AreEqual("(short)9971", GetContent());
    }

    [TestMethod]
    public void WriteAsInt32_WritesCorrectValue()
    {
        _codeWriter.WriteAsInt32(1279531);

        Assert.AreEqual("1279531", GetContent());
    }

    [TestMethod]
    public void WriteAsInt64_WritesCorrectValue()
    {
        _codeWriter.WriteAsInt64(8374426593);

        Assert.AreEqual("8374426593L", GetContent());
    }

    [TestMethod]
    public void WriteAsSByte_WritesCorrectValue()
    {
        _codeWriter.WriteAsSByte(59);

        Assert.AreEqual("(sbyte)59", GetContent());
    }

    [TestMethod]
    public void WriteAsUInt16_WritesCorrectValue()
    {
        _codeWriter.WriteAsUInt16(9971);

        Assert.AreEqual("(ushort)9971", GetContent());
    }

    [TestMethod]
    public void WriteAsUInt32_WritesCorrectValue()
    {
        _codeWriter.WriteAsUInt32(1279531);

        Assert.AreEqual("1279531U", GetContent());
    }

    [TestMethod]
    public void WriteAsUInt64_WritesCorrectValue()
    {
        _codeWriter.WriteAsUInt64(8374426593);

        Assert.AreEqual("8374426593UL", GetContent());
    }

    [TestMethod]
    public void WriteNull_WritesCorrectValue()
    {
        _codeWriter.WriteNull();

        Assert.AreEqual("null", GetContent());
    }

    [TestMethod]
    [DataRow("System", null, "using System;", DisplayName = "Single-part Namespace")]
    [DataRow("System.Collections.Generic", null, "using System.Collections.Generic;", DisplayName = "Multi-part Namespace")]
    [DataRow("System.Collections", "NonGenericCollections", "using NonGenericCollections = System.Collections;", DisplayName = "Multi-part Namespace with Alias")]
    public void ImportNamespaces_WritesCorrectValue(string namespaceName, string? alias, string expected)
    {
        _codeWriter.ImportNamespace(namespaceName, alias);

        Assert.AreEqual(expected + "\r\n", GetContent());
    }

    [TestMethod]
    public void WriteNamespaceStatement_WritesCorrectValue()
    {
        _codeWriter.WriteNamespaceStatement("Dahonoss.CustomEnumMetadata");

        Assert.AreEqual("namespace Dahonoss.CustomEnumMetadata;\r\n", GetContent());
    }

    [TestMethod]
    [DataRow("System.DateTime", null, "System.DateTime", DisplayName = "No in-scope Namespaces")]
    [DataRow("System.DateTime", "System", "DateTime", DisplayName = "System Namespace in-scope")]
    public void SetGlobalNamespaces_AllowsMinimalTypeNamesToBeWritten(string typeNameString, string? namespaceName, string expected)
    {
        var typeNameParts = typeNameString.Split('.');

        if (namespaceName is not null)
            _codeWriter.SetGlobalNamespaces([namespaceName]);

        _codeWriter.WriteTypeName(TypeName.CreateSimple(typeNameParts[0], typeNameParts[1], Microsoft.CodeAnalysis.TypeKind.Struct, Microsoft.CodeAnalysis.SpecialType.None));

        Assert.AreEqual(expected, GetContent());
    }

    public sealed class TypeNameTestData
    {
        internal TypeNameTestData(TypeName typeName, string? expected)
        {
            TypeName = typeName;
            Expected = expected;
            InScopeNamespaces = [];
        }

        internal TypeName TypeName { get; }

        internal string Expected
        {
            get => field ?? TypeName.ToString();
        }

        internal string? Format { get; init; }

        internal IReadOnlyCollection<string> InScopeNamespaces { get; init; }

        internal void Deconstruct(out TypeName typeName, out string expected)
        {
            typeName = TypeName;
            expected = Expected;
        }
    }

    private static IEnumerable<TestDataRow<TypeNameTestData>> GetTypeNamesForNameQualificationTests()
    {
        var compilation = Microsoft.CodeAnalysis.CSharp.CSharpCompilation.Create("Test", references: Basic.Reference.Assemblies.Net100.References.All);
        var stringTypeName = TypeName.Parse(compilation.GetSpecialType(Microsoft.CodeAnalysis.SpecialType.System_String));
        var intTypeName = TypeName.Parse(compilation.GetSpecialType(Microsoft.CodeAnalysis.SpecialType.System_Int32));
        var dateTimeTypeName = TypeName.Parse(compilation.GetSpecialType(Microsoft.CodeAnalysis.SpecialType.System_DateTime));

        yield return Build(stringTypeName, "string");

        yield return Build(intTypeName.MakeNullable(true), "int?");

        yield return Build(dateTimeTypeName, "DateTime");

        yield return Build(TypeName
            .Parse(compilation.GetSpecialType(Microsoft.CodeAnalysis.SpecialType.System_Collections_Generic_IEnumerable_T))
            .MakeGenericTypeName(dateTimeTypeName), "System.Collections.Generic.IEnumerable<DateTime>");

        yield return Build(TypeName
            .Parse(compilation.GetTypeByMetadataName("System.Action`2")!)
            .MakeGenericTypeName(stringTypeName, dateTimeTypeName), "Action<string, DateTime>");

        static TestDataRow<TypeNameTestData> Build(TypeName typeName, string? expected) => new(new(typeName, expected))
        {
            DisplayName = typeName.ToString()
        };
    }

    [TestMethod]
    [DynamicData(nameof(GetTypeNamesForNameQualificationTests))]
    public void WriteTypeName_WithNoNamespacesInScope_WritesCorrectValue(TypeNameTestData data)
    {
        var typeName = data.TypeName;

        _codeWriter.WriteTypeName(typeName);

        Assert.AreEqual(typeName.ToString(), GetContent());
    }

    [TestMethod]
    [DynamicData(nameof(GetTypeNamesForNameQualificationTests))]
    public void WriteTypeName_WithNamespacesInScope_WritesCorrectValue(TypeNameTestData data)
    {
        var (typeName, expected) = data;

        _codeWriter.SetGlobalNamespaces(["System"]);
        _codeWriter.WriteTypeName(typeName);

        Assert.AreEqual(expected, GetContent());
    }

    private static IEnumerable<TestDataRow<TypeNameTestData>> GetTypeNamesForTypeNameFormattingTests()
    {
        const string SystemNamespace = nameof(System);

        var compilation = Microsoft.CodeAnalysis.CSharp.CSharpCompilation.Create("Test", references: Basic.Reference.Assemblies.Net100.References.All);
        var stringTypeName = TypeName.Parse(compilation.GetSpecialType(Microsoft.CodeAnalysis.SpecialType.System_String), false);
        var intTypeName = TypeName.Parse(compilation.GetSpecialType(Microsoft.CodeAnalysis.SpecialType.System_Int32), false);
        var dateTimeTypeName = TypeName.Parse(compilation.GetSpecialType(Microsoft.CodeAnalysis.SpecialType.System_DateTime), false);

        yield return Build(stringTypeName, "string", "f");
        yield return Build(stringTypeName, "string", "F");
        yield return Build(stringTypeName, "string", "t");
        yield return Build(stringTypeName, "string", "T");
        yield return Build(stringTypeName, "string", "m");
        yield return Build(stringTypeName, "string", "M");

        yield return Build(dateTimeTypeName, "System", "n", SystemNamespace);
        yield return Build(dateTimeTypeName, "global::System", "N", SystemNamespace);
        yield return Build(dateTimeTypeName, "System.DateTime", "f", SystemNamespace);
        yield return Build(dateTimeTypeName, "global::System.DateTime", "F", SystemNamespace);
        yield return Build(dateTimeTypeName, "DateTime", "t", "Sytem");
        yield return Build(dateTimeTypeName, "DateTime", "T", SystemNamespace);
        yield return Build(dateTimeTypeName, "DateTime", "m", SystemNamespace);
        yield return Build(dateTimeTypeName, "DateTime", "M", SystemNamespace);

        var ienumerableOfDateTimeTypeName = TypeName
            .Parse(compilation.GetSpecialType(Microsoft.CodeAnalysis.SpecialType.System_Collections_Generic_IEnumerable_T), false)
            .MakeGenericTypeName(dateTimeTypeName);

        yield return Build(ienumerableOfDateTimeTypeName, "System.Collections.Generic", "n", SystemNamespace);
        yield return Build(ienumerableOfDateTimeTypeName, "global::System.Collections.Generic", "N", SystemNamespace);
        yield return Build(ienumerableOfDateTimeTypeName, "System.Collections.Generic.IEnumerable<System.DateTime>", "f", SystemNamespace);
        yield return Build(ienumerableOfDateTimeTypeName, "global::System.Collections.Generic.IEnumerable<global::System.DateTime>", "F", SystemNamespace);
        yield return Build(ienumerableOfDateTimeTypeName, "IEnumerable<System.DateTime>", "t", SystemNamespace);
        yield return Build(ienumerableOfDateTimeTypeName, "IEnumerable<global::System.DateTime>", "T", SystemNamespace);
        yield return Build(ienumerableOfDateTimeTypeName, "System.Collections.Generic.IEnumerable<DateTime>", "m", SystemNamespace);
        yield return Build(ienumerableOfDateTimeTypeName, "global::System.Collections.Generic.IEnumerable<DateTime>", "M", SystemNamespace);

        static TestDataRow<TypeNameTestData> Build(TypeName typeName, string? expected, string format, params IReadOnlyCollection<string> inScopeNamespaces) =>
            new(new(typeName, expected) { Format = format, InScopeNamespaces = inScopeNamespaces })
            {
                DisplayName = $"{typeName} with Format '{format}'",
            };
    }

    [TestMethod]
    [DynamicData(nameof(GetTypeNamesForTypeNameFormattingTests))]
    public void WriteTypeName_WithFormatSpecifier_WritesCorrectValue(TypeNameTestData data)
    {
        var (typeName, expected) = data;

        if (data.InScopeNamespaces.Count > 0)
            _codeWriter.SetGlobalNamespaces([..data.InScopeNamespaces]);
        _codeWriter.WriteTypeName(typeName, data.Format!);

        Assert.AreEqual(expected, GetContent());
    }

    public static IEnumerable<TestDataRow<(string Input, int IndentLevel, string ExpectedResult)>> GetWritePreformattedTestData()
    {
        yield return new(("""
            Multi
            Line
            Text
            """, 1, """
                Multi
                Line
                Text
            """))
        {
            DisplayName = "Simple Multi-line Text"
        };

        const string LongText = "This is an excessively long line of text, but it's needed because WritePreformatted uses an internal buffer to reduce the cost of writing multi-line text to the IndentedTextWriter and once a line exceeds that buffer size it resorts to a SubString(..) call instead and we need to test everything!";
        yield return new(($"Test\r\n{LongText}", 1, $"    Test\r\n    {LongText}"))
        {
            DisplayName = "Multi-line Text with Long Lines"
        };

        yield return new(($"{LongText}\r\n{LongText}\r\n", 1, $"    {LongText}\r\n    {LongText}\r\n"))
        {
            DisplayName = "Multi-line Text with Long Lines and Trailing Newline"
        };
    }

    [TestMethod]
    [DynamicData(nameof(GetWritePreformattedTestData))]
    public void WritePreformatted_WritesCorrectContent(string input, int indentLevel, string expectedResult)
    {
        _codeWriter.Indent = indentLevel;
        _codeWriter.WritePreformatted(input);

        Assert.AreEqual(expectedResult, GetContent());
    }

    [TestMethod]
    public void WritePreformattedLine_WritesCorrectContent()
    {
        using (_codeWriter.WriteBlock(includeEndingNewLine: false))
        {
            _codeWriter.WritePreformattedLine("""
                /// <summary>
                /// This is a multi-line block
                /// </summary>
                """);
        }

        const string Expected = """
            {
                /// <summary>
                /// This is a multi-line block
                /// </summary>
            }
            """;
        Assert.AreEqual(Expected, GetContent());
    }

    [TestMethod]
    public void LiteralCodeInterpolatedStringHandler_AppendLiteral_WritesCorrectValue()
    {
        var handler = new IndentedTextWriterExtensions.LiteralCodeInterpolatedStringHandler(4, 0, _codeWriter);

        handler.AppendLiteral("Test");

        Assert.AreEqual("Test", GetContent());
    }

    public static IEnumerable<TestDataRow<ITuple>> GetAppendFormattedTestData()
    {
        yield return new((Value: 'x', ExpectedResult: "x"))
        {
            DisplayName = "Append Char"
        };
        yield return new((Value: "Test", ExpectedResult: "Test"))
        {
            DisplayName = "Append String"
        };
        yield return new((Value: true, ExpectedResult: "true"))
        {
            DisplayName = "Append Bool"
        };
        yield return new((Value: (byte)39, ExpectedResult: "(byte)39"))
        {
            DisplayName = "Append byte"
        };
        yield return new((Value: (sbyte)-3, ExpectedResult: "(sbyte)-3"))
        {
            DisplayName = "Append sbyte"
        };
        yield return new((Value: (short)559, ExpectedResult: "(short)559"))
        {
            DisplayName = "Append Int16"
        };
        yield return new((Value: (ushort)64321, ExpectedResult: "(ushort)64321"))
        {
            DisplayName = "Append UInt16"
        };
        yield return new((Value: -93921135, ExpectedResult: "-93921135"))
        {
            DisplayName = "Append Int32"
        };
        yield return new((Value: 324890723U, ExpectedResult: "324890723U"))
        {
            DisplayName = "Append UInt32"
        };
        yield return new((Value: 829301739347, ExpectedResult: "829301739347L"))
        {
            DisplayName = "Append Int64"
        };
        yield return new((Value: 3498713948723023378UL, ExpectedResult: "3498713948723023378UL"))
        {
            DisplayName = "Append UInt64"
        };
        yield return new((Value: 37298.5F, ExpectedResult: "37298.5F"))
        {
            DisplayName = "Append Single"
        };
        yield return new((Value: 93473721.12D, ExpectedResult: "93473721.12D"))
        {
            DisplayName = "Append Double"
        };
        yield return new((Value: 2389476239847.9278237M, ExpectedResult: "2389476239847.9278237M"))
        {
            DisplayName = "Append Decimal"
        };
        var guid = Guid.NewGuid();
        yield return new((Value: guid, ExpectedResult: guid.ToString()))
        {
            DisplayName = "Append Guid (Any other type)"
        };
    }

    [TestMethod]
    [DynamicData(nameof(GetAppendFormattedTestData))]
    public void LiteralCodeInterpolatedStringHandler_AppendFormatted_WritesCorrectValue<T>(T? value, string expectedResult)
    {
        var handler = new IndentedTextWriterExtensions.LiteralCodeInterpolatedStringHandler(0, 1, _codeWriter);

        handler.AppendFormatted(value);

        Assert.AreEqual(expectedResult, GetContent());
    }

    [TestMethod]
    public void LiteralCodeInterpolatedStringHandler_AppendFormatted_WithExplicitFormat_WritesCorrectValue()
    {
        var handler = new IndentedTextWriterExtensions.LiteralCodeInterpolatedStringHandler(0, 1, _codeWriter);

        handler.AppendFormatted(221759984.55971M, "E");

        Assert.AreEqual("2.217600E+008", GetContent());
    }

    [TestMethod]
    public void LiteralCodeInterpolatedStringHandler_AppendFormatted_WithExplicitFormatAndAlignment_WritesCorrectValue()
    {
        var handler = new IndentedTextWriterExtensions.LiteralCodeInterpolatedStringHandler(0, 1, _codeWriter);

        handler.AppendFormatted(99761, 10, "N0");

        Assert.AreEqual("    99,761", GetContent());
    }

    [TestMethod]
    public void LiteralCodeInterpolatedStringHandler_AppendFormatted_WithStringSequence_WritesCorrectValue()
    {
        var handler = new IndentedTextWriterExtensions.LiteralCodeInterpolatedStringHandler(0, 1, _codeWriter);

        handler.AppendFormatted(["Hello", "_Cruel_", "World"]);

        Assert.AreEqual("Hello_Cruel_World", GetContent());
    }

    [TestMethod]
    [DataRow(null, "System.IO.StringWriter", DisplayName = "Minimal Type Name, no in-scope Namespaces")]
    [DataRow("System.IO", "StringWriter", DisplayName = "Minimal Type Name")]
    public void LiteralCodeInterpolatedStringHandler_AppendFormatted_WithTypeName_WritesCorrectValue(string? inScopeNamespace, string expectedResult)
    {
        if (inScopeNamespace is not null)
            _codeWriter.SetGlobalNamespaces([inScopeNamespace]);

        var handler = new IndentedTextWriterExtensions.LiteralCodeInterpolatedStringHandler(0, 1, _codeWriter);

        handler.AppendFormatted(TypeName.CreateSimple("System.IO", "StringWriter", Microsoft.CodeAnalysis.TypeKind.Class, Microsoft.CodeAnalysis.SpecialType.None));

        Assert.AreEqual(expectedResult, GetContent());
    }

    [TestMethod]
    [DataRow(null, "f", "System.IO.StringWriter", DisplayName = "Full Type Name (excl. Global Namespace), no in-scope Namespaces")]
    [DataRow(null, "F", "global::System.IO.StringWriter", DisplayName = "Full Type Name (incl. Global Namespace), no in-scope Namespaces")]
    [DataRow(null, "n", "System.IO", DisplayName = "Namespace Only (excl. Global Namespace), no in-scope Namespaces")]
    [DataRow(null, "N", "global::System.IO", DisplayName = "Namespace Only (incl. Global Namespace), no in-scope Namespaces")]
    [DataRow(null, "t", "StringWriter", DisplayName = "Type Name Only (excl. Global Namespace), no in-scope Namespaces")]
    [DataRow(null, "T", "StringWriter", DisplayName = "Type Name Only (incl. Global Namespace), no in-scope Namespaces")]
    [DataRow(null, "m", "System.IO.StringWriter", DisplayName = "Minimal Type Name, (excl. Global Namespace), no in-scope Namespaces")]
    [DataRow(null, "M", "global::System.IO.StringWriter", DisplayName = "Minimal Type Name (incl. Global Namespace), no in-scope Namespaces")]
    [DataRow("System.IO", "f", "System.IO.StringWriter", DisplayName = "Full Type Name (excl. Global Namespace)")]
    [DataRow("System.IO", "F", "global::System.IO.StringWriter", DisplayName = "Full Type Name (incl. Global Namespace)")]
    [DataRow("System.IO", "n", "System.IO", DisplayName = "Namespace Only (excl. Global Namespace)")]
    [DataRow("System.IO", "N", "global::System.IO", DisplayName = "Namespace Only (incl. Global Namespace)")]
    [DataRow("System.IO", "t", "StringWriter", DisplayName = "Type Name Only (excl. Global Namespace)")]
    [DataRow("System.IO", "T", "StringWriter", DisplayName = "Type Name Only (incl. Global Namespace)")]
    [DataRow("System.IO", "m", "StringWriter", DisplayName = "Minimal Type Name, (excl. Global Namespace)")]
    [DataRow("System.IO", "M", "StringWriter", DisplayName = "Minimal Type Name (incl. Global Namespace)")]
    public void LiteralCodeInterpolatedStringHandler_AppendFormatted_WithTypeNameAndFormat_WritesCorrectValue(string? inScopeNamespace, string format, string expectedResult)
    {
        if (inScopeNamespace is not null)
            _codeWriter.SetGlobalNamespaces([inScopeNamespace]);

        var handler = new IndentedTextWriterExtensions.LiteralCodeInterpolatedStringHandler(0, 1, _codeWriter);

        handler.AppendFormatted(TypeName.CreateSimple("global::System.IO", "StringWriter", Microsoft.CodeAnalysis.TypeKind.Class, Microsoft.CodeAnalysis.SpecialType.None), format);

        Assert.AreEqual(expectedResult, GetContent());
    }
}
