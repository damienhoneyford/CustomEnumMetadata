using Dahonoss.CustomEnumMetadata.Extensions;
using Dahonoss.CustomEnumMetadata.Infrastructure;
using Microsoft.CodeAnalysis;
using System.CodeDom.Compiler;
using System.Diagnostics.CodeAnalysis;

namespace Dahonoss.CustomEnumMetadata;

public partial class CustomEnumMetadataGenerator
{
    private class Emitter : IDisposable
    {
        private const string NotNullWhenTrueParamModifier = "[System.Diagnostics.CodeAnalysis.NotNullWhen(true)] out";
        private const string NotNullIfNotNullForDefaultValue = "[return: System.Diagnostics.CodeAnalysis.NotNullIfNotNull(nameof(defaultValue))]";

        private readonly EnumSpec _enumModel;
        private readonly KnownTypes _knownTypes;
        private readonly StringWriter _stringWriter;
        private readonly IndentedTextWriter _codeWriter;
        private string? _sharedConversionCultureName = null;

        private Emitter(EnumSpec enumModel, KnownTypes knownTypes)
        {
            _enumModel = enumModel;
            _knownTypes = knownTypes;
            _stringWriter = new StringWriter();
            _codeWriter = new IndentedTextWriter(_stringWriter);
            _codeWriter.SetGlobalNamespaces(knownTypes.GlobalUsings.AsImmutableArray());
        }

        public void Dispose()
        {
            _codeWriter.Dispose();
            _stringWriter.Dispose();
        }

        public static string EmitExtensionClass(EnumSpec enumModel, KnownTypes knownTypes)
        {
            using var emitter = new Emitter(enumModel, knownTypes);

            return emitter.EmitExtensionClass();
        }

        private string EmitExtensionClass()
        {
            _codeWriter.WriteLine("#nullable enable");
            _codeWriter.WriteLine();
            _codeWriter.ImportNamespace("System");
            _codeWriter.ImportNamespace("System.Collections.Generic");
            _codeWriter.ImportNamespace("System.Collections.Immutable");
            _codeWriter.WriteLine();

            var namespaceName = _enumModel.TypeName.GetNamespaceName(omitGlobalNamespace: true);

            if (namespaceName is not null)
            {
                _codeWriter.WriteNamespaceStatement(namespaceName);
                _codeWriter.WriteLine();
            }
            _codeWriter.WritePreformattedLine($"[System.CodeDom.Compiler.GeneratedCode(\"{GeneratorName}\", \"{GeneratorVersion}\")]");
            _codeWriter.WritePreformattedLine($"{_enumModel.Accessibility} static partial class {_enumModel.TypeName.GetSafeTypeName(suffix: "Extensions")}");
            using (_codeWriter.WriteBlock(includeEndingNewLine: false))
            {
                var distinctCultureNames = _enumModel
                    .Members
                    .SelectMany(static m => m.Metadata)
                    .Where(static md => md.HasRuntimeConversion)
                    .Select(static md => md.CultureName)
                    .Distinct()
                    .ToArray();

                if (distinctCultureNames.Length == 1 && distinctCultureNames[0] is not null)
                {
                    _sharedConversionCultureName = distinctCultureNames[0];
                    _codeWriter.WritePreformattedLine($"private static readonly System.Globalization.CultureInfo _conversionCulture = System.Globalization.CultureInfo.GetCultureInfo(\"{_sharedConversionCultureName}\");");
                    _codeWriter.WriteEmptyLine();
                }
                var genericTypeParams = string.Join(", ", _enumModel.TypeName.GetAllGenericTypeParameters());
                if (genericTypeParams.Length == 0)
                    genericTypeParams = " ";
                else
                    genericTypeParams = $"<{genericTypeParams}>";

                _codeWriter.WritePreformattedLine($"extension{genericTypeParams}({_enumModel.TypeName} enumValue)");
                using (_codeWriter.WriteBlock())
                {
                    if (_enumModel.IncludeStandardEnumMethods)
                    {
                        EmitStandardEnumMethods();
                    }

                    EmitMetadataMethods();
                }
            }
            return _stringWriter.ToString();
        }

