using Microsoft.VisualStudio.TestPlatform.CoreUtilities.Extensions;
using Newtonsoft.Json.Linq;
using System.Reflection;
using static Dahonoss.CustomEnumMetadata.CustomEnumMetadataGenerator;

namespace Dahonoss.CustomEnumMetadata.Tests;

[AttributeUsage(AttributeTargets.Method, AllowMultiple = false)]
internal class GeneratorTestConversionTypesAttribute : Attribute, ITestDataSource
{
    private static readonly ILookup<MetadataDataType, object> s_sampleValues;

    static GeneratorTestConversionTypesAttribute()
    {
        IEnumerable<(MetadataDataType dataType, object value)> values =
        [
            (MetadataDataType.SystemDateOnly, new DateOnly(2026, 2, 28)), (MetadataDataType.SystemDateOnly, new DateOnly(2026, 12, 25)),
            (MetadataDataType.SystemDateTime, new DateTime(2026, 4, 13, 15, 12, 33)), (MetadataDataType.SystemDateTime, new DateTime(2026, 12, 24, 23, 59, 59)),
            (MetadataDataType.SystemDateTimeOffset, new DateTimeOffset(2026, 5, 1, 9, 39, 28, TimeSpan.Zero)), (MetadataDataType.SystemDateTimeOffset, DateTimeOffset.Now),
            (MetadataDataType.SystemDecimal, 126M), (MetadataDataType.SystemDecimal, 499_321.4388M), (MetadataDataType.SystemDecimal, 359_171_998.13929M),
            (MetadataDataType.SystemGuid, Guid.NewGuid()), (MetadataDataType.SystemGuid, Guid.NewGuid()),
            (MetadataDataType.SystemHalf, (Half)335F), (MetadataDataType.SystemHalf, (Half)976.629F),
            (MetadataDataType.SystemNetIpAddress, new System.Net.IPAddress([192, 168, 0, 1])), (MetadataDataType.SystemNetIpAddress, new System.Net.IPAddress([127, 0, 0, 1])),
            (MetadataDataType.SystemTimeOnly, new TimeOnly(13, 46, 21)), (MetadataDataType.SystemTimeOnly, new TimeOnly(5, 57, 21, 681)),
            (MetadataDataType.SystemTimeSpan, new TimeSpan(1, 23, 59, 59)), (MetadataDataType.SystemTimeSpan, new TimeSpan(12, 13, 14)),
        ];
        s_sampleValues = values.ToLookup(static t => t.dataType, static t => t.value);
    }

    public IEnumerable<object?[]> GetData(MethodInfo methodInfo)
    {
        var (templateInput, templateOutput) = GeneratorTestDataAttribute.GetData("SupportedDataTypes");

        foreach (var dataSample in s_sampleValues)
        {
            yield return GetFormattedScalarTestData(dataSample.Key, dataSample.First());

            yield return GetFormattedArrayTestData(dataSample.Key, false, dataSample);
        }

        object?[] GetFormattedScalarTestData(MetadataDataType dataType, object? value)
        {
            var typeName = GetTypeName(dataType);
            var input = templateInput
                .Replace("{{MetadataValueAttribute}}", $"[MetadataValueAttribute(Type = typeof({typeName}))]")
                .Replace("{{DataType}}", "string")
                .Replace("{{Value}}", FormatInputValue(value).AddDoubleQuote());

            var tryGetValueTypeNameAndModifier = "out " + typeName;
            var getValueOrDefaultTypeName = typeName;
            var getValueOrDefaultResultNullability = "";
            var getValueTypeName = typeName;

            if (!IsValueType(dataType))
            {
                var nullableAttribute = "[System.Diagnostics.CodeAnalysis.NotNullWhen(true)] ";
                var nullableAnnotation = "?";

                tryGetValueTypeNameAndModifier = $"{nullableAttribute}{tryGetValueTypeNameAndModifier}{nullableAnnotation}";
                getValueOrDefaultTypeName += nullableAnnotation;
                getValueOrDefaultResultNullability = "[return: System.Diagnostics.CodeAnalysis.NotNullIfNotNull(nameof(defaultValue))]";
            }

            var output = templateOutput!
                .Replace("{{TryGetValueDataTypeAndModifier}}", tryGetValueTypeNameAndModifier)
                .Replace("{{GetValueOrDefaultResultNullability}}", getValueOrDefaultResultNullability)
                .Replace("{{GetValueOrDefaultDataType}}", getValueOrDefaultTypeName)
                .Replace("{{GetValueDataType}}", getValueTypeName)
                .Replace("{{Value}}", FormatOutputValue(value));

            return [GetTypeName(dataType), input, output];
        }

        object?[] GetFormattedArrayTestData(MetadataDataType dataType, bool maybeNull, IEnumerable<object?> values)
        {
            var typeName = GetTypeName(dataType);
            var input = templateInput
                .Replace("{{MetadataValueAttribute}}", $"[MetadataValueAttribute(Type = typeof({typeName}))]")
                .Replace("{{DataType}}", "string[]")
                .Replace("{{Value}}", $"[{string.Join(", ", values.Select(static value => FormatInputValue(value).AddDoubleQuote()))}]");

            typeName = $"ImmutableArray<{typeName}>";
            var tryGetValueTypeNameAndModifier = $"out {typeName}";
            var getValueOrDefaultTypeName = typeName;
            var getValueTypeName = typeName;

            var output = templateOutput!
                .Replace("{{TryGetValueDataTypeAndModifier}}", tryGetValueTypeNameAndModifier)
                .Replace("{{GetValueOrDefaultResultNullability}}", "")
                .Replace("{{GetValueOrDefaultDataType}}", getValueOrDefaultTypeName)
                .Replace("{{GetValueDataType}}", getValueTypeName)
                .Replace("{{Value}}", $"[{string.Join(", ", values.Select(FormatOutputValue))}]");

            return [$"{GetTypeName(dataType)}[]", input, output];
        }
    }

