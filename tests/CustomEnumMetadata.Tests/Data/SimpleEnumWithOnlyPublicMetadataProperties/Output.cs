#nullable enable

using System.Collections.Immutable;

[System.CodeDom.Compiler.GeneratedCode("{{GeneratorName}}", "{{GeneratorVersion}}")]
public static partial class SimpleEnumWithOnlyPublicMetadataPropertiesExtensions
{
    extension(SimpleEnumWithOnlyPublicMetadataProperties enumValue)
    {
        #region Description Methods

        public bool TryGetDescription([System.Diagnostics.CodeAnalysis.NotNullWhen(true)] out string? result)
        {
            switch (enumValue)
            {
                case SimpleEnumWithOnlyPublicMetadataProperties.First:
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

        public string GetDescription() => TryGetDescription(enumValue, out var result)
            ? result
            : throw new InvalidOperationException($"There is no Description for the value '{enumValue}'");

        #endregion

    }
}