        private void EmitMetadataMethods()
        {
            var metadataValues = _enumModel
                .Members
                .SelectMany(static member => member.Metadata.Select(metadata => (member, metadata)));

            var metadataGroupedByNameAndType = from t in metadataValues
                                               group t by (t.metadata.Name, t.metadata.AlternateName, t.metadata.TypeName);

            foreach (var metadataNameAndType in metadataGroupedByNameAndType)
            {
                if (metadataNameAndType.Key.TypeName is null)
                    continue;

                _codeWriter.WritePreformattedLine($"#region {metadataNameAndType.Key.Name} Methods");
                _codeWriter.WriteEmptyLine();

                var metadataName = metadataNameAndType.Key.Name;
                bool isArray = metadataNameAndType.Key.TypeName.IsArray;

                // Make any Array types in to ImmutableArrays
                var baseTypeName = isArray
                    ? _knownTypes.ImmutableArray.MakeGenericTypeName(metadataNameAndType.Key.TypeName.ElementTypeName!)
                    : metadataNameAndType.Key.TypeName;

                var isValueType = baseTypeName.IsValueType;
                var isReferenceType = baseTypeName.IsReferenceType;
                var nullableAnnotation = metadataNameAndType.Key.TypeName.NullableAnnotation;
                bool isAltId = false;
                var memberMetadata = metadataNameAndType
                    .Select(t =>
                    {
                        // Individual usage sites can remove this flag, e.g. if a value already exists,
                        // so it's done as an aggregate rather than as part of the grouping
                        if ((t.metadata.Flags & EnumMemberMetadataFlags.IsAlternateId) == EnumMemberMetadataFlags.IsAlternateId)
                            isAltId = true;
                        return t;
                    }).ToArray();

                var typeName = isValueType
                    ? baseTypeName
                    : baseTypeName.MakeNullable(true);
                
                if (!isAltId || isArray)
                {
                    // Rules for emitting the NotNullWhenAttribute:
                    //   1. Value Types should _never_ include it
                    //   2. Reference Types should only include it if the declaration originated from
                    //      a nullable-aware context AND has no nullable annotation (explictly not nullable)

                    var paramModifier = (isValueType || !(isReferenceType && _knownTypes.NullableContextOptions.AnnotationsEnabled() && nullableAnnotation != NullableAnnotation.Annotated))
                        ? "out"
                        : NotNullWhenTrueParamModifier;

                    _codeWriter.WritePreformattedLine($$"""
                        /// <summary>
                        /// Attempts to get the metadata value '{{metadataName}}' for the current enumeration value
                        /// </summary>
                        /// <param name="result">
                        /// Upon successful return, contains the metadata value '{{metadataName}}' for the current enumerated value
                        /// </param>
                        /// <returns>
                        /// <see langword="true" /> if the current enumeration value has a metadata value, <see langword="false" /> otherwise
                        /// </returns>
                        {{_enumModel.Accessibility}} bool TryGet{{metadataName}}({{paramModifier}} {{typeName}} result)
                        """);   
                    using (_codeWriter.WriteBlock())
                    {
                        _codeWriter.WriteLine("switch (enumValue)");
                        using (_codeWriter.WriteBlock())
                        {
                            foreach (var (member, metadata) in memberMetadata)
                            {
                                if (metadata.OutputDataType == MetadataDataType.Unsupported)
                                    continue;

                                _codeWriter.WritePreformattedLine($"case {_enumModel.TypeName}.{member.Name}:");
                                using (_codeWriter.IndentBlock())
                                {
                                    _codeWriter.Write("result = ");
                                    WriteMetadataValue(metadata);
                                    _codeWriter.WriteLine(';');
                                    _codeWriter.WriteLine("return true;");
                                }
                            }
                        }
                        _codeWriter.WriteLine("result = default;");
                        _codeWriter.WriteLine("return false;");
                    }
                    _codeWriter.WriteEmptyLine();

                    var tryGetMetadataValue = $"TryGet{metadataName}(enumValue, out var result)";

                    _codeWriter.WritePreformattedLine($$"""
                        /// <summary>
                        /// Retrieves the metadata value of '{{metadataName}}' for the current enumeration value
                        /// or a default value if it is not present
                        /// </summary>
                        /// <param name="defaultValue">
                        /// Specifies the value to return if the current enumeration value does not have the metadata
                        /// value '{{metadataName}}'
                        /// </param>
                        /// <returns>
                        /// The requested metadata value if available or the <paramref name="defaultValue" /> otherwise
                        /// </returns>
                        """);

                    if (typeName.IsReferenceType)
                    {
                        _codeWriter.WriteLine(NotNullIfNotNullForDefaultValue);
                    }
                    _codeWriter.WritePreformattedLine($$"""
                        {{_enumModel.Accessibility}} {{typeName}} Get{{metadataName}}OrDefault({{typeName}} defaultValue = default) => {{tryGetMetadataValue}}
                            ? result
                            : defaultValue;
                        """);
                    _codeWriter.WriteEmptyLine();

                    typeName = baseTypeName;

                    _codeWriter.WritePreformattedLine($$"""
                        /// <summary>
                        /// Retrieves the metadata value of '{{metadataName}}' for the current enumeration value
                        /// </summary>
                        /// <returns>The requested metadata value</returns>
                        /// <exception cref="InvalidOperationException">
                        /// If the metdata value is not present on the current enumeration value
                        /// </exception>
                        {{_enumModel.Accessibility}} {{typeName}} Get{{metadataName}}() => {{tryGetMetadataValue}}
                            ? result
                            : throw new InvalidOperationException($"There is no {{metadataName}} for the value '{enumValue}'");
                        """);
                    _codeWriter.WriteEmptyLine();
                }
                if (isAltId)
                {
                    string singularAltIdName;
                    string pluralAltIdName;

                    if (metadataNameAndType.Key.TypeName.IsArray)
                    {
                        singularAltIdName = metadataNameAndType.Key.AlternateName;
                        pluralAltIdName = metadataNameAndType.Key.Name;
                    }
                    else
                    {
                        singularAltIdName = metadataNameAndType.Key.Name;
                        pluralAltIdName = metadataNameAndType.Key.AlternateName;
                    }
                    EmitAlternateIdMethods(singularAltIdName, pluralAltIdName, metadataNameAndType);
                }
                _codeWriter.WriteLine("#endregion");
                _codeWriter.WriteEmptyLine();
            }

            void WriteMetadataValue(EnumMemberMetadata metadataValue)
            {
                if (metadataValue.IsNull)
                {
                    WriteNullValue((object?)null, _codeWriter);
                    return;
                }
                switch (metadataValue.OutputDataType)
                {
                    case MetadataDataType.SystemBool:
                        WriteValue<bool>(metadataValue, WriteBoolValue);
                        break;
                    case MetadataDataType.SystemByte:
                        WriteValue<byte>(metadataValue, WriteByteValue);
                        break;
                    case MetadataDataType.SystemChar:
                        WriteValue<char>(metadataValue, WriteCharValue);
                        break;
                    case MetadataDataType.SystemDateOnly:
                        WriteValue<DateTime>(metadataValue, WriteDateOnlyValue);
                        break;
                    case MetadataDataType.SystemDateTime:
                        WriteValue<DateTime>(metadataValue, WriteDateTimeValue);
                        break;
                    case MetadataDataType.SystemDateTimeOffset:
                        WriteValue<DateTimeOffset>(metadataValue, WriteDateTimeOffsetValue);
                        break;
                    case MetadataDataType.SystemDecimal:
                        WriteValue<decimal>(metadataValue, WriteDecimalValue);
                        break;
                    case MetadataDataType.SystemDouble:
                        WriteValue<double>(metadataValue, WriteDoubleValue);
                        break;
                    case MetadataDataType.SystemGuid:
                        WriteValue<Guid>(metadataValue, WriteGuidValue);
                        break;
                    case MetadataDataType.SystemHalf:
                        WriteValue<float>(metadataValue, WriteHalfValue);
                        break;
                    case MetadataDataType.SystemEnum:
                        WriteValue<EnumValue>(metadataValue, WriteEnumValue);
                        break;
                    case MetadataDataType.SystemInt16:
                        WriteValue<short>(metadataValue, WriteInt16Value);
                        break;
                    case MetadataDataType.SystemInt32:
                        WriteValue<int>(metadataValue, WriteInt32Value);
                        break;
                    case MetadataDataType.SystemInt64:
                        WriteValue<long>(metadataValue, WriteInt64Value);
                        break;
                    case MetadataDataType.SystemIParsable:
                        WriteValue<string?>(metadataValue, WriteIParsableValue);
                        break;
                    case MetadataDataType.SystemNetIpAddress:
                        WriteValue<System.Net.IPAddress>(metadataValue, WriteSystemNetIpAddressValue);
                        break;
                    case MetadataDataType.SystemObject when metadataValue.IsArray:
                        WriteArrayValues(metadataValue.As<object?>()!.Values, metadataValue, WriteDynamicValue);
                        break;
                    case MetadataDataType.SystemSByte:
                        WriteValue<sbyte>(metadataValue, WriteSByteValue);
                        break;
                    case MetadataDataType.SystemSingle:
                        WriteValue<float>(metadataValue, WriteSingleValue);
                        break;
                    case MetadataDataType.SystemString:
                        WriteValue<string?>(metadataValue, WriteStringValue);
                        break;
                    case MetadataDataType.SystemTimeOnly:
                        WriteValue<DateTime>(metadataValue, WriteTimeOnlyValue);
                        break;
                    case MetadataDataType.SystemTimeSpan:
                        WriteValue<TimeSpan>(metadataValue, WriteTimeSpanValue);
                        break;
                    case MetadataDataType.SystemType:
                        WriteValue<TypeName?>(metadataValue, WriteTypeValue);
                        break;
                    case MetadataDataType.SystemUInt16:
                        WriteValue<ushort>(metadataValue, WriteUInt16Value);
                        break;
                    case MetadataDataType.SystemUInt32:
                        WriteValue<uint>(metadataValue, WriteUInt32Value);
                        break;
                    case MetadataDataType.SystemUInt64:
                        WriteValue<ulong>(metadataValue, WriteUInt64Value);
                        break;
                }

                void WriteValue<TValue>(EnumMemberMetadata metadata, Action<TValue, Metadata, IndentedTextWriter> scalarWriter)
                {
                    if (metadata.OutputDataType == MetadataDataType.Unsupported)
                        return;

                    var typedMetadata = metadata.As<TValue>();

                    if (typedMetadata is null || typedMetadata.IsNull)
                        WriteNullValue<object>(null, _codeWriter);
                    else if (typedMetadata.IsArray)
                        WriteArrayValues(typedMetadata.Values, typedMetadata, scalarWriter);
                    else
                        scalarWriter(typedMetadata.Value, typedMetadata, _codeWriter);
                }
            }
        }

