using Dahonoss.CustomEnumMetadata.Infrastructure;

namespace Dahonoss.CustomEnumMetadata.Tests;

[TestClass]
public class TypeNameTests : GeneratorTestsBase
{
    [TestMethod]
    public void Parse_StringArray_CreatesCorrectTypeName()
    {
        var compilation = CreateCompilation();
        compilation = compilation.WithOptions(compilation.Options.WithNullableContextOptions(Microsoft.CodeAnalysis.NullableContextOptions.Enable));

        var stringType = compilation.GetSpecialType(Microsoft.CodeAnalysis.SpecialType.System_String);
        var stringArrayType = compilation
            .CreateArrayTypeSymbol(stringType, 1, Microsoft.CodeAnalysis.NullableAnnotation.Annotated)
            .WithNullableAnnotation(Microsoft.CodeAnalysis.NullableAnnotation.Annotated);

        var typeName = TypeName.Parse(stringArrayType);

        Assert.IsTrue(typeName.IsArray);
        Assert.AreEqual(1, typeName.Rank);
        Assert.IsNotNull(typeName.ElementTypeName);
        Assert.AreEqual(Microsoft.CodeAnalysis.SpecialType.System_String, typeName.ElementTypeName.SpecialType);
        Assert.IsTrue(typeName.Equals(stringArrayType));
    }

    [TestMethod]
    public void Rank_WhenNotArray_Throws()
    {
        var compilation = CreateCompilation();
        var type = compilation.GetSpecialType(Microsoft.CodeAnalysis.SpecialType.System_String);

        var typeName = TypeName.Parse(type);

        Assert.ThrowsExactly<InvalidOperationException>(() => typeName.Rank);
    }

    [TestMethod]
    public void Parse_Enum_CreatesCorrectTypeName()
    {
        var compilation = CreateCompilation();

        var type = compilation.GetTypeByMetadataName("System.ConsoleColor")!;

        var typeName = TypeName.Parse(type);

        Assert.AreEqual(Microsoft.CodeAnalysis.TypeKind.Enum, typeName.TypeKind);
        Assert.AreEqual("ConsoleColor", typeName.Name);
        Assert.IsTrue(typeName.Equals(type));
    }

    [TestMethod]
    public void Parse_NullableEnum_CreatesCorrectTypeName()
    {
        var compilation = CreateCompilation();

        var type = compilation
            .GetSpecialType(Microsoft.CodeAnalysis.SpecialType.System_Nullable_T)
            .Construct(compilation.GetTypeByMetadataName("System.ConsoleColor")!);

        var typeName = TypeName.Parse(type);

        Assert.AreEqual(Microsoft.CodeAnalysis.TypeKind.Struct, typeName.TypeKind);
        Assert.AreEqual("Nullable", typeName.Name);
        Assert.IsTrue(typeName.IsGeneric);
        Assert.IsFalse(typeName.IsGenericDefinition);
        Assert.AreEqual(1, typeName.Arity);
        Assert.AreEqual(Microsoft.CodeAnalysis.SpecialType.None, typeName.SpecialType);
        Assert.AreEqual(Microsoft.CodeAnalysis.TypeKind.Enum, typeName.GenericArguments[0].TypeKind);
        Assert.AreEqual("ConsoleColor", typeName.GenericArguments[0].Name);
        Assert.IsTrue(typeName.Equals(type));
    }

    [TestMethod]
    public void Parse_Generic_CreatesCorrectTypeName()
    {
        var compilation = CreateCompilation();

        var type = compilation.GetTypeByMetadataName("System.Collections.Generic.Dictionary`2")!;
        var stringType = compilation.GetSpecialType(Microsoft.CodeAnalysis.SpecialType.System_String);
        var enumerableType = compilation.GetSpecialType(Microsoft.CodeAnalysis.SpecialType.System_Collections_Generic_IEnumerable_T);
        type = type.Construct(stringType, enumerableType.Construct(stringType));

        var typeName = TypeName.Parse(type);

        Assert.AreEqual(Microsoft.CodeAnalysis.TypeKind.Class, typeName.TypeKind);
        Assert.AreEqual("Dictionary", typeName.Name);
        Assert.IsTrue(typeName.IsGeneric);
        Assert.IsFalse(typeName.IsGenericDefinition);
        Assert.AreEqual(type.Arity, typeName.Arity);
        Assert.IsTrue(typeName.Equals(type));
    }

