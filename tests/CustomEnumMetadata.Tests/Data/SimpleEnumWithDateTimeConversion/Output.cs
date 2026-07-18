#nullable enable

using System.Collections.Immutable;

[System.CodeDom.Compiler.GeneratedCode("{{GeneratorName}}", "{{GeneratorVersion}}")]
public static partial class SimpleEnumWithDateTimeConversionExtensions
{
    extension(SimpleEnumWithDateTimeConversion enumValue)
    {
        #region AssociatedDate Methods

        public bool TryGetAssociatedDate(out DateTime result)
        {
            switch (enumValue)
            {
                case SimpleEnumWithDateTimeConversion.Christmas:
                    result = new DateTime(639337536000000000L);
                    return true;
            }
            result = default;
            return false;
        }

        public DateTime GetAssociatedDateOrDefault(DateTime defaultValue = default) => TryGetAssociatedDate(enumValue, out var result)
            ? result
            : defaultValue;

        public DateTime GetAssociatedDate() => TryGetAssociatedDate(enumValue, out var result)
            ? result
            : throw new InvalidOperationException($"There is no AssociatedDate for the value '{enumValue}'");

        #endregion

    }
}