        private void EmitAlternateIdMethods(string singularAltIdName, string pluralAltIdName, IEnumerable<(EnumMemberSpec member, EnumMemberMetadata metadata)> altIdValues)
        {
            // static ImmutableArray<string> GetAll{pluralAltIdName}()
            _codeWriter.WritePreformattedLine($$"""
                /// <summary>
                /// Gets all '{{singularAltIdName}}' Alternative Identifiers as an array
                /// </summary>
                /// <returns>
                /// An array of zero, one or more '{{singularAltIdName}}' Alternative Identifiers
                /// </returns>
                {{_enumModel.Accessibility}} static ImmutableArray<string> GetAll{{pluralAltIdName}}() =>
                """);
            using (_codeWriter.WriteBlock('[', ']', true, true))
            {
                foreach (var (_, metadata) in altIdValues)
                {
                    var altIdMetadata = metadata.As<string>()!;

                    if (!altIdMetadata.IsArray)
                    {
                        _codeWriter.WriteAsString(altIdMetadata.Value!);
                        _codeWriter.WriteLine(',');
                        continue;
                    }
                    foreach (var altId in altIdMetadata.Values)
                    {
                        _codeWriter.WriteAsString(altId!);
                        _codeWriter.WriteLine(',');
                    }
                }
            }
            _codeWriter.WriteEmptyLine();

            // bool TryGet{singularAltIdName}(out string?)
            _codeWriter.WritePreformattedLine($$"""
                /// <summary>
                /// Attempts to get the Primary Alternative Identifier '{{singularAltIdName}}' for the current enumeration value
                /// </summary>
                /// <param name="result">
                /// Upon successful return, contains the Alternative Identifier '{{singularAltIdName}}' for the current enumeration value
                /// </param>
                /// <returns>
                /// <see langword="true" /> if the current enumeration value has an Alternative Identifier, <see langword="false" /> otherwise
                /// </returns>
                {{_enumModel.Accessibility}} bool TryGet{{singularAltIdName}}({{NotNullWhenTrueParamModifier}} string? result)
                """);

            using (_codeWriter.WriteBlock())
            {
                _codeWriter.WriteLine("switch (enumValue)");
                using (_codeWriter.WriteBlock())
                {
                    foreach (var (member, metadata) in altIdValues)
                    {
                        var altId = GetAltId(metadata.As<string>()!);
                        _codeWriter.WritePreformattedLine($$"""
                            case {{_enumModel.TypeName}}.{{member.Name}}:
                                result = "{{altId}}";
                                return true;
                            """);
                    }
                }
                _codeWriter.WriteLine("result = default;");
                _codeWriter.WriteLine("return false;");
            }
            _codeWriter.WriteEmptyLine();

            // string? Get{singularAltIdName}OrDefault(string?)
            _codeWriter.WritePreformattedLine($$"""
                /// <summary>
                /// Retrieves the Primary Alternative Identifier '{{singularAltIdName}}' for the current enumeration value
                /// or a default value if it is not present
                /// </summary>
                /// <param name="defaultValue">
                /// Specifies the value to return if the current enumeration value does not have the Alternative
                /// Identifier '{{singularAltIdName}}'
                /// </param>
                /// <returns>
                /// The requested Alternative Identifier if available or the <paramref name="defaultValue" /> otherwise
                /// </returns>
                {{NotNullIfNotNullForDefaultValue}}
                {{_enumModel.Accessibility}} string? Get{{singularAltIdName}}OrDefault(string? defaultValue) => enumValue.TryGet{{singularAltIdName}}(out var result)
                    ? result
                    : defaultValue;
                """);
            _codeWriter.WriteEmptyLine();

            // string Get{singularAltIdName}()
            _codeWriter.WritePreformattedLine($$"""
                /// <summary>
                /// Retrieves the Primary Alternative Identifier '{{singularAltIdName}}' for the current enumeration value
                /// </summary>
                /// <returns>The Primary Alternative Identifier for the current enumeration value</returns>
                /// <exception cref="InvalidOperationException">
                /// If the Alternative Identifier is not present on the current enumeration value
                /// </exception>
                {{_enumModel.Accessibility}} string Get{{singularAltIdName}}() => enumValue.TryGet{{singularAltIdName}}(out var result)
                    ? result
                    : throw new InvalidOperationException($"There is no {{singularAltIdName}} for the value '{enumValue}'");
                """);
            _codeWriter.WriteEmptyLine();

            var parseMethodName = $"Parse{singularAltIdName}";
            var tryParseMethodName = $"Try{parseMethodName}";

            // {enumType} Parse{singularAltIdName}(string?)
            _codeWriter.WritePreformattedLine($$"""
                /// <summary>
                /// Looks up an enumeration value using an '{{singularAltIdName}}'
                /// </summary>
                /// <param name="value">Specifies the '{{singularAltIdName}}' value to parse</param>
                /// <remarks>🛈 A case-sensitive lookup is used to find the enumeration value</remarks>
                /// <returns>The <see cref="{{_enumModel.TypeName}}" /> value identified by <paramref name="value" /></returns>
                /// <exception cref="ArgumentException">If no enumeration value matched the given <paramref name="value" /></exception>
                {{_enumModel.Accessibility}} static {{_enumModel.TypeName}} {{parseMethodName}}(string? value) => {{parseMethodName}}(value, false);
                """);
            _codeWriter.WriteEmptyLine();

            // {enumType} Parse{singularAltIdName}(string?, bool)
            _codeWriter.WritePreformattedLine($$"""
                /// <summary>
                /// Looks up an enumeration value using an '{{singularAltIdName}}'
                /// </summary>
                /// <param name="value">Specifies the '{{singularAltIdName}}' value to parse</param>
                /// <param name="ignoreCase">Specifies whether to use a case-insensitive lookup</param>
                /// <returns>
                /// The <see cref="{{_enumModel.TypeName}}" /> value identified by <paramref name="value" />
                /// </returns>
                /// <exception cref="ArgumentException">
                /// If no enumeration value matched the given <paramref name="value" />
                /// </exception>
                {{_enumModel.Accessibility}} static {{_enumModel.TypeName}} {{parseMethodName}}(string? value, bool ignoreCase)
                {
                    if ({{tryParseMethodName}}(value, ignoreCase, out var result))
                        return result;

                    throw new ArgumentException($"The {{singularAltIdName}} '{value}' is not valid for this enumeration", nameof(value));
                }
                """);
            _codeWriter.WriteEmptyLine();

            // {enumType} Parse{singularAltIdName}OrDefault(string?, {enumType})
            _codeWriter.WritePreformattedLine($$"""
                /// <summary>
                /// Looks up an enumeration value using an '{{singularAltIdName}}', returning
                /// <paramref name="defaultValue"/> if not found
                /// </summary>
                /// <param name="value">Specifies the '{{singularAltIdName}}' value to parse</param>
                /// <param name="defaultValue">
                /// Specifies the value to return when a matching enumerated value could not be found
                /// </param>
                /// <remarks>🛈 A case-sensitive lookup is used to find the enumeration value</remarks>
                /// <returns>
                /// The <see cref="{{_enumModel.TypeName}}" /> value identified by <paramref name="value" />
                /// or <paramref name="defaultValue"/> if it was not found
                /// </returns>
                {{_enumModel.Accessibility}} static {{_enumModel.TypeName}} {{parseMethodName}}OrDefault(string? value, {{_enumModel.TypeName}} defaultValue) => {{parseMethodName}}OrDefault(value, false, defaultValue);
                """);
            _codeWriter.WriteEmptyLine();

            // {enumType} Parse{singularAltIdName}OrDefault(string?, bool, {enumType})
            _codeWriter.WritePreformattedLine($$"""
                /// <summary>
                /// Looks up an enumeration value using an '{{singularAltIdName}}', returning
                /// <paramref name="defaultValue"/> if not found
                /// </summary>
                /// <param name="value">Specifies the '{{singularAltIdName}}' value to parse</param>
                /// <param name="ignoreCase">Specifies whether to use a case-insensitive lookup</param>
                /// <param name="defaultValue">
                /// Specifies the value to return when a matching enumerated value could not be found
                /// </param>
                /// <returns>
                /// The <see cref="{{_enumModel.TypeName}}" /> value identified by <paramref name="value" />
                /// or <paramref name="defaultValue"/> if it was not found
                /// </returns>
                {{_enumModel.Accessibility}} static {{_enumModel.TypeName}} {{parseMethodName}}OrDefault(string? value, bool ignoreCase, {{_enumModel.TypeName}} defaultValue)
                {
                    if ({{tryParseMethodName}}(value, ignoreCase, out var result))
                        return result;

                    return defaultValue;
                }
                """);
            _codeWriter.WriteEmptyLine();

            // {enumType} Parse{singularAltIdName}(ReadOnlySpan<char>)
            _codeWriter.WritePreformattedLine($$"""
                /// <inheritdoc cref="{{parseMethodName}}(string?)" />
                {{_enumModel.Accessibility}} static {{_enumModel.TypeName}} {{parseMethodName}}(ReadOnlySpan<char> value) => {{parseMethodName}}(value, false);
                """);
            _codeWriter.WriteEmptyLine();

            // {enumType} Parse{singularAltIdName}(ReadOnlySpan<char>, bool)
            _codeWriter.WritePreformattedLine($$"""
                /// <inheritdoc cref="{{parseMethodName}}(string?, bool)" />
                {{_enumModel.Accessibility}} static {{_enumModel.TypeName}} {{parseMethodName}}(ReadOnlySpan<char> value, bool ignoreCase)
                {
                    if ({{tryParseMethodName}}(value, ignoreCase, out var result))
                        return result;

                    throw new ArgumentException($"The value '{value}' is not valid for this enumeration", nameof(value));
                }
                """);
            _codeWriter.WriteEmptyLine();

            // {enumType} Parse{singularAltIdName}OrDefault(ReadOnlySpan<char>, {enumType})
            _codeWriter.WritePreformattedLine($$"""
                /// <inheritdoc cref="{{parseMethodName}}(string?, {{_enumModel.TypeName}})" />
                {{_enumModel.Accessibility}} static {{_enumModel.TypeName}} {{parseMethodName}}OrDefault(ReadOnlySpan<char> value, {{_enumModel.TypeName}} defaultValue) => {{parseMethodName}}OrDefault(value, false, defaultValue);
                """);
            _codeWriter.WriteEmptyLine();

            // {enumType} Parse{singularAltIdName}OrDefault(ReadOnlySpan<char>, bool, {enumType})
            _codeWriter.WritePreformattedLine($$"""
                /// <inheritdoc cref="{{parseMethodName}}(ReadOnlySpan<char>, bool, {{_enumModel.TypeName}})" />
                {{_enumModel.Accessibility}} static {{_enumModel.TypeName}} {{parseMethodName}}OrDefault(ReadOnlySpan<char> value, bool ignoreCase, {{_enumModel.TypeName}} defaultValue)
                {
                    if ({{tryParseMethodName}}(value, ignoreCase, out var result))
                        return result;

                    return defaultValue;
                }
                """);
            _codeWriter.WriteEmptyLine();

            // bool TryParse{singularAltIdName}(string, out {enumType})
            _codeWriter.WritePreformattedLine($$"""
                /// <summary>
                /// Attempts to look up an enumeration value using a '{{singularAltIdName}}'
                /// </summary>
                /// <param name="value">Specifies the '{{singularAltIdName}}' value to parse</param>
                /// <param name="result">
                /// Upon successful return, contains the enumeration value associated with <paramref name="value" />
                /// </param>
                /// <remarks>🛈 A case-sensitive lookup is used to find the enumeration value</remarks>
                /// <returns>
                /// <see langword="true" /> if the enumeration value was found, <see langword="false" /> otherwise
                /// </returns>
                {{_enumModel.Accessibility}} static bool {{tryParseMethodName}}(string? value, out {{_enumModel.TypeName}} result) => {{tryParseMethodName}}(value, false, out result);
                """);
            _codeWriter.WriteEmptyLine();

            // bool TryParse{singularAltIdName}(string, bool, out {enumType})
            _codeWriter.WritePreformattedLine($$"""
                /// <summary>
                /// Attempts to look up an enumeration value using a '{{singularAltIdName}}'
                /// </summary>
                /// <param name="value">Specifies the '{{singularAltIdName}}' value to parse</param>
                /// <param name="ignoreCase">Specifies whether to use a case-insensitive lookup</param>
                /// <param name="result">
                /// Upon successful return, contains the enumeration value associated with <paramref name="value" />
                /// </param>
                /// <returns>
                /// <see langword="true" /> if the enumeration value was found, <see langword="false" /> otherwise
                /// </returns>
                {{_enumModel.Accessibility}} static bool {{tryParseMethodName}}(string? value, bool ignoreCase, out {{_enumModel.TypeName}} result)
                {
                    result = default;
                    if (value is null)
                        return false;

                    return {{tryParseMethodName}}(value.AsSpan(), ignoreCase, out result);
                }
                """);
            _codeWriter.WriteEmptyLine();

            // bool TryParse{singularAltIdName}(ReadOnlySpan<char>, out {enumType})
            _codeWriter.WritePreformattedLine($$"""
                /// <inheritdoc cref="{{tryParseMethodName}}(string, out {{_enumModel.TypeName}})" />
                {{_enumModel.Accessibility}} static bool {{tryParseMethodName}}(ReadOnlySpan<char> value, out {{_enumModel.TypeName}} result) => {{tryParseMethodName}}(value, false, out result);
                """);
            _codeWriter.WriteEmptyLine();

            // bool TryParse{singularAltIdName}(ReadOnlySpan<char>, bool, out {enumType})
            _codeWriter.WritePreformattedLine($$"""
                /// <inheritdoc cref="{{tryParseMethodName}}(string, bool, out {{_enumModel.TypeName}})" />
                {{_enumModel.Accessibility}} static bool {{tryParseMethodName}}(ReadOnlySpan<char> value, bool ignoreCase, out {{_enumModel.TypeName}} result)
                """);

            using (_codeWriter.WriteBlock())
            {
                var memberAltIds = altIdValues
                    .SelectMany(static t => ExpandAltIds(t.member, t.metadata.As<string>()!))
                    .ToArray();

                _codeWriter.WritePreformattedLine("""
                    result = default;

                    if (value.Length == 0)
                        return false;

                    switch (value)
                    """);
                using (_codeWriter.WriteBlock())
                {
                    var altIdByMember = from t in memberAltIds
                                        group t.altId
                                        by t.member.Name;

                    foreach (var groupedAltIds in altIdByMember)
                    {
                        foreach (var altId in groupedAltIds)
                        {
                            _codeWriter.WritePreformattedLine($"case \"{altId}\":");
                        }
                        using (_codeWriter.IndentBlock())
                        {
                            _codeWriter.WritePreformattedLine($$"""
                                result = {{_enumModel.TypeName}}.{{groupedAltIds.Key}};
                                return true;
                                """);
                        }
                    }
                }
                _codeWriter.WriteLines("if (!ignoreCase)", "return false;");
                _codeWriter.WriteEmptyLine();

                var altIdByFirstChar = (from t in memberAltIds
                                        where t.altId.Length > 0 && t.altId.HasOneOrMoreLetters()
                                        group (t.member.Name, AltId: t.altId)
                                        by t.altId[0]).ToArray();

                if (altIdByFirstChar.Length == memberAltIds.Length)
                {
                    // Reducing won't work so just output a series of 'if' statements instead

                    foreach (var (member, altId) in memberAltIds)
                    {
                        WriteEqualityCheckForAltId(altId, member.Name);
                    }
                }
                else
                {
                    _codeWriter.WriteLine("switch (value[0])");
                    using (_codeWriter.WriteBlock())
                    {
                        foreach (var altIdFirstChar in altIdByFirstChar)
                        {
                            if (char.IsLetter(altIdFirstChar.Key))
                            {
                                _codeWriter.WritePreformattedLine($$"""
                                    case '{{char.ToUpper(altIdFirstChar.Key)}}':
                                    case '{{char.ToLower(altIdFirstChar.Key)}}':
                                    """);
                            }
                            else
                            {
                                _codeWriter.WritePreformattedLine($"case '{altIdFirstChar.Key}':");
                            }
                            using (_codeWriter.IndentBlock())
                            {
                                foreach (var (name, altId) in altIdFirstChar)
                                {
                                    WriteEqualityCheckForAltId(altId, name);
                                }
                                _codeWriter.WriteLine("break;");
                            }
                        }
                        _codeWriter.WriteLines("default:", "break;");
                    }
                }
                _codeWriter.WriteLine("return false;");
            }

            void WriteEqualityCheckForAltId(string altId, string memberName)
            {
                _codeWriter.WritePreformattedLine($$"""
                    if (value.Equals("{{altId}}", StringComparison.OrdinalIgnoreCase))
                    {
                        result = {{_enumModel.TypeName}}.{{memberName}};
                        return true;
                    }
                    """);
            }

            static string? GetAltId(EnumMemberMetadata<string> metadata)
            {
                if ((metadata.Flags & EnumMemberMetadataFlags.IsAlternateId) != EnumMemberMetadataFlags.IsAlternateId)
                    return null;

                return metadata.IsArray switch
                {
                    true => metadata.Values.FirstOrDefault(),
                    false => metadata.Value
                };
            }

            static IEnumerable<(EnumMemberSpec member, string altId)> ExpandAltIds(EnumMemberSpec member, EnumMemberMetadata<string> metadata)
            {
                if ((metadata.Flags & EnumMemberMetadataFlags.IsAlternateId) != EnumMemberMetadataFlags.IsAlternateId)
                    yield break;

                if (metadata.IsArray)
                {
                    foreach (var altId in metadata.Values)
                        yield return (member, altId!);
                }
                else
                    yield return (member, metadata.Value!);
            }
        }

