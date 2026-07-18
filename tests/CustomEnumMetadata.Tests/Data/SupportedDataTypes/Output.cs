#nullable enable

using System.Collections.Immutable;

[System.CodeDom.Compiler.GeneratedCode("{{GeneratorName}}", "{{GeneratorVersion}}")]
public static partial class SimpleEnumToTestDataTypeExtensions
{
    extension(SimpleEnumToTestDataType enumValue)
    {
        #region Value Methods

        public bool TryGetValue({{TryGetValueDataTypeAndModifier}} result)
        {
            switch (enumValue)
            {
                case SimpleEnumToTestDataType.First:
                    result = {{Value}};
                    return true;
            }
            result = default;
            return false;
        }

        {{GetValueOrDefaultResultNullability}}
        public {{GetValueOrDefaultDataType}} GetValueOrDefault({{GetValueOrDefaultDataType}} defaultValue = default) => TryGetValue(enumValue, out var result)
            ? result
            : defaultValue;

        public {{GetValueDataType}} GetValue() => TryGetValue(enumValue, out var result)
            ? result
            : throw new InvalidOperationException($"There is no Value for the value '{enumValue}'");

        #endregion

    }
}