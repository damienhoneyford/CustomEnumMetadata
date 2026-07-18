#nullable enable

using System.Collections.Immutable;

[System.CodeDom.Compiler.GeneratedCode("{{GeneratorName}}", "{{GeneratorVersion}}")]
public static partial class SimpleEnumWithStandardMethodsExtensions
{
    extension(SimpleEnumWithStandardMethods enumValue)
    {
        #region Standard Enum Methods

        public static ImmutableArray<string> GetNames() =>
        [
            "First",
        ];

        public static ImmutableArray<SimpleEnumWithStandardMethods> GetValues() =>
        [
            SimpleEnumWithStandardMethods.First,
        ];

        public bool IsDefined() => enumValue switch
        {
            SimpleEnumWithStandardMethods.First => true,
            _ => false
        };

        public static SimpleEnumWithStandardMethods Parse(string value) =>
            Enum.Parse<SimpleEnumWithStandardMethods>(value);

        public static SimpleEnumWithStandardMethods Parse(string value, bool ignoreCase) =>
            Enum.Parse<SimpleEnumWithStandardMethods>(value, ignoreCase);

        public static SimpleEnumWithStandardMethods Parse(ReadOnlySpan<char> value) =>
            Enum.Parse<SimpleEnumWithStandardMethods>(value);

        public static SimpleEnumWithStandardMethods Parse(ReadOnlySpan<char> value, bool ignoreCase) =>
            Enum.Parse<SimpleEnumWithStandardMethods>(value, ignoreCase);

        public static bool TryParse(string value, out SimpleEnumWithStandardMethods result) =>
            Enum.TryParse<SimpleEnumWithStandardMethods>(value, out result);

        public static bool TryParse(string value, bool ignoreCase, out SimpleEnumWithStandardMethods result) =>
            Enum.TryParse<SimpleEnumWithStandardMethods>(value, ignoreCase, out result);

        public static bool TryParse(ReadOnlySpan<char> value, out SimpleEnumWithStandardMethods result) =>
            Enum.TryParse<SimpleEnumWithStandardMethods>(value, out result);

        public static bool TryParse(ReadOnlySpan<char> value, bool ignoreCase, out SimpleEnumWithStandardMethods result) =>
            Enum.TryParse<SimpleEnumWithStandardMethods>(value, ignoreCase, out result);

        public string? GetName() => enumValue switch
        {
            SimpleEnumWithStandardMethods.First => "First",
            _ => null
        };

        #endregion

    }
}