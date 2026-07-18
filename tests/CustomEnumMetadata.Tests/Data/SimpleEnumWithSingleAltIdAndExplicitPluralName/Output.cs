#nullable enable

using System.Collections.Immutable;

[System.CodeDom.Compiler.GeneratedCode("{{GeneratorName}}", "{{GeneratorVersion}}")]
public static partial class SimpleEnumWithSingleAltIdAndExplicitPluralNameExtensions
{
    extension(SimpleEnumWithSingleAltIdAndExplicitPluralName enumValue)
    {
        #region Name Methods

        public static ImmutableArray<string> GetAllMonikers() =>
        [
            "Lorien",
        ];

        public bool TryGetName([System.Diagnostics.CodeAnalysis.NotNullWhen(true)] out string? result)
        {
            switch (enumValue)
            {
                case SimpleEnumWithSingleAltIdAndExplicitPluralName.First:
                    result = "Lorien";
                    return true;
            }
            result = default;
            return false;
        }

        [return: System.Diagnostics.CodeAnalysis.NotNullIfNotNull(nameof(defaultValue))]
        public string? GetNameOrDefault(string? defaultValue) => enumValue.TryGetName(out var result)
            ? result
            : defaultValue;

        public string GetName() => enumValue.TryGetName(out var result)
            ? result
            : throw new InvalidOperationException($"There is no Name for the value '{enumValue}'");

        public static SimpleEnumWithSingleAltIdAndExplicitPluralName ParseName(string? value) => ParseName(value, false);

        public static SimpleEnumWithSingleAltIdAndExplicitPluralName ParseName(string? value, bool ignoreCase)
        {
            if (TryParseName(value, ignoreCase, out var result))
                return result;

            throw new ArgumentException($"The Name '{value}' is not valid for this enumeration", nameof(value));
        }

        public static SimpleEnumWithSingleAltIdAndExplicitPluralName ParseNameOrDefault(string? value, SimpleEnumWithSingleAltIdAndExplicitPluralName defaultValue) => ParseNameOrDefault(value, false, defaultValue);

        public static SimpleEnumWithSingleAltIdAndExplicitPluralName ParseNameOrDefault(string? value, bool ignoreCase, SimpleEnumWithSingleAltIdAndExplicitPluralName defaultValue)
        {
            if (TryParseName(value, ignoreCase, out var result))
                return result;

            return defaultValue;
        }

        public static SimpleEnumWithSingleAltIdAndExplicitPluralName ParseName(ReadOnlySpan<char> value) => ParseName(value, false);

        public static SimpleEnumWithSingleAltIdAndExplicitPluralName ParseName(ReadOnlySpan<char> value, bool ignoreCase)
        {
            if (TryParseName(value, ignoreCase, out var result))
                return result;

            throw new ArgumentException($"The value '{value}' is not valid for this enumeration", nameof(value));
        }

        public static SimpleEnumWithSingleAltIdAndExplicitPluralName ParseNameOrDefault(ReadOnlySpan<char> value, SimpleEnumWithSingleAltIdAndExplicitPluralName defaultValue) => ParseNameOrDefault(value, false, defaultValue);

        public static SimpleEnumWithSingleAltIdAndExplicitPluralName ParseNameOrDefault(ReadOnlySpan<char> value, bool ignoreCase, SimpleEnumWithSingleAltIdAndExplicitPluralName defaultValue)
        {
            if (TryParseName(value, ignoreCase, out var result))
                return result;

            return defaultValue;
        }

        public static bool TryParseName(string? value, out SimpleEnumWithSingleAltIdAndExplicitPluralName result) => TryParseName(value, false, out result);

        public static bool TryParseName(string? value, bool ignoreCase, out SimpleEnumWithSingleAltIdAndExplicitPluralName result)
        {
            result = default;
            if (value is null)
                return false;

            return TryParseName(value.AsSpan(), ignoreCase, out result);
        }

        public static bool TryParseName(ReadOnlySpan<char> value, out SimpleEnumWithSingleAltIdAndExplicitPluralName result) => TryParseName(value, false, out result);

        public static bool TryParseName(ReadOnlySpan<char> value, bool ignoreCase, out SimpleEnumWithSingleAltIdAndExplicitPluralName result)
        {
            result = default;

            if (value.Length == 0)
                return false;

            switch (value)
            {
                case "Lorien":
                    result = SimpleEnumWithSingleAltIdAndExplicitPluralName.First;
                    return true;
            }
            if (!ignoreCase)
                return false;

            if (value.Equals("Lorien", StringComparison.OrdinalIgnoreCase))
            {
                result = SimpleEnumWithSingleAltIdAndExplicitPluralName.First;
                return true;
            }
            return false;
        }
        #endregion

        #region Description Methods

        public bool TryGetDescription(out string? result)
        {
            switch (enumValue)
            {
                case SimpleEnumWithSingleAltIdAndExplicitPluralName.First:
                    result = "The First One";
                    return true;
            }
            result = default;
            return false;
        }

        [return: System.Diagnostics.CodeAnalysis.NotNullIfNotNull(nameof(defaultValue))]
        public string? GetDescriptionOrDefault(string? defaultValue = default) => TryGetDescription(enumValue, out var result)
            ? result
            : defaultValue;

        public string? GetDescription() => TryGetDescription(enumValue, out var result)
            ? result
            : throw new InvalidOperationException($"There is no Description for the value '{enumValue}'");

        #endregion

    }
}