    [TestMethod]
    public void Parse_NestedType_CreatesCorrectTypeName()
    {
        var compilation = CreateCompilation();

        var type = compilation.GetTypeByMetadataName("System.Environment+SpecialFolder")!;

        var typeName = TypeName.Parse(type);

        Assert.AreEqual(Microsoft.CodeAnalysis.TypeKind.Enum, typeName.TypeKind);
        Assert.AreEqual("SpecialFolder", typeName.Name);
        Assert.IsTrue(typeName.IsNested);
        Assert.IsTrue(typeName.Equals(type));
    }

    [TestMethod]
    public void MakeNullable_TrueWithValueType_CreatesNullableT()
    {
        var compilation = CreateCompilation();

        var type = compilation.GetSpecialType(Microsoft.CodeAnalysis.SpecialType.System_Int32);

        var typeName = TypeName
            .Parse(type)
            .MakeNullable(true);

        Assert.AreEqual(Microsoft.CodeAnalysis.TypeKind.Struct, typeName.TypeKind);
        Assert.AreEqual("Nullable", typeName.Name);
        Assert.IsTrue(typeName.IsGeneric);
        Assert.IsFalse(typeName.IsGenericDefinition);
        Assert.AreEqual(1, typeName.Arity);
        Assert.IsNotNull(typeName.OriginalDefinition);
        Assert.AreEqual(Microsoft.CodeAnalysis.SpecialType.System_Nullable_T, typeName.OriginalDefinition.SpecialType);
        Assert.IsTrue(typeName.GenericArguments[0].Equals(type));
    }

    [TestMethod]
    public void MakeNullable_FalseWithValueType_ReturnsNullableTArg()
    {
        var compilation = CreateCompilation();

        var baseType = compilation.GetSpecialType(Microsoft.CodeAnalysis.SpecialType.System_Int32);
        var type = compilation
            .GetSpecialType(Microsoft.CodeAnalysis.SpecialType.System_Nullable_T)
            .Construct(baseType);

        var typeName = TypeName
            .Parse(type)
            .MakeNullable(false);

        Assert.AreEqual(Microsoft.CodeAnalysis.TypeKind.Struct, typeName.TypeKind);
        Assert.AreEqual(Microsoft.CodeAnalysis.SpecialType.System_Int32, typeName.SpecialType);
        Assert.AreEqual("Int32", typeName.Name);
        Assert.IsFalse(typeName.IsGeneric);
        Assert.IsFalse(typeName.IsGenericDefinition);
        Assert.AreEqual(0, typeName.Arity);
        Assert.IsNull(typeName.OriginalDefinition);
        Assert.IsTrue(typeName.Equals(baseType));
    }

    [TestMethod]
    [DataRow(true)]
    [DataRow(false)]
    public void MakeNullable_WithNullableValueType_ReturnsSelf(bool isNullable)
    {
        var compilation = CreateCompilation();

        var type = compilation.GetSpecialType(Microsoft.CodeAnalysis.SpecialType.System_Int32);

        var typeName = TypeName
            .Parse(type)
            .MakeNullable(isNullable);

        Assert.IsTrue(ReferenceEquals(typeName, typeName.MakeNullable(isNullable)));
    }

    [TestMethod]
    [DataRow(true)]
    [DataRow(false)]
    public void MakeNullable_WithReferenceType_ReturnsCorrectlyAnnotatedTypeName(bool isNullable)
    {
        var compilation = CreateCompilation();

        Microsoft.CodeAnalysis.ITypeSymbol type = compilation.GetSpecialType(Microsoft.CodeAnalysis.SpecialType.System_String);

        // Convert the symbol to the opposite 'nullability' to make sure MakeNullable does what we expect
        if (!isNullable)
            type = type.WithNullableAnnotation(Microsoft.CodeAnalysis.NullableAnnotation.Annotated);

        var typeName = TypeName
            .Parse(type)
            .MakeNullable(isNullable);

        Assert.AreEqual(Microsoft.CodeAnalysis.TypeKind.Class, typeName.TypeKind);
        Assert.AreEqual(Microsoft.CodeAnalysis.SpecialType.System_String, typeName.SpecialType);
        Assert.AreEqual("String", typeName.Name);
        Assert.AreEqual(isNullable
            ? Microsoft.CodeAnalysis.NullableAnnotation.Annotated
            : Microsoft.CodeAnalysis.NullableAnnotation.NotAnnotated, typeName.NullableAnnotation);

        Assert.IsTrue(typeName.Equals(type, true));
    }

