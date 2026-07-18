#nullable enable

using System;
using System.Collections.Generic;
using System.Collections.Immutable;

[System.CodeDom.Compiler.GeneratedCode("{{GeneratorName}}", "{{GeneratorVersion}}")]
public static partial class TestEnumExtensions
{
    extension(TestEnum enumValue)
    {
        #region ExternalValue Methods

        public bool TryGetExternalValue(out string? result)
        {
            switch (enumValue)
            {
                case TestEnum.First:
                    result = "Test!";
                    return true;
            }
            result = default;
            return false;
        }

        [return: System.Diagnostics.CodeAnalysis.NotNullIfNotNull(nameof(defaultValue))]
        public string? GetExternalValueOrDefault(string? defaultValue = default) => TryGetExternalValue(enumValue, out var result)
            ? result
            : defaultValue;

        public string GetExternalValue() => TryGetExternalValue(enumValue, out var result)
            ? result
            : throw new InvalidOperationException($"There is no ExternalValue for the value '{enumValue}'");

        #endregion

    }
}