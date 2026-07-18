#nullable enable

using System.Collections.Immutable;

[System.CodeDom.Compiler.GeneratedCode("{{GeneratorName}}", "{{GeneratorVersion}}")]
public static partial class SimpleEnumWithMultipleAltIdsExtensions
{
    extension(SimpleEnumWithMultipleAltIds enumValue)
    {
        #region Name Methods

        public bool TryGetNames(out ImmutableArray<string> result)
        {
            switch (enumValue)
            {
                case SimpleEnumWithMultipleAltIds.First:
                    result =
                    [
                        "Lorien",
                        "1stOne"
                    ];
                    return true;
            }
            result = default;
            return false;
        }

        public ImmutableArray<string> GetNamesOrDefault(ImmutableArray<string> defaultValue = default) => TryGetNames(enumValue, out var result)
            ? result
            : defaultValue;

        public ImmutableArray<string> GetNames() => TryGetNames(enumValue, out var result)
            ? result
            : throw new InvalidOperationException($"There is no Names for the value '{enumValue}'");

        public static ImmutableArray<string> GetAllNames() =>
        [
            "Lorien",
            "1stOne",
        ];

        public bool TryGetName([System.Diagnostics.CodeAnalysis.NotNullWhen(true)] out string? result)
        {
            switch (enumValue)
            {
                case SimpleEnumWithMultipleAltIds.First:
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

        public static SimpleEnumWithMultipleAltIds ParseName(string? value) => ParseName(value, false);

        public static SimpleEnumWithMultipleAltIds ParseName(string? value, bool ignoreCase)
        {
            if (TryParseName(value, ignoreCase, out var result))
                return result;

            throw new ArgumentException($"The Name '{value}' is not valid for this enumeration", nameof(value));
        }

        public static SimpleEnumWithMultipleAltIds ParseNameOrDefault(string? value, SimpleEnumWithMultipleAltIds defaultValue) => ParseNameOrDefault(value, false, defaultValue);

        public static SimpleEnumWithMultipleAltIds ParseNameOrDefault(string? value, bool ignoreCase, SimpleEnumWithMultipleAltIds defaultValue)
        {
            if (TryParseName(value, ignoreCase, out var result))
                return result;

            return defaultValue;
        }

        public static SimpleEnumWithMultipleAltIds ParseName(ReadOnlySpan<char> value) => ParseName(value, false);

        public static SimpleEnumWithMultipleAltIds ParseName(ReadOnlySpan<char> value, bool ignoreCase)
        {
            if (TryParseName(value, ignoreCase, out var result))
                return result;

            throw new ArgumentException($"The value '{value}' is not valid for this enumeration", nameof(value));
        }

        public static SimpleEnumWithMultipleAltIds ParseNameOrDefault(ReadOnlySpan<char> value, SimpleEnumWithMultipleAltIds defaultValue) => ParseNameOrDefault(value, false, defaultValue);

        public static SimpleEnumWithMultipleAltIds ParseNameOrDefault(ReadOnlySpan<char> value, bool ignoreCase, SimpleEnumWithMultipleAltIds defaultValue)
        {
            if (TryParseName(value, ignoreCase, out var result))
                return result;

            return defaultValue;
        }

        public static bool TryParseName(string? value, out SimpleEnumWithMultipleAltIds result) => TryParseName(value, false, out result);

        public static bool TryParseName(string? value, bool ignoreCase, out SimpleEnumWithMultipleAltIds result)
        {
            result = default;
            if (value is null)
                return false;

            return TryParseName(value.AsSpan(), ignoreCase, out result);
        }

        public static bool TryParseName(ReadOnlySpan<char> value, out SimpleEnumWithMultipleAltIds result) => TryParseName(value, false, out result);

        public static bool TryParseName(ReadOnlySpan<char> value, bool ignoreCase, out SimpleEnumWithMultipleAltIds result)
        {
            result = default;

            if (value.Length == 0)
                return false;

            switch (value)
            {
                case "Lorien":
                case "1stOne":
                    result = SimpleEnumWithMultipleAltIds.First;
                    return true;
            }
            if (!ignoreCase)
                return false;

            if (value.Equals("Lorien", StringComparison.OrdinalIgnoreCase))
            {
                result = SimpleEnumWithMultipleAltIds.First;
                return true;
            }
            if (value.Equals("1stOne", StringComparison.OrdinalIgnoreCase))
            {
                result = SimpleEnumWithMultipleAltIds.First;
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
                case SimpleEnumWithMultipleAltIds.First:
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