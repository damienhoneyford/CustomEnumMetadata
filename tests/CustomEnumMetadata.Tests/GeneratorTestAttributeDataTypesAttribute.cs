using System.Reflection;
using static Dahonoss.CustomEnumMetadata.CustomEnumMetadataGenerator;

namespace Dahonoss.CustomEnumMetadata.Tests;

[AttributeUsage(AttributeTargets.Method, AllowMultiple = false)]
public class GeneratorTestAttributeDataTypesAttribute : Attribute, ITestDataSource
{
    private static readonly ILookup<MetadataDataType, object> s_sampleValues;
    private static readonly Dictionary<Type, string> s_inbuiltTypes;

    static GeneratorTestAttributeDataTypesAttribute()
    {
        IEnumerable<(MetadataDataType dataType, object value)> values =
        [
            (MetadataDataType.SystemBool, true), (MetadataDataType.SystemBool, false),
            (MetadataDataType.SystemByte, (byte)42), (MetadataDataType.SystemByte, (byte)99), (MetadataDataType.SystemByte, (byte)133), (MetadataDataType.SystemByte, (byte)229),
            (MetadataDataType.SystemChar, 'A'), (MetadataDataType.SystemChar, 'q'), (MetadataDataType.SystemChar, '@'),
            (MetadataDataType.SystemDouble, 129D), (MetadataDataType.SystemDouble, 99_228.993D), (MetadataDataType.SystemDouble, 576294.33729D),
            (MetadataDataType.SystemEnum, ConsoleColor.Red), (MetadataDataType.SystemEnum, ConsoleColor.Cyan), (MetadataDataType.SystemEnum, ConsoleColor.Green),
            (MetadataDataType.SystemInt16, (short)-4297), (MetadataDataType.SystemInt16, (short)13), (MetadataDataType.SystemInt16, (short)27692),
            (MetadataDataType.SystemInt32, -9_742_635), (MetadataDataType.SystemInt32, 74), (MetadataDataType.SystemInt32, 1_796_427_335),
            (MetadataDataType.SystemInt64, -4_988_427_650L), (MetadataDataType.SystemInt64, 179L), (MetadataDataType.SystemInt64, 74_970_427_775_998L),
            (MetadataDataType.SystemSingle, -53_371.391F), (MetadataDataType.SystemSingle, 232.001F), (MetadataDataType.SystemSingle, 1_974_321.60447F),
            (MetadataDataType.SystemString, "Test"), (MetadataDataType.SystemString, "Enum"), (MetadataDataType.SystemString, "Metadata"),
            (MetadataDataType.SystemType, typeof(string)), (MetadataDataType.SystemType, typeof(object)),
        ];
        s_sampleValues = values.ToLookup(static t => t.dataType, static t => t.value);

        s_inbuiltTypes = new()
        {
            { typeof(bool), "bool" },
            { typeof(byte), "byte" },
            { typeof(char), "char" },
            { typeof(double), "double" },
            { typeof(float), "float" },
            { typeof(short), "short" },
            { typeof(int), "int" },
            { typeof(long), "long" },
            { typeof(object), "object" },
            { typeof(string), "string" },
        };
    }

