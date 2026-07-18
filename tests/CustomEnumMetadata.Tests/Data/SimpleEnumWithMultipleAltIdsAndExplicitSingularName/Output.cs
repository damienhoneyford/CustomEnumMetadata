#nullable enable

using System.Collections.Immutable;

[System.CodeDom.Compiler.GeneratedCode("{{GeneratorName}}", "{{GeneratorVersion}}")]
public static partial class SimpleEnumWithMultipleAltIdsAndExplicitSingularNameExtensions
{
    extension(SimpleEnumWithMultipleAltIdsAndExplicitSingularName enumValue)
    {
        #region Moniker Methods

        public bool TryGetNames(out ImmutableArray<string> result)
        {
            switch (enumValue)
            {
                case SimpleEnumWithMultipleAltIdsAndExplicitSingularName.First:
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

        public bool TryGetMoniker([System.Diagnostics.CodeAnalysis.NotNullWhen(true)] out string? result)
        {
            switch (enumValue)
            {
                case SimpleEnumWithMultipleAltIdsAndExplicitSingularName.First:
                    result = "Lorien";
                    return true;
            }
            result = default;
            return false;
        }

        [return: System.Diagnostics.CodeAnalysis.NotNullIfNotNull(nameof(defaultValue))]
        public string? GetMonikerOrDefault(string? defaultValue) => enumValue.TryGetMoniker(out var result)
            ? result
            : defaultValue;

        public string GetMoniker() => enumValue.TryGetMoniker(out var result)
            ? result
            : throw new InvalidOperationException($"There is no Moniker for the value '{enumValue}'");

        public static SimpleEnumWithMultipleAltIdsAndExplicitSingularName ParseMoniker(string? value) => ParseMoniker(value, false);

        public static SimpleEnumWithMultipleAltIdsAndExplicitSingularName ParseMoniker(string? value, bool ignoreCase)
        {
            if (TryParseMoniker(value, ignoreCase, out var result))
                return result;

            throw new ArgumentException($"The Moniker '{value}' is not valid for this enumeration", nameof(value));
        }

        public static SimpleEnumWithMultipleAltIdsAndExplicitSingularName ParseMonikerOrDefault(string? value, SimpleEnumWithMultipleAltIdsAndExplicitSingularName defaultValue) => ParseMonikerOrDefault(value, false, defaultValue);

        public static SimpleEnumWithMultipleAltIdsAndExplicitSingularName ParseMonikerOrDefault(string? value, bool ignoreCase, SimpleEnumWithMultipleAltIdsAndExplicitSingularName defaultValue)
        {
            if (TryParseMoniker(value, ignoreCase, out var result))
                return result;

            return defaultValue;
        }

        public static SimpleEnumWithMultipleAltIdsAndExplicitSingularName ParseMoniker(ReadOnlySpan<char> value) => ParseMoniker(value, false);

        public static SimpleEnumWithMultipleAltIdsAndExplicitSingularName ParseMoniker(ReadOnlySpan<char> value, bool ignoreCase)
        {
            if (TryParseMoniker(value, ignoreCase, out var result))
                return result;

            throw new ArgumentException($"The value '{value}' is not valid for this enumeration", nameof(value));
        }

        public static SimpleEnumWithMultipleAltIdsAndExplicitSingularName ParseMonikerOrDefault(ReadOnlySpan<char> value, SimpleEnumWithMultipleAltIdsAndExplicitSingularName defaultValue) => ParseMonikerOrDefault(value, false, defaultValue);

        public static SimpleEnumWithMultipleAltIdsAndExplicitSingularName ParseMonikerOrDefault(ReadOnlySpan<char> value, bool ignoreCase, SimpleEnumWithMultipleAltIdsAndExplicitSingularName defaultValue)
        {
            if (TryParseMoniker(value, ignoreCase, out var result))
                return result;

            return defaultValue;
        }

        public static bool TryParseMoniker(string? value, out SimpleEnumWithMultipleAltIdsAndExplicitSingularName result) => TryParseMoniker(value, false, out result);

        public static bool TryParseMoniker(string? value, bool ignoreCase, out SimpleEnumWithMultipleAltIdsAndExplicitSingularName result)
        {
            result = default;
            if (value is null)
                return false;

            return TryParseMoniker(value.AsSpan(), ignoreCase, out result);
        }

        public static bool TryParseMoniker(ReadOnlySpan<char> value, out SimpleEnumWithMultipleAltIdsAndExplicitSingularName result) => TryParseMoniker(value, false, out result);

        public static bool TryParseMoniker(ReadOnlySpan<char> value, bool ignoreCase, out SimpleEnumWithMultipleAltIdsAndExplicitSingularName result)
        {
            result = default;

            if (value.Length == 0)
                return false;

            switch (value)
            {
                case "Lorien":
                case "1stOne":
                    result = SimpleEnumWithMultipleAltIdsAndExplicitSingularName.First;
                    return true;
            }
            if (!ignoreCase)
                return false;

            if (value.Equals("Lorien", StringComparison.OrdinalIgnoreCase))
            {
                result = SimpleEnumWithMultipleAltIdsAndExplicitSingularName.First;
                return true;
            }
            if (value.Equals("1stOne", StringComparison.OrdinalIgnoreCase))
            {
                result = SimpleEnumWithMultipleAltIdsAndExplicitSingularName.First;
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
                case SimpleEnumWithMultipleAltIdsAndExplicitSingularName.First:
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