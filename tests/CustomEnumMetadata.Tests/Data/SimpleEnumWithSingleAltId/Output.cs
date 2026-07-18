#nullable enable

using System.Collections.Immutable;

[System.CodeDom.Compiler.GeneratedCode("{{GeneratorName}}", "{{GeneratorVersion}}")]
public static partial class SimpleEnumWithSingleAltIdExtensions
{
    extension(SimpleEnumWithSingleAltId enumValue)
    {
        #region Name Methods

        public static ImmutableArray<string> GetAllNames() =>
        [
            "Lorien",
        ];

        public bool TryGetName([System.Diagnostics.CodeAnalysis.NotNullWhen(true)] out string? result)
        {
            switch (enumValue)
            {
                case SimpleEnumWithSingleAltId.First:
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

        public static SimpleEnumWithSingleAltId ParseName(string? value) => ParseName(value, false);

        public static SimpleEnumWithSingleAltId ParseName(string? value, bool ignoreCase)
        {
            if (TryParseName(value, ignoreCase, out var result))
                return result;

            throw new ArgumentException($"The Name '{value}' is not valid for this enumeration", nameof(value));
        }

        public static SimpleEnumWithSingleAltId ParseNameOrDefault(string? value, SimpleEnumWithSingleAltId defaultValue) => ParseNameOrDefault(value, false, defaultValue);

        public static SimpleEnumWithSingleAltId ParseNameOrDefault(string? value, bool ignoreCase, SimpleEnumWithSingleAltId defaultValue)
        {
            if (TryParseName(value, ignoreCase, out var result))
                return result;

            return defaultValue;
        }

        public static SimpleEnumWithSingleAltId ParseName(ReadOnlySpan<char> value) => ParseName(value, false);

        public static SimpleEnumWithSingleAltId ParseName(ReadOnlySpan<char> value, bool ignoreCase)
        {
            if (TryParseName(value, ignoreCase, out var result))
                return result;

            throw new ArgumentException($"The value '{value}' is not valid for this enumeration", nameof(value));
        }

        public static SimpleEnumWithSingleAltId ParseNameOrDefault(ReadOnlySpan<char> value, SimpleEnumWithSingleAltId defaultValue) => ParseNameOrDefault(value, false, defaultValue);

        public static SimpleEnumWithSingleAltId ParseNameOrDefault(ReadOnlySpan<char> value, bool ignoreCase, SimpleEnumWithSingleAltId defaultValue)
        {
            if (TryParseName(value, ignoreCase, out var result))
                return result;

            return defaultValue;
        }

        public static bool TryParseName(string? value, out SimpleEnumWithSingleAltId result) => TryParseName(value, false, out result);

        public static bool TryParseName(string? value, bool ignoreCase, out SimpleEnumWithSingleAltId result)
        {
            result = default;
            if (value is null)
                return false;

            return TryParseName(value.AsSpan(), ignoreCase, out result);
        }

        public static bool TryParseName(ReadOnlySpan<char> value, out SimpleEnumWithSingleAltId result) => TryParseName(value, false, out result);

        public static bool TryParseName(ReadOnlySpan<char> value, bool ignoreCase, out SimpleEnumWithSingleAltId result)
        {
            result = default;

            if (value.Length == 0)
                return false;

            switch (value)
            {
                case "Lorien":
                    result = SimpleEnumWithSingleAltId.First;
                    return true;
            }
            if (!ignoreCase)
                return false;

            if (value.Equals("Lorien", StringComparison.OrdinalIgnoreCase))
            {
                result = SimpleEnumWithSingleAltId.First;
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
                case SimpleEnumWithSingleAltId.First:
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