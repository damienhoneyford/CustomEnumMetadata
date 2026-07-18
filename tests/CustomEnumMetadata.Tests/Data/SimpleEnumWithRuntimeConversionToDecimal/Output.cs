#nullable enable

using System.Collections.Immutable;

[System.CodeDom.Compiler.GeneratedCode("{{GeneratorName}}", "{{GeneratorVersion}}")]
public static partial class SimpleEnumWithRuntimeConversionToDecimalExtensions
{
    extension(SimpleEnumWithRuntimeConversionToDecimal enumValue)
    {
        #region AssociatedValue Methods

        /// <summary>
        /// Attempts to get the metadata value 'AssociatedValue' for the current enumeration value
        /// </summary>
        /// <param name="result">
        /// Upon successful return, contains the metadata value 'AssociatedValue' for the current enumerated value
        /// </param>
        /// <returns>
        /// <see langword="true" /> if the current enumeration value has a metadata value, <see langword="false" /> otherwise
        /// </returns>
        public bool TryGetAssociatedValue(out decimal result)
        {
            switch (enumValue)
            {
                case SimpleEnumWithRuntimeConversionToDecimal.SweetOrSavouryTheyreSoTasty:
                    result = decimal.Parse("3.14159265359", System.Globalization.CultureInfo.CurrentCulture);
                    return true;
            }
            result = default;
            return false;
        }

        /// <summary>
        /// Retrieves the metadata value of 'AssociatedValue' for the current enumeration value
        /// or a default value if it is not present
        /// </summary>
        /// <param name="defaultValue">
        /// Specifies the value to return if the current enumeration value does not have the metadata
        /// value 'AssociatedValue'
        /// </param>
        /// <returns>
        /// The requested metadata value if available or the <paramref name="defaultValue" /> otherwise
        /// </returns>
        public decimal GetAssociatedValueOrDefault(decimal defaultValue = default) => TryGetAssociatedValue(enumValue, out var result)
            ? result
            : defaultValue;

        /// <summary>
        /// Retrieves the metadata value of 'AssociatedValue' for the current enumeration value
        /// </summary>
        /// <returns>The requested metadata value</returns>
        /// <exception cref="InvalidOperationException">
        /// If the metdata value is not present on the current enumeration value
        /// </exception>
        public decimal GetAssociatedValue() => TryGetAssociatedValue(enumValue, out var result)
            ? result
            : throw new InvalidOperationException($"There is no AssociatedValue for the value '{enumValue}'");

        #endregion

    }
}