        private void WriteArrayValues<TValue>(IReadOnlyList<TValue?>? values, EnumMemberMetadata metadata, Action<TValue, Metadata, IndentedTextWriter> scalarWriter)
        {
            if (values is null)
            {
                _codeWriter.WriteNull();
                return;
            }

            int last = values.Count - 1;
            string? suffix = null;

            if (metadata.TypeName.Equals(_knownTypes.SystemObject, true))
            {
                // Can't use collection expression so we need to manually init the array

                if (!TryGetByMetadataDataType(metadata.OutputDataType, out var actualType))
                {
                    if (metadata.OutputDataType == MetadataDataType.SystemEnum)
                    {
                        actualType = ((EnumValueCollection)metadata.As<EnumValue>()!.Values).EnumTypeName;
                    }
                    else
                        actualType = _knownTypes.SystemObject;
                }
                _codeWriter.WritePreformatted($"ImmutableArray.Create<{actualType}>(");
                suffix = ")";
            }
            _codeWriter.WriteLine();
            using (_codeWriter.WriteBlock('[', ']', false, false))
            {
                for (int i = 0; i < values.Count; i++)
                {
                    TValue? value = values[i];
                    if (!WriteNullValue(value, _codeWriter))
                        scalarWriter(value, metadata, _codeWriter);

                    if (i != last)
                        _codeWriter.WriteLine(",");
                }
                _codeWriter.WriteLine();
            }
            if (suffix is { Length: > 0 })
                _codeWriter.Write(suffix);

            bool TryGetByMetadataDataType(MetadataDataType metadataDataType, [NotNullWhen(true)] out TypeName? typeName)
            {
                switch (metadataDataType)
                {
                    case MetadataDataType.SystemBool:
                        typeName = _knownTypes.SystemBoolean;
                        return true;
                    case MetadataDataType.SystemByte:
                        typeName = _knownTypes.SystemByte;
                        return true;
                    case MetadataDataType.SystemChar:
                        typeName = _knownTypes.SystemChar;
                        return true;
                    case MetadataDataType.SystemDateTime:
                        typeName = _knownTypes.SystemDateTime;
                        return true;
                    case MetadataDataType.SystemDouble:
                        typeName = _knownTypes.SystemDouble;
                        return true;
                    case MetadataDataType.SystemInt16:
                        typeName = _knownTypes.SystemInt16;
                        return true;
                    case MetadataDataType.SystemInt32:
                        typeName = _knownTypes.SystemInt32;
                        return true;
                    case MetadataDataType.SystemInt64:
                        typeName = _knownTypes.SystemInt64;
                        return true;
                    case MetadataDataType.SystemObject:
                        typeName = _knownTypes.SystemObject;
                        return true;
                    case MetadataDataType.SystemSingle:
                        typeName = _knownTypes.SystemSingle;
                        return true;
                    case MetadataDataType.SystemString:
                        typeName = _knownTypes.SystemString;
                        return true;
                    case MetadataDataType.SystemType:
                        typeName = _knownTypes.SystemType;
                        return true;
                }
                typeName = null;
                return false;
            }
        }