    public IEnumerable<object?[]> GetData(MethodInfo methodInfo)
    {
        var (templateInput, templateOutput) = GeneratorTestDataAttribute.GetData("SupportedDataTypes");

        foreach (var dataSample in s_sampleValues)
        {
            var typeName = dataSample.Key == MetadataDataType.SystemEnum
                ? dataSample.First()!.GetType().FullName!
                : GetTypeName(dataSample.Key);
            var isValueType = IsValueType(dataSample.Key);


            // Basic Attribute data type
            yield return GetFormattedScalarTestData(typeName, isValueType, false, dataSample.First(), GetTypeName(dataSample.Key));

            if (!isValueType)
            {
                // Do the nullable version of any reference types
                yield return GetFormattedScalarTestData(typeName, false, true, null, GetTypeName(dataSample.Key) + '?');
            }

            // Array of basic Attribute data type
            yield return GetFormattedArrayTestData(typeName, isValueType, false, false, dataSample, GetTypeName(dataSample.Key) + "[]");

            // Nullable Array, with null value
            yield return GetFormattedArrayTestData(typeName, isValueType, false, true, null, GetTypeName(dataSample.Key) + "[]?");

            if (!isValueType)
            {
                // Array of nullable reference types
                yield return GetFormattedArrayTestData(typeName, false, true, false, dataSample.Concat([null]), GetTypeName(dataSample.Key) + "?[]");
            }

            // Object-typed version of basic Attribute data type
            yield return GetFormattedScalarTestData("object", false, false, dataSample.First(), $"object containing {GetTypeName(dataSample.Key)}");

            // Object-typed version of Array of basic Attribute data type
            yield return GetFormattedScalarTestData(typeName, false, false, dataSample, $"object containing {GetTypeName(dataSample.Key)}[]", "object");

            // Object Array-typed version of Array of basic Attribute data type
            yield return GetFormattedArrayTestData("object", isValueType, false, false, dataSample, $"object[] containing {GetTypeName(dataSample.Key)}[]");
        }
        yield return GetFormattedScalarTestData("object", false, true, null, "object? (null)");

        yield return GetFormattedScalarTestData("ConsoleColor", false, false, Enumerable.Empty<object>(), $"object containing empty ConsoleColor[]", "object");

        yield return GetFormattedArrayTestData("object", false, true, true, null, "object?[]? (null)");

        object?[] GetFormattedScalarTestData(string typeName, bool isValueType, bool maybeNull, object? value, string description, string? actualTypeName = null)
        {
            actualTypeName ??= typeName;

            if (!isValueType && maybeNull)
            {
                typeName += '?';
                actualTypeName += '?';
            }
            var formattedValue = value switch
            {
                IEnumerable<object?> values => FormatValues(values, typeName),
                _ => FormatValue(value)
            };

            var input = templateInput
                .Replace("{{MetadataValueAttribute}}", string.Empty)
                .Replace("{{DataType}}", actualTypeName)
                .Replace("{{Value}}", formattedValue);

            formattedValue = value switch
            {
                IEnumerable<object?> values => $"ImmutableArray.Create<{GetTypeName(typeName)}>({FormatValues(values)})",
                _ => formattedValue
            };
            typeName = GetTypeName(actualTypeName);

            var tryGetValueTypeNameAndModifier = "out " + typeName;
            var getValueOrDefaultTypeName = typeName;
            var getValueOrDefaultResultNullability = "";
            var getValueTypeName = typeName;

            if (!isValueType)
            {
                var nullableAttribute = maybeNull
                    ? ""
                    : "[System.Diagnostics.CodeAnalysis.NotNullWhen(true)] ";
                var nullableAnnotation = maybeNull
                    ? ""
                    : "?";

                tryGetValueTypeNameAndModifier = $"{nullableAttribute}{tryGetValueTypeNameAndModifier}{nullableAnnotation}";
                getValueOrDefaultTypeName += nullableAnnotation;
                getValueOrDefaultResultNullability = "[return: System.Diagnostics.CodeAnalysis.NotNullIfNotNull(nameof(defaultValue))]";
            }
            var output = templateOutput!
                .Replace("{{TryGetValueDataTypeAndModifier}}", tryGetValueTypeNameAndModifier)
                .Replace("{{GetValueOrDefaultResultNullability}}", getValueOrDefaultResultNullability)
                .Replace("{{GetValueOrDefaultDataType}}", getValueOrDefaultTypeName)
                .Replace("{{GetValueDataType}}", getValueTypeName)
                .Replace("{{Value}}", formattedValue);

            return [description, input, output];
        }

        object?[] GetFormattedArrayTestData(string elementTypeName, bool isElementValueType, bool elementMaybeNull, bool maybeNull, IEnumerable<object?>? values, string description)
        {
            if (!isElementValueType && elementMaybeNull)
                elementTypeName += '?';

            var typeName = elementTypeName + "[]";
            if (maybeNull)
                typeName += '?';

            var formattedValues = FormatValues(values);

            var input = templateInput
                .Replace("{{MetadataValueAttribute}}", string.Empty)
                .Replace("{{DataType}}", typeName)
                .Replace("{{Value}}", formattedValues);

            typeName = $"ImmutableArray<{GetTypeName(elementTypeName)}>";
            var tryGetValueTypeNameAndModifier = "out " + typeName;
            var getValueOrDefaultTypeName = typeName;
            var getValueTypeName = typeName;

            var output = templateOutput!
                .Replace("{{TryGetValueDataTypeAndModifier}}", tryGetValueTypeNameAndModifier)
                .Replace("{{GetValueOrDefaultResultNullability}}", "")
                .Replace("{{GetValueOrDefaultDataType}}", getValueOrDefaultTypeName)
                .Replace("{{GetValueDataType}}", getValueTypeName)
                .Replace("{{Value}}", formattedValues);

            return [description, input, output];
        }
    }