    [TestMethod]
    [DataRow(true)]
    [DataRow(false)]
    public void MakeNullable_NullableReferenceType_ReturnsSelf(bool isNullable)
    {
        var compilation = CreateCompilation();

        var type = compilation.GetSpecialType(Microsoft.CodeAnalysis.SpecialType.System_String);

        var typeName = TypeName
            .Parse(type)
            .MakeNullable(isNullable);

        Assert.IsTrue(ReferenceEquals(typeName, typeName.MakeNullable(isNullable)));
    }

    [TestMethod]
    [DataRow(1)]
    [DataRow(3)]
    public void MakeArrayTypeName_ReturnsCorrectTypeName(int dimensions)
    {
        var compilation = CreateCompilation();

        var type = compilation.GetSpecialType(Microsoft.CodeAnalysis.SpecialType.System_String);

        var typeName = TypeName
            .Parse(type)
            .MakeArrayTypeName(dimensions);

        Assert.AreEqual(Microsoft.CodeAnalysis.TypeKind.Array, typeName.TypeKind);
        Assert.IsTrue(typeName.IsArray);
        Assert.AreEqual(dimensions, typeName.Rank);
        Assert.IsNotNull(typeName.ElementTypeName);
        Assert.IsTrue(typeName.ElementTypeName.Equals(type));
        Assert.AreEqual(compilation
            .CreateArrayTypeSymbol(type, dimensions)
            .ToDisplayString(Microsoft.CodeAnalysis.SymbolDisplayFormat.FullyQualifiedFormat),
            typeName.ToString());
    }