        private static bool WriteNullValue<TValue>([NotNullWhen(false)] TValue? value, IndentedTextWriter codeWriter)
        {
            if (value is not null)
                return false;

            codeWriter.WriteNull();
            return true;
        }

        private static void WriteUInt64Value(ulong value, Metadata metadata, IndentedTextWriter codeWriter)
        {
            codeWriter.WriteAsUInt64(value);
        }

        private static void WriteUInt32Value(uint value, Metadata metadata, IndentedTextWriter codeWriter)
        {
            codeWriter.WriteAsUInt32(value);
        }

        private static void WriteUInt16Value(ushort value, Metadata metadata, IndentedTextWriter codeWriter)
        {
            codeWriter.WriteAsUInt16(value);
        }

        private static void WriteTypeValue(TypeName? typeName, Metadata metadata, IndentedTextWriter codeWriter)
        {
            if (WriteNullValue(typeName, codeWriter))
                return;

            codeWriter.WritePreformatted($"typeof({typeName})");
        }

        private static void WriteTimeSpanValue(TimeSpan value, Metadata metadata, IndentedTextWriter codeWriter)
        {
            codeWriter.Write("new TimeSpan(");
            codeWriter.WriteAsInt64(value.Ticks);
            codeWriter.Write(")");
        }

        private static void WriteTimeOnlyValue(DateTime value, Metadata metadata, IndentedTextWriter codeWriter)
        {
            codeWriter.Write("new TimeOnly(");
            codeWriter.WriteAsInt64(value.TimeOfDay.Ticks);
            codeWriter.Write(")");
        }