    public string? GetDisplayName(MethodInfo methodInfo, object?[]? data)
    {
        if (data is null)
            return null;

        return $"Emits Correct Code for {data[0]}";
    }

    private static string GetTypeName(MetadataDataType dataType) => dataType switch
    {
        MetadataDataType.SystemBool => "bool",
        MetadataDataType.SystemByte => "byte",
        MetadataDataType.SystemChar => "char",
        MetadataDataType.SystemDouble => "double",
        MetadataDataType.SystemEnum => "System.Enum",
        MetadataDataType.SystemInt16 => "short",
        MetadataDataType.SystemInt32 => "int",
        MetadataDataType.SystemInt64 => "long",
        MetadataDataType.SystemObject => "object",
        MetadataDataType.SystemSingle => "float",
        MetadataDataType.SystemString => "string",
        MetadataDataType.SystemType => "System.Type",
        _ => string.Empty
    };

    private static string GetTypeName(string typeName)
    {
        var lastSeparator = typeName.LastIndexOf('.');
        if (lastSeparator == -1)
            return typeName;

        var ns = typeName[0..lastSeparator];
        var tn = typeName[(lastSeparator + 1)..];

        return ns switch
        {
            { Length: 0 } => tn,
            "System" => tn,
            "System.Collections.Generic" => tn,
            "System.Collections.Immutable" => tn,
            _ => typeName
        };
    }

    private static string GetTypeName(Type type)
    {
        if (s_inbuiltTypes.TryGetValue(type, out var typeName))
            return typeName;

        return type.Namespace switch
        {
            null => type.Name,
            "System" => type.Name,
            "System.Collections.Generic" => type.Name,
            "System.Collections.Immutable" => type.Name,
            var ns => $"{ns}.{type.Name}",
        };
    }

    private static string FormatValue(object? value) => value switch
    {
        null => "null",
        bool boolValue => boolValue ? "true" : "false",
        byte byteValue => $"(byte){byteValue}",
        char charValue => $"'{charValue}'",
        double doubleValue => $"{doubleValue}D",
        Enum enumValue => $"({GetTypeName(enumValue.GetType())}){Convert.ToInt64(enumValue)}",
        short shortValue => $"(short){shortValue}",
        int intValue => intValue.ToString(),
        long longValue => $"{longValue}L",
        float singleValue => $"{singleValue}F",
        string stringValue => $"\"{stringValue}\"",
        Type type => $"typeof({GetTypeName(type)})",
        _ => throw new InvalidOperationException()
    };

    private static string FormatValues(IEnumerable<object?>? values, string? explicitArrayTypeName = null)
    {
        if (values is null)
            return "null";

        if (explicitArrayTypeName is null)
            return $"[{string.Join(", ", values.Select(FormatValue))}]";
        else
            return $"new {explicitArrayTypeName}[] {{{string.Join(", ", values.Select(FormatValue))}}}";
    }

    private static bool IsValueType(MetadataDataType dataType) => dataType switch
    {
        MetadataDataType.SystemObject or
        MetadataDataType.SystemString or
        MetadataDataType.SystemType => false,
        _ => true
    };
}