    [TestMethod]
    [DataRow(-5)]
    [DataRow(0)]
    [DataRow(32)]
    public void MakeArrayTypeName_WithInvalidDimension_Throws(int dimensions)
    {
        var compilation = CreateCompilation();

        var type = compilation.GetSpecialType(Microsoft.CodeAnalysis.SpecialType.System_String);

        var typeName = TypeName
            .Parse(type);

        Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => typeName.MakeArrayTypeName(dimensions));
    }

    [TestMethod]
    public void MakeArrayTypeName_WithArray_Throws()
    {
        var compilation = CreateCompilation();

        var type = compilation.CreateArrayTypeSymbol(compilation
            .GetSpecialType(Microsoft.CodeAnalysis.SpecialType.System_String), 1);

        var typeName = TypeName
            .Parse(type);

        Assert.ThrowsExactly<InvalidOperationException>(() => typeName.MakeArrayTypeName());
    }

    [TestMethod]
    [DataRow("System.Nullable`1", "System.Int32", null)]
    [DataRow("System.Collections.Generic.IEnumerable`1", "System.String", null)]
    [DataRow("System.Collections.Generic.Dictionary`2", "System.String", "System.Int32")]
    public void MakeGenericTypeName_ReturnsCorrectTypeName(string genericMetadataName, string arg1, string? arg2)
    {
        var compilation = CreateCompilation();

        var type = compilation.GetTypeByMetadataName(genericMetadataName)
            ?? throw new InvalidOperationException($"Cannot find the specified generic type for {genericMetadataName}");

        var arg1Type = compilation.GetTypeByMetadataName(arg1)
            ?? throw new InvalidOperationException($"Cannot find the specified generic argument type for {arg1}");

        var arg2Type = arg2 is null
            ? null
            : compilation.GetTypeByMetadataName(arg2)
                ?? throw new InvalidOperationException($"Cannot find the specified generic argument type for {arg2}");

        type = type switch
        {
            _ when arg2Type is not null => type.Construct(arg1Type, arg2Type),
            _ => type.Construct(arg1Type)
        };

        var typeName = TypeName.Parse(type);

        Assert.IsTrue(typeName.Equals(type));
    }

    [TestMethod]
    public void MakeGenericTypeName_WithWrongNumberOfArgs_Throws()
    {
        var compilation = CreateCompilation();

        var dictionaryType = compilation.GetTypeByMetadataName("System.Collections.Generic.Dictionary`2");
        var stringType = compilation.GetSpecialType(Microsoft.CodeAnalysis.SpecialType.System_String);

        var dictionaryTypeName = TypeName.Parse(dictionaryType!);
        var stringTypeName = TypeName.Parse(stringType);

        Assert.ThrowsExactly<ArgumentException>(() => dictionaryTypeName.MakeGenericTypeName(stringTypeName));
    }

    [TestMethod]
    public void MakeGenericTypeName_WithNonGenericType_Throws()
    {
        var compilation = CreateCompilation();

        var stringType = compilation.GetSpecialType(Microsoft.CodeAnalysis.SpecialType.System_String);
        var intType = compilation.GetSpecialType(Microsoft.CodeAnalysis.SpecialType.System_Int32);

        var stringTypeName = TypeName.Parse(stringType);
        var intTypeName = TypeName.Parse(intType);

        Assert.ThrowsExactly<InvalidOperationException>(() => stringTypeName.MakeGenericTypeName(intTypeName));
    }

    [TestMethod]
    public void Equals_WithSourceSymbol_ReturnsTrue()
    {
        var compilation = CreateCompilation();

        var type = compilation.GetSpecialType(Microsoft.CodeAnalysis.SpecialType.System_DateTime);

        var typeName = TypeName
            .Parse(type);

        Assert.IsTrue(typeName.Equals(type));
    }

    [TestMethod]
    public void Equals_WithItself_ReturnsTrue()
    {
        var compilation = CreateCompilation();

        var type = compilation.GetSpecialType(Microsoft.CodeAnalysis.SpecialType.System_DateTime);

        var typeName = TypeName
            .Parse(type);

        var secondTypeName = TypeName
            .Parse(type);

        Assert.AreEqual(typeName, secondTypeName);
    }

    [TestMethod]
    [DataRow(true, DisplayName = "Excluding Global Namespace")]
    [DataRow(false, DisplayName = "Including Global Namespace")]
    public void GetTypeNameOnly_WithGeneric_ReturnsCorrectValue(bool omitGlobalNamespace)
    {
        var compilation = CreateCompilation();

        var type = compilation
            .GetTypeByMetadataName("System.Collections.Generic.List`1")!
            .Construct(compilation.GetSpecialType(Microsoft.CodeAnalysis.SpecialType.System_DateTime));

        var typeName = TypeName.Parse(type, omitGlobalNamespace);
        var expected = omitGlobalNamespace
            ? "List<System.DateTime>"
            : "List<global::System.DateTime>";

        Assert.AreEqual(expected, typeName.GetTypeNameOnly());
    }

    [TestMethod]
    public void GetTypeNameOnly_WithNullableT_ReturnsCorrectValue()
    {
        var compilation = CreateCompilation();

        var type = compilation
            .GetSpecialType(Microsoft.CodeAnalysis.SpecialType.System_Nullable_T)
            .Construct(compilation.GetSpecialType(Microsoft.CodeAnalysis.SpecialType.System_DateTime));

        var typeName = TypeName.Parse(type, true);

        Assert.AreEqual("DateTime?", typeName.GetTypeNameOnly());
    }

    [TestMethod]
    public void GetTypeNameOnly_WithArray_ReturnsCorrectValue()
    {
        var compilation = CreateCompilation();

        var type = compilation.CreateArrayTypeSymbol(
                compilation.GetSpecialType(Microsoft.CodeAnalysis.SpecialType.System_DateTime), 1);

        var typeName = TypeName.Parse(type, true);

        Assert.AreEqual("DateTime[]", typeName.GetTypeNameOnly());
    }

    [TestMethod]
    [DataRow(Microsoft.CodeAnalysis.SpecialType.System_String, "string")]
    [DataRow(Microsoft.CodeAnalysis.SpecialType.System_DateTime, "DateTime")]
    [DataRow(Microsoft.CodeAnalysis.SpecialType.System_Collections_Generic_IEnumerable_T, "IEnumerable<T>")]
    public void GetTypeNameOnly_ReturnsCorrectValue(Microsoft.CodeAnalysis.SpecialType specialType, string expectedName)
    {
        var compilation = CreateCompilation();

        var type = compilation.GetSpecialType(specialType);
        var typeName = TypeName.Parse(type);

        Assert.AreEqual(expectedName, typeName.GetTypeNameOnly());
    }

    [TestMethod]
    [DataRow(Microsoft.CodeAnalysis.SpecialType.System_String, false, "string")]
    [DataRow(Microsoft.CodeAnalysis.SpecialType.System_String, true, "string?")]
    [DataRow(Microsoft.CodeAnalysis.SpecialType.System_Int32, false, "int")]
    [DataRow(Microsoft.CodeAnalysis.SpecialType.System_Int32, true, "int?")]
    [DataRow(Microsoft.CodeAnalysis.SpecialType.System_Collections_Generic_IEnumerable_T, false, "System.Collections.Generic.IEnumerable<T>")]
    public void GetFullName_WithSimpleNames_ReturnsCorrectValue(Microsoft.CodeAnalysis.SpecialType specialType, bool makeNullable, string expectedName)
    {
        var compilation = CreateCompilation();
        compilation = compilation.WithOptions(compilation.Options.WithNullableContextOptions(Microsoft.CodeAnalysis.NullableContextOptions.Enable));

        Microsoft.CodeAnalysis.ITypeSymbol type = compilation.GetSpecialType(specialType);

        if (makeNullable)
        {
            if (type.IsReferenceType)
            {
                type = type
                    .WithNullableAnnotation(Microsoft.CodeAnalysis.NullableAnnotation.Annotated);
            }
            else
            {
                type = compilation
                    .GetSpecialType(Microsoft.CodeAnalysis.SpecialType.System_Nullable_T)
                    .Construct(type);
            }
        }
        var typeName = TypeName.Parse(type);

        Assert.AreEqual(expectedName, typeName.GetFullName());
    }

    [TestMethod]
    [DataRow("System.Collections.Generic.List`1", "System.String", null, "System.Collections.Generic.List<string>")]
    [DataRow("System.Collections.Generic.Dictionary`2", "System.String", "System.DateTime", "System.Collections.Generic.Dictionary<string, System.DateTime>")]
    public void GetFullName_WithGenericNames_ReturnsCorrectValue(string genericMetadataName, string arg1, string? arg2, string expectedName)
    {
        var compilation = CreateCompilation();

        var type = compilation.GetTypeByMetadataName(genericMetadataName)
            ?? throw new InvalidOperationException($"Cannot find the specified generic type for {genericMetadataName}");

        var arg1Type = compilation.GetTypeByMetadataName(arg1)
            ?? throw new InvalidOperationException($"Cannot find the specified generic argument type for {arg1}");

        var arg2Type = arg2 is null
            ? null
            : compilation.GetTypeByMetadataName(arg2)
                ?? throw new InvalidOperationException($"Cannot find the specified generic argument type for {arg2}");

        type = type switch
        {
            _ when arg2Type is not null => type.Construct(arg1Type, arg2Type),
            _ => type.Construct(arg1Type)
        };

        var typeName = TypeName.Parse(type);

        Assert.AreEqual(expectedName, typeName.GetFullName());
    }

    [TestMethod]
    [DataRow("n", true, DisplayName = "Namespace Only (without Global Namespace); Omit Global Namespace")]
    [DataRow("n", false, DisplayName = "Namespace Only (without Global Namespace)")]
    [DataRow("N", true, DisplayName = "Namespace Only; Omit Global Namespace")]
    [DataRow("N", false, DisplayName = "Namespace Only")]
    [DataRow("t", false, DisplayName = "Type Name Only")]
    [DataRow("T", false, DisplayName = "Type Name Only (with Global Namespace on any Generic Args)")]
    [DataRow("f", true, DisplayName = "Full Type Name (without Global Namespace); Omit Global Namespace")]
    [DataRow("f", false, DisplayName = "Full Type Name (without Global Namespace)")]
    [DataRow("F", true, DisplayName = "Full Type Name; Omit Global Namespace")]
    [DataRow("F", false, DisplayName = "Full Type Name")]
    public void ToString_WithFormatSpecifier_ReturnsCorrectValue(string format, bool omitGlobalNamespace)
    {
        var compilation = CreateCompilation();

        var type = compilation
            .GetSpecialType(Microsoft.CodeAnalysis.SpecialType.System_Collections_Generic_IEnumerable_T)
            .Construct(compilation.GetSpecialType(Microsoft.CodeAnalysis.SpecialType.System_DateTime));

        var typeName = TypeName.Parse(type, omitGlobalNamespace);

        var expected = format switch
        {
            "n" => "System.Collections.Generic",
            "N" when omitGlobalNamespace => "System.Collections.Generic",
            "N" => "global::System.Collections.Generic",
            "t" => "IEnumerable<System.DateTime>",
            "T" => "IEnumerable<global::System.DateTime>",
            "f" => "System.Collections.Generic.IEnumerable<System.DateTime>",
            "F" when omitGlobalNamespace => "System.Collections.Generic.IEnumerable<System.DateTime>",
            "F" => "global::System.Collections.Generic.IEnumerable<global::System.DateTime>",
            _ => throw new InvalidOperationException("Unexpected Format")
        };

        Assert.AreEqual(expected, typeName.ToString(format, null));
    }

    [TestMethod]
    public void CreateSimple_WithoutNamespace_ReturnsCorrectTypeName()
    {
        var typeName = TypeName.CreateSimple("string", Microsoft.CodeAnalysis.TypeKind.Class, Microsoft.CodeAnalysis.SpecialType.System_String);

        Assert.AreEqual(Microsoft.CodeAnalysis.TypeKind.Class, typeName.TypeKind);
        Assert.AreEqual(Microsoft.CodeAnalysis.SpecialType.System_String, typeName.SpecialType);
        Assert.AreEqual("string", typeName.Name);
        Assert.AreEqual(1, typeName.GetNamePartCount());
    }

    [TestMethod]
    public void CreateSimple_WithNamespace_ReturnsCorrectTypeName()
    {
        var typeName = TypeName.CreateSimple("System", "DateTime", Microsoft.CodeAnalysis.TypeKind.Struct, Microsoft.CodeAnalysis.SpecialType.System_DateTime);

        Assert.AreEqual(Microsoft.CodeAnalysis.TypeKind.Struct, typeName.TypeKind);
        Assert.AreEqual(Microsoft.CodeAnalysis.SpecialType.System_DateTime, typeName.SpecialType);
        Assert.AreEqual("DateTime", typeName.Name);
        Assert.AreEqual(3, typeName.GetNamePartCount());
    }

    [TestMethod]
    public void CreateSimple_WithNamespaceIncGlobal_ReturnsCorrectTypeName()
    {
        var typeName = TypeName.CreateSimple("global::System", "DateTime", Microsoft.CodeAnalysis.TypeKind.Struct, Microsoft.CodeAnalysis.SpecialType.System_DateTime);

        Assert.AreEqual(Microsoft.CodeAnalysis.TypeKind.Struct, typeName.TypeKind);
        Assert.AreEqual(Microsoft.CodeAnalysis.SpecialType.System_DateTime, typeName.SpecialType);
        Assert.AreEqual("DateTime", typeName.Name);
        Assert.AreEqual(5, typeName.GetNamePartCount());
    }

    [TestMethod]
    [DataRow("Something.global::System", "DateTime", Microsoft.CodeAnalysis.TypeKind.Struct)]
    [DataRow("System", "Nullable<T>", Microsoft.CodeAnalysis.TypeKind.Struct)]
    [DataRow("MyNamespace", "MyType[]", Microsoft.CodeAnalysis.TypeKind.Array)]
    public void CreateSimple_WithInvalidValues_Throws(string namespaceName, string typeName, Microsoft.CodeAnalysis.TypeKind typeKind)
    {
        Assert.ThrowsExactly<ArgumentException>(() => TypeName.CreateSimple(namespaceName, typeName, typeKind, Microsoft.CodeAnalysis.SpecialType.None));
    }
}