        private static void WriteStringValue(string? value, Metadata metadata, IndentedTextWriter codeWriter)
        {
            if (WriteNullValue(value, codeWriter))
                return;

            codeWriter.WriteAsString(value);
        }

        private static void WriteSingleValue(float value, Metadata metadata, IndentedTextWriter codeWriter)
        {
            codeWriter.WriteAsSingle(value);
        }

        private static void WriteSByteValue(sbyte value, Metadata metadata, IndentedTextWriter codeWriter)
        {
            codeWriter.WriteAsSByte(value);
        }

        private static void WriteSystemNetIpAddressValue([DisallowNull] System.Net.IPAddress? value, Metadata metadata, IndentedTextWriter codeWriter)
        {
            var bytes = value.GetAddressBytes();
            var last = bytes.Length - 1;

            codeWriter.Write("new System.Net.IPAddress([");
            for (int i = 0; i < bytes.Length; i++)
            {
                var b = bytes[i];
                codeWriter.WriteAsInt32(b);
                if (i < last)
                    codeWriter.Write(", ");
            }
            codeWriter.Write("])");
        }

        private void WriteIParsableValue(string? value, Metadata metadata, IndentedTextWriter codeWriter)
        {
            if (WriteNullValue(value, codeWriter))
                return;

            codeWriter.WriteTypeName(metadata.TypeName);
            codeWriter.Write(".Parse(\"");
            codeWriter.Write(value);
            codeWriter.Write("\", ");
            if (metadata.CultureName is null)
            {
                codeWriter.Write("System.Globalization.CultureInfo.CurrentCulture");
            }
            else
            {
                if (metadata.CultureName == _sharedConversionCultureName && _sharedConversionCultureName is not null)
                    codeWriter.Write("_conversionCulture");
                else
                    WriteCulture(metadata.CultureName, codeWriter);
            }
            codeWriter.Write(")");

            static void WriteCulture(string cultureName, IndentedTextWriter codeWriter)
            {
                codeWriter.Write("System.Globalization.CultureInfo.GetCultureInfo(\"");
                codeWriter.Write(cultureName);
                codeWriter.Write("\")");
            }
        }

