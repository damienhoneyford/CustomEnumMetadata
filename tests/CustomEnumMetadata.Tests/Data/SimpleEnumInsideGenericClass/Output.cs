#nullable enable

using System.Collections.Immutable;

namespace Dahonoss.Tests;

[System.CodeDom.Compiler.GeneratedCode("{{GeneratorName}}", "{{GeneratorVersion}}")]
public static partial class TestGenericOuterClassOfT1_T2_TestGenericMiddleClassOfT3_T4_SimpleEnumInsideGenericClassExtensions
{
    extension<T1, T2, T3, T4>(TestGenericOuterClass<T1, T2>.TestGenericMiddleClass<T3, T4>.SimpleEnumInsideGenericClass enumValue)
    {
        #region Standard Enum Methods

        public static ImmutableArray<string> GetNames() =>
        [
            "First",
        ];

        public static ImmutableArray<TestGenericOuterClass<T1, T2>.TestGenericMiddleClass<T3, T4>.SimpleEnumInsideGenericClass> GetValues() =>
        [
            TestGenericOuterClass<T1, T2>.TestGenericMiddleClass<T3, T4>.SimpleEnumInsideGenericClass.First,
        ];

        public bool IsDefined() => enumValue switch
        {
            TestGenericOuterClass<T1, T2>.TestGenericMiddleClass<T3, T4>.SimpleEnumInsideGenericClass.First => true,
            _ => false
        };

        public static TestGenericOuterClass<T1, T2>.TestGenericMiddleClass<T3, T4>.SimpleEnumInsideGenericClass Parse(string value) =>
            Enum.Parse<TestGenericOuterClass<T1, T2>.TestGenericMiddleClass<T3, T4>.SimpleEnumInsideGenericClass>(value);

        public static TestGenericOuterClass<T1, T2>.TestGenericMiddleClass<T3, T4>.SimpleEnumInsideGenericClass Parse(string value, bool ignoreCase) =>
            Enum.Parse<TestGenericOuterClass<T1, T2>.TestGenericMiddleClass<T3, T4>.SimpleEnumInsideGenericClass>(value, ignoreCase);

        public static TestGenericOuterClass<T1, T2>.TestGenericMiddleClass<T3, T4>.SimpleEnumInsideGenericClass Parse(ReadOnlySpan<char> value) =>
            Enum.Parse<TestGenericOuterClass<T1, T2>.TestGenericMiddleClass<T3, T4>.SimpleEnumInsideGenericClass>(value);

        public static TestGenericOuterClass<T1, T2>.TestGenericMiddleClass<T3, T4>.SimpleEnumInsideGenericClass Parse(ReadOnlySpan<char> value, bool ignoreCase) =>
            Enum.Parse<TestGenericOuterClass<T1, T2>.TestGenericMiddleClass<T3, T4>.SimpleEnumInsideGenericClass>(value, ignoreCase);

        public static bool TryParse(string value, out TestGenericOuterClass<T1, T2>.TestGenericMiddleClass<T3, T4>.SimpleEnumInsideGenericClass result) =>
            Enum.TryParse<TestGenericOuterClass<T1, T2>.TestGenericMiddleClass<T3, T4>.SimpleEnumInsideGenericClass>(value, out result);

        public static bool TryParse(string value, bool ignoreCase, out TestGenericOuterClass<T1, T2>.TestGenericMiddleClass<T3, T4>.SimpleEnumInsideGenericClass result) =>
            Enum.TryParse<TestGenericOuterClass<T1, T2>.TestGenericMiddleClass<T3, T4>.SimpleEnumInsideGenericClass>(value, ignoreCase, out result);

        public static bool TryParse(ReadOnlySpan<char> value, out TestGenericOuterClass<T1, T2>.TestGenericMiddleClass<T3, T4>.SimpleEnumInsideGenericClass result) =>
            Enum.TryParse<TestGenericOuterClass<T1, T2>.TestGenericMiddleClass<T3, T4>.SimpleEnumInsideGenericClass>(value, out result);

        public static bool TryParse(ReadOnlySpan<char> value, bool ignoreCase, out TestGenericOuterClass<T1, T2>.TestGenericMiddleClass<T3, T4>.SimpleEnumInsideGenericClass result) =>
            Enum.TryParse<TestGenericOuterClass<T1, T2>.TestGenericMiddleClass<T3, T4>.SimpleEnumInsideGenericClass>(value, ignoreCase, out result);

        public string? GetName() => enumValue switch
        {
            TestGenericOuterClass<T1, T2>.TestGenericMiddleClass<T3, T4>.SimpleEnumInsideGenericClass.First => "First",
            _ => null
        };

        #endregion

    }
}