    public string? GetDisplayName(MethodInfo methodInfo, object?[]? data)
    {
        if (data is null)
            return null;

        return $"Conversion Data Type Test for {data[0]}";
    }

    static string GetTypeName(MetadataDataType metadataDataType) => metadataDataType switch
    {
        MetadataDataType.SystemDateOnly => nameof(DateOnly),
        MetadataDataType.SystemDateTime => nameof(DateTime),
        MetadataDataType.SystemDateTimeOffset => nameof(DateTimeOffset),
        MetadataDataType.SystemDecimal => "decimal",
        MetadataDataType.SystemGuid => nameof(Guid),
        MetadataDataType.SystemHalf => nameof(Half),
        MetadataDataType.SystemNetIpAddress => $"{nameof(System)}.{nameof(System.Net)}.{nameof(System.Net.IPAddress)}",
        MetadataDataType.SystemTimeOnly => nameof(TimeOnly),
        MetadataDataType.SystemTimeSpan => nameof(TimeSpan),
        _ => throw new InvalidOperationException()
    };

    static string FormatInputValue(object? value) => value switch
    {
        null => "null",
        DateOnly dateOnly => dateOnly.ToString("O"),
        DateTime dateTime => dateTime.ToString("O"),
        DateTimeOffset dateTimeOffset => dateTimeOffset.ToString("O"),
        decimal dec => dec.ToString("R"),
        Guid guid => guid.ToString(),
        Half half => half.ToString("R"),
        System.Net.IPAddress ipAddress => ipAddress.ToString(),
        TimeOnly timeOnly => timeOnly.ToString("O"),
        TimeSpan timeTimeSpan => timeTimeSpan.ToString("c"),
        _ => throw new InvalidOperationException()
    };

    static string FormatOutputValue(object? value) => value switch
    {
        null => "null",
        DateOnly dateOnly => $"new DateOnly({dateOnly.Year}, {dateOnly.Month}, {dateOnly.Day})",
        DateTime dateTime => $"new DateTime({dateTime.Ticks}L)",
        DateTimeOffset dateTimeOffset => $"new DateTimeOffset({dateTimeOffset.Ticks}L, new TimeSpan({dateTimeOffset.Offset.Ticks}L))",
        decimal dec => $"{dec:R}M",
        Guid guid => $"new Guid([{string.Join(", ", guid.ToByteArray())}])",
        Half half => $"(Half){half:R}F",
        System.Net.IPAddress ipAddress => $"new System.Net.IPAddress([{string.Join(", ", ipAddress.GetAddressBytes())}])",
        TimeOnly timeOnly => $"new TimeOnly({timeOnly.Ticks}L)",
        TimeSpan timeSpan => $"new TimeSpan({timeSpan.Ticks}L)",
        _ => throw new InvalidOperationException()
    };

    static bool IsValueType(MetadataDataType metadataDataType) => metadataDataType switch
    {
        MetadataDataType.SystemNetIpAddress => false,
        _ => true
    };
}