        private static void WriteInt64Value(long value, Metadata metadata, IndentedTextWriter codeWriter)
        {
            codeWriter.WriteAsInt64(value);
        }

        private static void WriteInt32Value(int value, Metadata metadata, IndentedTextWriter codeWriter)
        {
            codeWriter.WriteAsInt32(value);
        }

        private static void WriteInt16Value(short value, Metadata metadata, IndentedTextWriter codeWriter)
        {
            codeWriter.WriteAsInt16(value);
        }

        private static void WriteEnumValue(EnumValue value, Metadata metadata, IndentedTextWriter codeWriter)
        {
            codeWriter.WritePreformatted($"({value.TypeName})");
            switch (value.UnderlyingDataType)
            {
                case MetadataDataType.SystemByte:
                    codeWriter.WriteAsByte(value.As<byte>()!.Value);
                    break;
                case MetadataDataType.SystemInt16:
                    codeWriter.WriteAsInt16(value.As<short>()!.Value);
                    break;
                case MetadataDataType.SystemInt32:
                    codeWriter.WriteAsInt32(value.As<int>()!.Value);
                    break;
                case MetadataDataType.SystemInt64:
                    codeWriter.WriteAsInt64(value.As<long>()!.Value);
                    break;
                case MetadataDataType.SystemSByte:
                    codeWriter.WriteAsSByte(value.As<sbyte>()!.Value);
                    break;
                case MetadataDataType.SystemUInt16:
                    codeWriter.WriteAsUInt16(value.As<ushort>()!.Value);
                    break;
                case MetadataDataType.SystemUInt32:
                    codeWriter.WriteAsUInt32(value.As<uint>()!.Value);
                    break;
                case MetadataDataType.SystemUInt64:
                    codeWriter.WriteAsUInt64(value.As<ulong>()!.Value);
                    break;
            }
        }

        private static void WriteHalfValue(float value, Metadata metadata, IndentedTextWriter codeWriter)
        {
            codeWriter.Write("(Half)");
            codeWriter.WriteAsSingle(value);
        }

        private static void WriteGuidValue(Guid value, Metadata metadata, IndentedTextWriter codeWriter)
        {
            var bytes = value.ToByteArray();
            var last = bytes.Length - 1;

            codeWriter.Write("new Guid([");
            for (int i = 0; i < bytes.Length; i++)
            {
                var b = bytes[i];
                codeWriter.WriteAsInt32(b);
                if (i < last)
                    codeWriter.Write(", ");
            }
            codeWriter.Write("])");
        }

        private static void WriteDoubleValue(double value, Metadata metadata, IndentedTextWriter codeWriter)
        {
            codeWriter.WriteAsDouble(value);
        }

        private static void WriteDecimalValue(decimal value, Metadata metadata, IndentedTextWriter codeWriter)
        {
            codeWriter.WriteAsDecimal(value);
        }

        private static void WriteDateTimeOffsetValue(DateTimeOffset value, Metadata metadata, IndentedTextWriter codeWriter)
        {
            codeWriter.Write("new DateTimeOffset(");
            codeWriter.WriteAsInt64(value.Ticks);
            codeWriter.Write(", new TimeSpan(");
            codeWriter.WriteAsInt64(value.Offset.Ticks);
            codeWriter.Write("))");
        }

        private static void WriteDateTimeValue(DateTime value, Metadata metadata, IndentedTextWriter codeWriter)
        {
            codeWriter.Write("new DateTime(");
            codeWriter.WriteAsInt64(value.Ticks);
            codeWriter.Write(")");
        }

        private static void WriteDateOnlyValue(DateTime value, Metadata metadata, IndentedTextWriter codeWriter)
        {
            codeWriter.Write("new DateOnly(");
            codeWriter.WriteAsInt32(value.Year);
            codeWriter.Write(", ");
            codeWriter.WriteAsInt32(value.Month);
            codeWriter.Write(", ");
            codeWriter.WriteAsInt32(value.Day);
            codeWriter.Write(")");
        }

        private static void WriteCharValue(char value, Metadata metadata, IndentedTextWriter codeWriter)
        {
            codeWriter.WriteAsChar(value);
        }

        private static void WriteByteValue(byte value, Metadata metadata, IndentedTextWriter codeWriter)
        {
            codeWriter.WriteAsByte(value);
        }

        private static void WriteBoolValue(bool value, Metadata metadata, IndentedTextWriter codeWriter)
        {
            codeWriter.WriteAsBool(value);
        }

        private static void WriteDynamicValue(object? value, Metadata metadata, IndentedTextWriter codeWriter)
        {
            if (WriteNullValue(value, codeWriter))
                return;

            switch (value)
            {
                case bool boolValue:
                    WriteBoolValue(boolValue, metadata, codeWriter);
                    break;
                case byte byteValue:
                    WriteByteValue(byteValue, metadata, codeWriter);
                    break;
                case char charValue:
                    WriteCharValue(charValue, metadata, codeWriter);
                    break;
                case double doubleValue:
                    WriteDoubleValue(doubleValue, metadata, codeWriter);
                    break;
                case EnumValue enumValue:
                    WriteEnumValue(enumValue, metadata, codeWriter);
                    break;
                case short shortValue:
                    WriteInt16Value(shortValue, metadata, codeWriter);
                    break;
                case int intValue:
                    WriteInt32Value(intValue, metadata, codeWriter);
                    break;
                case long longValue:
                    WriteInt64Value(longValue, metadata, codeWriter);
                    break;
                case float floatValue:
                    WriteSingleValue(floatValue, metadata, codeWriter);
                    break;
                case string stringValue:
                    WriteStringValue(stringValue, metadata, codeWriter);
                    break;
                case TypeName typeName:
                    WriteTypeValue(typeName, metadata, codeWriter);
                    break;
            }
        }

