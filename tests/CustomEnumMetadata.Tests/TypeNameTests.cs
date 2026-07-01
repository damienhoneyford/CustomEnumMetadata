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
        Assert.IsNotNull(typeName.ElementTypeName);
        Assert.AreEqual(Microsoft.CodeAnalysis.SpecialType.System_String, typeName.ElementTypeName.SpecialType);
        Assert.IsTrue(typeName.Equals(stringArrayType));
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
    public void MakeNullable_WithReferenceType_ReturnsCorrectlyAnnotatedTypeName(bool isNullable)
    {
        var compilation = CreateCompilation();

        var type = compilation.GetSpecialType(Microsoft.CodeAnalysis.SpecialType.System_String);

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
}