        private void EmitStandardEnumMethods()
        {
            _codeWriter.WriteLine("#region Standard Enum Methods");
            _codeWriter.WriteEmptyLine();
            _codeWriter.WritePreformattedLine($$"""
                /// <inheritdoc cref="Enum.GetNames{TEnum}()" />
                {{_enumModel.Accessibility}} static ImmutableArray<string> GetNames() =>
                """);
            using (_codeWriter.WriteBlock('[', ']', includeTrailingSemicolon: true, includeEndingNewLine: true))
            {
                foreach (var member in _enumModel.Members)
                {
                    _codeWriter.WritePreformattedLine($"\"{member.Name}\",");
                }
            }
            _codeWriter.WriteEmptyLine();

            _codeWriter.WritePreformattedLine($$"""
                /// <inheritdoc cref="Enum.GetValues{TEnum}()" />
                {{_enumModel.Accessibility}} static ImmutableArray<{{_enumModel.TypeName}}> GetValues() =>
                """);
            using (_codeWriter.WriteBlock('[', ']', includeTrailingSemicolon: true, includeEndingNewLine: true))
            {
                foreach (var member in _enumModel.Members)
                {
                    _codeWriter.WritePreformattedLine($"{_enumModel.TypeName}.{member.Name},");
                }
            }
            _codeWriter.WriteEmptyLine();

            _codeWriter.WritePreformattedLine($$"""
                /// <inheritdoc cref="Enum.IsDefined{TEnum}(TEnum)" />
                {{_enumModel.Accessibility}} bool IsDefined() => enumValue switch
                """);
            using (_codeWriter.WriteBlock(includeTrailingSemicolon: true))
            {
                foreach (var member in _enumModel.Members)
                {
                    _codeWriter.WritePreformattedLine($"{_enumModel.TypeName}.{member.Name} => true,");
                }
                _codeWriter.WriteLine("_ => false");
            }
            _codeWriter.WriteEmptyLine();

            EmitStandardParsingInfrastructure();

            _codeWriter.WritePreformattedLine($$"""
                /// <inheritdoc cref="Enum.GetName{TEnum}(TEnum)" />
                {{_enumModel.Accessibility}} string? GetName() => enumValue switch
                """);
            using (_codeWriter.WriteBlock(includeTrailingSemicolon: true))
            {
                foreach (var member in _enumModel.Members)
                {
                    _codeWriter.WritePreformattedLine($"{_enumModel.TypeName}.{member.Name} => \"{member.Name}\",");
                }
                _codeWriter.WriteLine("_ => null");
            }
            _codeWriter.WriteEmptyLine();
            _codeWriter.WriteLine("#endregion");
            _codeWriter.WriteEmptyLine();
        }

        private void EmitStandardParsingInfrastructure()
        {
            _codeWriter.WritePreformattedLine($$"""
                /// <inheritdoc cref="Enum.Parse{TEnum}(string)" />
                {{_enumModel.Accessibility}} static {{_enumModel.TypeName}} Parse(string value) =>
                    Enum.Parse<{{_enumModel.TypeName}}>(value);
                """);
            _codeWriter.WriteEmptyLine();

            _codeWriter.WritePreformattedLine($$"""
                /// <inheritdoc cref="Enum.Parse{TEnum}(string, bool)" />
                {{_enumModel.Accessibility}} static {{_enumModel.TypeName}} Parse(string value, bool ignoreCase) =>
                    Enum.Parse<{{_enumModel.TypeName}}>(value, ignoreCase);
                """);
            _codeWriter.WriteEmptyLine();

            _codeWriter.WritePreformattedLine($$"""
                /// <inheritdoc cref="Enum.Parse{TEnum}(ReadOnlySpan{char})" />
                {{_enumModel.Accessibility}} static {{_enumModel.TypeName}} Parse(ReadOnlySpan<char> value) =>
                    Enum.Parse<{{_enumModel.TypeName}}>(value);
                """);
            _codeWriter.WriteEmptyLine();

            _codeWriter.WritePreformattedLine($$"""
                /// <inheritdoc cref="Enum.Parse{TEnum}(ReadOnlySpan{char}, bool)" />
                {{_enumModel.Accessibility}} static {{_enumModel.TypeName}} Parse(ReadOnlySpan<char> value, bool ignoreCase) =>
                    Enum.Parse<{{_enumModel.TypeName}}>(value, ignoreCase);
                """);
            _codeWriter.WriteEmptyLine();

            _codeWriter.WritePreformattedLine($$"""
                /// <inheritdoc cref="Enum.TryParse{TEnum}(string, out TEnum)" />
                {{_enumModel.Accessibility}} static bool TryParse(string value, out {{_enumModel.TypeName}} result) =>
                    Enum.TryParse<{{_enumModel.TypeName}}>(value, out result);
                """);
            _codeWriter.WriteEmptyLine();

            _codeWriter.WritePreformattedLine($$"""
                /// <inheritdoc cref="Enum.TryParse{TEnum}(string, bool, out TEnum)" />
                {{_enumModel.Accessibility}} static bool TryParse(string value, bool ignoreCase, out {{_enumModel.TypeName}} result) =>
                    Enum.TryParse<{{_enumModel.TypeName}}>(value, ignoreCase, out result);
                """);
            _codeWriter.WriteEmptyLine();

            _codeWriter.WritePreformattedLine($$"""
                /// <inheritdoc cref="Enum.TryParse{TEnum}(ReadOnlySpan{char}, out TEnum)" />
                {{_enumModel.Accessibility}} static bool TryParse(ReadOnlySpan<char> value, out {{_enumModel.TypeName}} result) =>
                    Enum.TryParse<{{_enumModel.TypeName}}>(value, out result);
                """);                
            _codeWriter.WriteEmptyLine();

            _codeWriter.WritePreformattedLine($$"""
                /// <inheritdoc cref="Enum.TryParse{TEnum}(ReadOnlySpan{char}, bool, out TEnum)" />
                {{_enumModel.Accessibility}} static bool TryParse(ReadOnlySpan<char> value, bool ignoreCase, out {{_enumModel.TypeName}} result) =>
                    Enum.TryParse<{{_enumModel.TypeName}}>(value, ignoreCase, out result);
                """);
            _codeWriter.WriteEmptyLine();
        }
    }
}
