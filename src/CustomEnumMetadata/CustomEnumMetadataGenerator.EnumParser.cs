using Dahonoss.CustomEnumMetadata.Extensions;
using Dahonoss.CustomEnumMetadata.Infrastructure;
using Microsoft.CodeAnalysis;
using System.Collections.Immutable;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;

namespace Dahonoss.CustomEnumMetadata;

public partial class CustomEnumMetadataGenerator
{
    private partial class EnumParser
    {
        public static EnumSpec? Parse(INamedTypeSymbol enumType, AttributeData hasCustomMetadataAttributeData, KnownTypes knownTypes, ImmutableArray<MetadataProvider> metadataProviders, out ImmutableArray<Diagnostic> diagnostics)
        {
            if (knownTypes.LanguageVersion < Microsoft.CodeAnalysis.CSharp.LanguageVersion.CSharp14)
            {
                diagnostics = [Diagnostic.Create(LanguageVersionTooLow, null)];
                return null;
            }
            if (enumType.DeclaredAccessibility is not Accessibility.Public and not Accessibility.Internal)
            {
                diagnostics = [Diagnostic.Create(UnsupportedAccessibility, enumType.Locations[0].Clone())];
                return null;
            }
            var parser = new EnumParser(enumType, hasCustomMetadataAttributeData, knownTypes, metadataProviders);
            var model = parser.Parse();
            diagnostics = [.. parser.Diagnostics];

            return model;
        }

        private EnumParser(INamedTypeSymbol enumType, AttributeData hasCustomMetadataAttributeData, KnownTypes knownTypes, ImmutableArray<MetadataProvider> metadataProviders)
        {
            Diagnostics = [];
            _enumType = enumType;
            _knownTypes = knownTypes;
            _options = ParseOptions(hasCustomMetadataAttributeData);
            _metadataProviders = metadataProviders
                .ToDictionary(static p => p.FullTypeName);

            if (_options.ExplicitMetadataProviders.Length > 0)
            {
                foreach (var nt in _options.ExplicitMetadataProviders)
                {
                    if (!nt.IsAttribute())
                    {
                        Diagnostics.Add(Diagnostic.Create(MetadataProviderMustBeAttributeClass, hasCustomMetadataAttributeData.ApplicationSyntaxReference.GetLocation(), nt.ToDisplayString(SymbolDisplayFormat.CSharpShortErrorMessageFormat)));

                        continue;
                    }
                    var provider = MetadataProviderParser.Parse(nt, nt.DeclaringSyntaxReferences.FirstOrDefault()?.GetSyntax(), knownTypes);

                    if (_metadataProviders.ContainsKey(provider.FullTypeName))
                    {
                        Diagnostics.Add(Diagnostic.Create(CustomMetadataProvidersShouldNotBeExplicitlyAdded, hasCustomMetadataAttributeData.ApplicationSyntaxReference.GetLocation(), nt.ToDisplayString(SymbolDisplayFormat.CSharpErrorMessageFormat)));

                        continue;
                    }
                    _metadataProviders.Add(provider.FullTypeName, provider);
                }
            }
        }

        private readonly INamedTypeSymbol _enumType;
        private readonly KnownTypes _knownTypes;
        private readonly CustomMetadataAttributeOptions _options;
        private readonly Dictionary<string, MetadataProvider> _metadataProviders;
        private readonly MetadataRegistry _metadataRegistry = new();
        public readonly List<Diagnostic> Diagnostics;

        public EnumSpec Parse()
        {
            var typeName = TypeName.Parse(_enumType, _knownTypes.NullableContextOptions, true);
            var underlyingTypeName = _enumType.EnumUnderlyingType!.ToDisplayString(DefaultDisplayNameFormat);
            var accessibility = _enumType.DeclaredAccessibility switch
            {
                Accessibility.Public => "public",
                _ => "internal"
            };

            var members = _enumType
                .GetMembers()
                .OfType<IFieldSymbol>();
            var memberModels = ParseMembers(members);
            return new EnumSpec(typeName, underlyingTypeName, accessibility, _options.IncludeStandardEnumMethods, memberModels);
        }

        private CustomMetadataAttributeOptions ParseOptions(AttributeData hasCustomMetadataAttributeData)
        {
            bool includeStandardEnumMethods = true;
            IEnumerable<INamedTypeSymbol> explicitMetadataProviders = [];

            foreach (var namedArg in hasCustomMetadataAttributeData.NamedArguments)
            {
                switch (namedArg.Key)
                {
                    case IncludeStandardEnumMethodsName:
                        includeStandardEnumMethods = (bool)namedArg.Value.Value!;
                        break;
                    case ExplicitMetadataProvidersName when !namedArg.Value.IsNull:
                        explicitMetadataProviders = namedArg.Value.Values
                            .Select(static t => t.Value)
                            .OfType<INamedTypeSymbol>()
                            .ToArray();
                        break;
                }
            }
            return new(includeStandardEnumMethods, explicitMetadataProviders);
        }

        private ImmutableArray<EnumMemberSpec> ParseMembers(IEnumerable<IFieldSymbol> members)
        {
            var rtn = new List<EnumMemberSpec>();

            foreach (var member in members)
            {
                var memberModel = ParseMember(member);
                rtn.Add(memberModel);
            }
            return [.. rtn];
        }

        private EnumMemberSpec ParseMember(IFieldSymbol member)
        {
            var attributes = member.GetAttributes();
            ImmutableArray<EnumMemberMetadata>.Builder metadata = ImmutableArray.CreateBuilder<EnumMemberMetadata>();
            Dictionary<string, EnumMemberMetadata> altIdsByAltName = [];

            foreach (var attr in attributes)
            {
                if (attr.AttributeClass is not null)
                {
                    var attributeTypeNameString = attr.AttributeClass.ToDisplayString(DefaultDisplayNameFormat);

                    if (_metadataProviders.TryGetValue(attributeTypeNameString, out var metadataProvider))
                    {
                        AddMetadataItems(ParseCustomMetadataAttribute(attr, metadataProvider));
                    }
                    else if (MetadataProviderParser.TryParse(attr.AttributeClass, null, _knownTypes, out metadataProvider) && !_metadataProviders.ContainsKey(attributeTypeNameString))
                    {
                        // Likely a CustomMetadataProvider defined in a separate Assembly which means we don't know about it
                        _metadataProviders.Add(attributeTypeNameString, metadataProvider);

                        AddMetadataItems(ParseCustomMetadataAttribute(attr, metadataProvider));
                    }
                }
            }

            // We need to make sure that the singluar/plural names for AltId properties don't
            // clash with any existing Metadata
            if (altIdsByAltName.Count > 0)
            {
                foreach (var kvp in altIdsByAltName)
                {
                    var (altIdAltName, metadataItem) = (kvp.Key, kvp.Value);

                    if (_metadataRegistry.TryGetDeclaringType(altIdAltName, out _))
                    {
                        // Name clash with an existing piece of Metadata
                        var location = _metadataRegistry.TryGetDeclaringType(metadataItem.Name, out var declaringType)
                                ? declaringType.Locations[0].Clone()
                                : null;

                        Diagnostics.Add(Diagnostic.Create(AlternateIdSingularOrPluralNameClash, location, metadataItem.AlternateName, metadataItem.Name));
                        metadata.Remove(metadataItem);
                    }
                }
            }

            return new EnumMemberSpec(Convert.ToInt64(member.ConstantValue), member.Name, metadata.ToImmutable().AsEquatableArray());

            void AddMetadataItems(IEnumerable<EnumMemberMetadata> metadataItems)
            {
                foreach (var metadataItem in metadataItems)
                {
                    if (metadataItem.IsAltId && metadataItem.AlternateName is not null)
                    {
                        if (altIdsByAltName.ContainsKey(metadataItem.AlternateName))
                        {
                            // Name clash with another AltId
                            var location = _metadataRegistry.TryGetDeclaringType(metadataItem.Name, out var declaringType)
                                ? declaringType.Locations[0].Clone()
                                : null;

                            Diagnostics.Add(Diagnostic.Create(AlternateIdSingularOrPluralNameClash, location, metadataItem.AlternateName, metadataItem.Name));
                            continue;
                        }
                        altIdsByAltName.Add(metadataItem.AlternateName, metadataItem);
                    }
                    metadata.Add(metadataItem);
                }
            }
        }

        private IEnumerable<EnumMemberMetadata> ParseCustomMetadataAttribute(AttributeData attributeData, MetadataProvider metadataProvider)
        {
            var ctorParams = attributeData.AttributeConstructor?.Parameters ?? [];

            var metadataProviderValues = metadataProvider
                .Values
                .ToDictionary(static p => p.Name, StringComparer.OrdinalIgnoreCase);

            // First, try to get values from constructor arguments
            for (var i = 0; i < attributeData.ConstructorArguments.Length; i++)
            {
                var ctorArg = attributeData.ConstructorArguments[i];
                var ctorParam = ctorParams[i];

                // Try to find a Metadata Value (Property) with the same name & type as the constructor arguments
                if (metadataProviderValues.TryGetValue(ctorParam.Name, out var metadataProperty))
                {
                    var expectedTypeName = metadataProperty.InputTypeName;

                    if (expectedTypeName.Equals(ctorParam.Type))
                    {
                        var parsedArg = ParseCustomMetadataAttributeArgument(attributeData, metadataProperty, ctorArg);
                        if (parsedArg is not null)
                            yield return parsedArg;

                        continue;
                    }
                }
                // Couldn't find a matching Metadata Value, so we won't be able to use the values for this argument
                Diagnostics.Add(Diagnostic.Create(MetadataPropertyCannotBeDetermined, attributeData.ApplicationSyntaxReference.GetLocation(), ctorParam.Name));
            }

            // Now, get the values from named arguments
            foreach (var namedArg in attributeData.NamedArguments)
            {
                var property = metadataProviderValues[namedArg.Key];

                var parsedArg = ParseCustomMetadataAttributeArgument(attributeData, property, namedArg.Value);
                if (parsedArg is not null)
                    yield return parsedArg;
            }
        }

        private EnumMemberMetadata? ParseCustomMetadataAttributeArgument(AttributeData attributeData, MetadataProviderValue metadataProviderValue, TypedConstant metadataValue)
        {
            const string Name = nameof(Name);       // Standard Enum Method GetName
            const string Names = nameof(Names);     // Standard Enum Method GetNames
            const string Values = nameof(Values);   // Standard Enum Method GetValues

            EnumMemberMetadataFlags flags = metadataProviderValue.Flags;
            var location = attributeData.ApplicationSyntaxReference.GetLocation();
            var isAltId = false;

            // Check the name of the Metadata won't clash with one of the Standard Enum Methods (if enabled)
            // once it is emitted as a method, e.g. Name -> GetName, Values -> GetValues
            if (_options.IncludeStandardEnumMethods && metadataProviderValue.Name is Name or Names or Values)
            {
                Diagnostics.Add(Diagnostic.Create(MetadataNameClashesWithStandardEnumMethod, location, metadataProviderValue.Name));
                return null;
            }

            if (!_metadataRegistry.TryRegisterMetadataOwner(metadataProviderValue.Name, attributeData.AttributeClass!))
            {
                Diagnostics.Add(Diagnostic.Create(MetadataNameAlreadyInUse, location, metadataProviderValue.Name));
                return null;
            }

            if (metadataProviderValue.HasConversion && !metadataProviderValue.IsSupported)
            {
                Diagnostics.Add(Diagnostic.Create(MetadataValueInvalidConversion, location, metadataProviderValue.TypeName));
            }
            if ((flags & EnumMemberMetadataFlags.IsAlternateId) == EnumMemberMetadataFlags.IsAlternateId)
            {
                if (metadataProviderValue.InputDataType != MetadataDataType.SystemString || metadataProviderValue.HasConversion)
                {
                    Diagnostics.Add(Diagnostic.Create(AlternateIdPropertyMustBeStringOrStringArray, location, metadataProviderValue.InputTypeName));
                    return null;
                }
                else
                {
                    if (metadataProviderValue is { AlternateName: null, IsArray: true })
                    {
                        Diagnostics.Add(Diagnostic.Create(AlternateIdNeedsExplicitPrimaryIdentifier, location, metadataProviderValue.Name));
                        return null;
                    }
                    if (metadataProviderValue.AlternateName is not null)
                    {
                        if (!Microsoft.CodeAnalysis.CSharp.SyntaxFacts.IsValidIdentifier(metadataProviderValue.AlternateName))
                        {
                            Diagnostics.Add(Diagnostic.Create(AlternateIdPrimaryIdentifierInvalid, location, metadataProviderValue.AlternateName, metadataProviderValue.Name));
                            return null;
                        }
                        // Check the name of the Metadata won't clash with one of the Standard Enum Methods (if enabled)
                        // once it is emitted as a method, e.g. Name -> GetName, Values -> GetValues
                        else if (_options.IncludeStandardEnumMethods && metadataProviderValue.AlternateName is Name or Names or Values)
                        {
                            Diagnostics.Add(Diagnostic.Create(MetadataNameClashesWithStandardEnumMethod, location, metadataProviderValue.AlternateName));
                            return null;
                        }
                    }
                    isAltId = true;
                }
            }

            if (metadataValue.IsNull)
                return EnumMemberMetadata.Null(metadataProviderValue);
                
            return metadataProviderValue.OutputDataType switch
            {
                // Alternate Identifier values
                MetadataDataType.SystemString when isAltId => CreateMetadataFromAltId(metadataProviderValue, metadataValue, flags),

                // Literal values that cannot possibly be (or are not being) converted
                MetadataDataType.SystemBool => CreateMetadataFromLiteral<bool>(metadataProviderValue, metadataValue, flags),
                MetadataDataType.SystemByte => CreateMetadataFromLiteral<byte>(metadataProviderValue, metadataValue, flags),
                MetadataDataType.SystemChar => CreateMetadataFromLiteral<char>(metadataProviderValue, metadataValue, flags),
                MetadataDataType.SystemDouble => CreateMetadataFromLiteral<double>(metadataProviderValue, metadataValue, flags),
                MetadataDataType.SystemInt16 => CreateMetadataFromLiteral<short>(metadataProviderValue, metadataValue, flags),
                MetadataDataType.SystemInt32 => CreateMetadataFromLiteral<int>(metadataProviderValue, metadataValue, flags),
                MetadataDataType.SystemInt64 => CreateMetadataFromLiteral<long>(metadataProviderValue, metadataValue, flags),
                MetadataDataType.SystemIParsable => CreateMetadataFromLiteral<string>(metadataProviderValue, metadataValue, flags),
                MetadataDataType.SystemSingle => CreateMetadataFromLiteral<float>(metadataProviderValue, metadataValue, flags),
                MetadataDataType.SystemString => CreateMetadataFromLiteral<string?>(metadataProviderValue, metadataValue, flags),

                // Values that need either implicit or explicit conversion
                MetadataDataType.SystemDateOnly => CreateMetadataFromConvertedValue<DateTime>(metadataProviderValue, metadataValue, DateTime.TryParseDateOnly, location, flags),
                MetadataDataType.SystemDateTime => CreateMetadataFromConvertedValue<DateTime>(metadataProviderValue, metadataValue, DateTime.TryParse, location, flags),
                MetadataDataType.SystemDateTimeOffset => CreateMetadataFromConvertedValue<DateTimeOffset>(metadataProviderValue, metadataValue, DateTimeOffset.TryParse, location, flags),
                MetadataDataType.SystemDecimal => CreateMetadataFromConvertedValue<decimal>(metadataProviderValue, metadataValue, decimal.TryParse, location, flags),
                MetadataDataType.SystemGuid => CreateMetadataFromConvertedValue<Guid>(metadataProviderValue, metadataValue, Guid.TryParse, location, flags),
                MetadataDataType.SystemEnum => CreateMetadataFromEnum(metadataProviderValue, metadataValue, flags),
                MetadataDataType.SystemHalf => CreateMetadataFromConvertedValue<float>(metadataProviderValue, metadataValue, float.TryParse, location, flags),
                MetadataDataType.SystemNetIpAddress => CreateMetadataFromConvertedValue<System.Net.IPAddress>(metadataProviderValue, metadataValue, System.Net.IPAddress.TryParse, location, flags),
                MetadataDataType.SystemObject => CreateMetadataFromObject(metadataProviderValue, metadataValue, flags),
                MetadataDataType.SystemSByte => CreateMetadataFromConvertedValue<sbyte>(metadataProviderValue, metadataValue, sbyte.TryParse, location, flags),
                MetadataDataType.SystemTimeOnly => CreateMetadataFromConvertedValue<DateTime>(metadataProviderValue, metadataValue, DateTime.TryParseTimeOnly, location, flags),
                MetadataDataType.SystemTimeSpan => CreateMetadataFromConvertedValue<TimeSpan>(metadataProviderValue, metadataValue, TimeSpan.TryParse, location, flags),
                MetadataDataType.SystemType => CreateMetadataFromType(metadataProviderValue, metadataValue, flags),
                MetadataDataType.SystemUInt16 => CreateMetadataFromConvertedValue<ushort>(metadataProviderValue, metadataValue, ushort.TryParse, location, flags),
                MetadataDataType.SystemUInt32 => CreateMetadataFromConvertedValue<uint>(metadataProviderValue, metadataValue, uint.TryParse, location, flags),
                MetadataDataType.SystemUInt64 => CreateMetadataFromConvertedValue<ulong>(metadataProviderValue, metadataValue, ulong.TryParse, location, flags),

                MetadataDataType.Unsupported => CreateMetadataFromUnsupportedType(metadataProviderValue),

                // Anything else is unsupported
                _ => null
            };

            EnumMemberMetadata? CreateMetadataFromUnsupportedType(MetadataProviderValue metadataProviderValue)
            {
                Diagnostics.Add(Diagnostic.Create(MetadataValueUnsupportedType, location, metadataProviderValue.OverrideTypeName));
                return null;
            }

            EnumMemberMetadata<string>? CreateMetadataFromAltId(MetadataProviderValue definition, TypedConstant value, EnumMemberMetadataFlags flags)
            {
                if (!definition.IsArray)
                {
                    if (TryGetAlternateId(value, out var altId))
                    {
                        return EnumMemberMetadata.Create(definition, altId, overrideFlags: flags);
                    }
                    return null;
                }
                string[] altIds = new string[value.Values.Length];

                for (int i = 0; i < value.Values.Length; i++)
                {
                    if (TryGetAlternateId(value.Values[i], out var altId))
                    {
                        altIds[i] = altId;
                    };
                }
                return EnumMemberMetadata.Create<string>(definition, altIds, overrideFlags: flags);

                bool TryGetAlternateId(TypedConstant value, [NotNullWhen(true)] out string? altId)
                {
                    altId = null;
                    if (value.IsNull)
                    {
                        return false;
                    }
                    altId = (string)value.Value!;

                    if (!_metadataRegistry.TryAddAlternateId(definition.Name, altId))
                    {
                        Diagnostics.Add(Diagnostic.Create(AlternateIdInvalid, location, altId));
                        return false;
                    }
                    return true;
                }
            }

            static EnumMemberMetadata<TValue> CreateMetadataFromLiteral<TValue>(MetadataProviderValue definition, TypedConstant value, EnumMemberMetadataFlags flags, MetadataDataType? overrideOutputDataType = null)
            {
                if (value.Kind != TypedConstantKind.Array)
                {
                    return EnumMemberMetadata.Create<TValue>(definition, (TValue)value.Value!, overrideOutputDataType: overrideOutputDataType, overrideFlags: flags);
                }
                TValue?[] typedValues = value.Values.Select(static tc => (TValue?)tc.Value).ToArray();

                return EnumMemberMetadata.Create<TValue>(definition, typedValues, overrideOutputDataType: overrideOutputDataType, overrideFlags: flags);
            }

            EnumMemberMetadata<EnumValue> CreateMetadataFromEnum(MetadataProviderValue definition, TypedConstant value, EnumMemberMetadataFlags flags)
            {
                MetadataDataType? overrideOutputDataType = definition.InputDataType == MetadataDataType.SystemEnum
                    ? null
                    : MetadataDataType.SystemEnum;

                if (value.Kind == TypedConstantKind.Array)
                {
                    TypeName enumTypeName;

                    if (definition.InputTypeName.IsArray)
                    {
                        var elementTypeName = definition.InputTypeName.ElementTypeName;
                        if (elementTypeName.TypeKind != TypeKind.Enum)
                            throw new InvalidOperationException("The Array Element is not an Enum type");

                        enumTypeName = elementTypeName;
                    }
                    else if (value.Type is IArrayTypeSymbol arrayTypeSymbol)
                        enumTypeName = TypeName.Parse(arrayTypeSymbol.ElementType, _knownTypes.NullableContextOptions, true);
                    else
                        throw new InvalidOperationException("Cannot determine type of Enum");

                    EnumValueCollection enumValues = new(enumTypeName, value.Values.Select(v => GetEnumValue(v, enumTypeName)).NotNull());

                    return EnumMemberMetadata.Create<EnumValue>(definition, enumValues, overrideOutputDataType: overrideOutputDataType, overrideFlags: flags);
                }

                EnumValue enumValue = GetEnumValue(value, definition.InputDataType == MetadataDataType.SystemObject
                    ? null
                    : definition.InputTypeName) ?? throw new InvalidOperationException("Enum underlying type is not supported");

                return EnumMemberMetadata.Create(definition, enumValue, overrideOutputDataType: overrideOutputDataType, overrideFlags: flags);
            }

            EnumValue? GetEnumValue(TypedConstant value, TypeName? typeName = null)
            {
                if (value.Type is not INamedTypeSymbol namedType)
                    return null;

                var underlyingType = namedType.EnumUnderlyingType?.SpecialType;
                typeName ??= TypeName.Parse(value.Type, _knownTypes.NullableContextOptions, true);

                return underlyingType switch
                {
                    SpecialType.System_Byte => new EnumValue<byte>(typeName, MetadataDataType.SystemByte, (byte)value.Value!),
                    SpecialType.System_Int16 => new EnumValue<short>(typeName, MetadataDataType.SystemInt16, (short)value.Value!),
                    SpecialType.System_Int32 => new EnumValue<int>(typeName, MetadataDataType.SystemInt32, (int)value.Value!),
                    SpecialType.System_Int64 => new EnumValue<long>(typeName, MetadataDataType.SystemInt64, (long)value.Value!),
                    SpecialType.System_SByte => new EnumValue<sbyte>(typeName, MetadataDataType.SystemSByte, (sbyte)value.Value!),
                    SpecialType.System_UInt16 => new EnumValue<ushort>(typeName, MetadataDataType.SystemUInt16, (ushort)value.Value!),
                    SpecialType.System_UInt32 => new EnumValue<uint>(typeName, MetadataDataType.SystemUInt32, (uint)value.Value!),
                    SpecialType.System_UInt64 => new EnumValue<ulong>(typeName, MetadataDataType.SystemUInt64, (ulong)value.Value!),
                    _ => null
                };
            }

            EnumMemberMetadata<TypeName?> CreateMetadataFromType(MetadataProviderValue definition, TypedConstant value, EnumMemberMetadataFlags flags)
            {
                MetadataDataType? overrideOutputDataType = definition.InputDataType == MetadataDataType.SystemType
                    ? null
                    : MetadataDataType.SystemType;

                if (value.Kind == TypedConstantKind.Array)
                {
                    TypeName?[] typeNames = [.. value.Values.Select(t => GetTypeName(t.Value))];
                    return EnumMemberMetadata.Create<TypeName?>(definition, typeNames, overrideOutputDataType: overrideOutputDataType, overrideFlags: flags);
                }
                return EnumMemberMetadata.Create(definition, GetTypeName(value.Value!), overrideOutputDataType: overrideOutputDataType, overrideFlags: flags);

                TypeName? GetTypeName(object? value) => value is ITypeSymbol typeSymbol
                    ? TypeName.Parse(typeSymbol, _knownTypes.NullableContextOptions, true)
                    : null;
            }

            EnumMemberMetadata? CreateMetadataFromConvertedValue<TValue>(MetadataProviderValue definition, TypedConstant value, TryConvertDelegate<TValue> tryConvert, Location? location, EnumMemberMetadataFlags flags)
            {
                if (definition.InputDataType != MetadataDataType.SystemString)
                {
                    Diagnostics.Add(Diagnostic.Create(MetadataValueConversionMustBeFromStringOrStringArray, location, definition.InputTypeName));
                    return null;
                }
                if (value.Kind != TypedConstantKind.Array)
                {
                    if (TryCreateMetadataForScalarValue(value, out var typedValue))
                    {
                        return EnumMemberMetadata.Create<TValue?>(definition, typedValue, overrideFlags: flags);
                    }
                    return null;
                }

                TValue[] convertedValues;

                if (!value.IsNull && value.Values.Length > 0)
                {
                    convertedValues = new TValue[value.Values.Length];

                    for (int i = 0; i < value.Values.Length; i++)
                    {
                        var rawValue = value.Values[i];

                        if (TryCreateMetadataForScalarValue(rawValue, out var typedResult))
                        {
                            convertedValues[i] = typedResult;
                        }
                    }
                }
                else
                    convertedValues = [];

                return EnumMemberMetadata.Create<TValue>(definition, convertedValues, overrideFlags: flags);

                bool TryCreateMetadataForScalarValue(TypedConstant value, [NotNullWhen(true)] out TValue? result)
                {
                    result = default;

                    if (value.IsNull)
                    {
                        return false;
                    }
                    var valueToConvert = (string?)value.Value;
                    if (CultureInfo.TryGetCultureInfo(definition.CultureName, out var cultureInfo) && tryConvert(valueToConvert, cultureInfo, out result))
                    {
                        return true;
                    }
                    Diagnostics.Add(Diagnostic.Create(MetadataValueConversionFailed, location, valueToConvert, definition.OverrideTypeName));
                    return false;
                }
            }

            EnumMemberMetadata? CreateMetadataFromObject(MetadataProviderValue definition, TypedConstant value, EnumMemberMetadataFlags flags)
            {
                if (value.IsNull)
                    return null;

                if (value.Kind == TypedConstantKind.Array)
                {
                    var rtn = CreateStronglyTypedMetadata(definition, value, flags);
                    if (rtn is not null)
                        return rtn;

                    object?[] values = new object?[value.Values.Length];

                    for (int i = 0; i < values.Length; i++)
                    {
                        var constValue = value.Values[i];

                        values[i] = constValue switch
                        {
                            { IsNull: true } => null,
                            // Multi-dimensional arrays are not a valid Attribute data type
                            { Kind: TypedConstantKind.Array } => throw new InvalidOperationException(),
                            { Kind: TypedConstantKind.Enum } => GetEnumValue(constValue),
                            { Kind: TypedConstantKind.Type, Value: ITypeSymbol type } => TypeName.Parse(type, _knownTypes.NullableContextOptions, true),
                            var v => v.Value
                        };
                    }
                    return EnumMemberMetadata.Create<object?>(definition, values, overrideFlags: flags);
                }
                else if (value.Kind == TypedConstantKind.Enum)
                    return CreateMetadataFromEnum(definition, value, flags);

                return CreateStronglyTypedMetadata(definition, value, flags);

                EnumMemberMetadata? CreateStronglyTypedMetadata(MetadataProviderValue definition, TypedConstant value, EnumMemberMetadataFlags flags)
                {
                    var type = value.Type switch
                    {
                        IArrayTypeSymbol arrayType => arrayType.ElementType,
                        var t => t
                    };
                    if (type?.TypeKind == TypeKind.Enum)
                        return CreateMetadataFromEnum(definition, value, flags);

                    return type?.SpecialType switch
                    {
                        SpecialType.System_Boolean => CreateMetadataFromLiteral<bool>(definition, value, flags, MetadataDataType.SystemBool),
                        SpecialType.System_Byte => CreateMetadataFromLiteral<byte>(definition, value, flags, MetadataDataType.SystemByte),
                        SpecialType.System_Char => CreateMetadataFromLiteral<char>(definition, value, flags, MetadataDataType.SystemChar),
                        SpecialType.System_Double => CreateMetadataFromLiteral<double>(definition, value, flags, MetadataDataType.SystemDouble),
                        SpecialType.System_Int16 => CreateMetadataFromLiteral<short>(definition, value, flags, MetadataDataType.SystemInt16),
                        SpecialType.System_Int32 => CreateMetadataFromLiteral<int>(definition, value, flags, MetadataDataType.SystemInt32),
                        SpecialType.System_Int64 => CreateMetadataFromLiteral<long>(definition, value, flags, MetadataDataType.SystemInt64),
                        SpecialType.System_Single => CreateMetadataFromLiteral<float>(definition, value, flags, MetadataDataType.SystemSingle),
                        SpecialType.System_String => CreateMetadataFromLiteral<string?>(definition, value, flags, MetadataDataType.SystemString),
                        null => null,
                        _ when _knownTypes.SystemType.Equals(type) => CreateMetadataFromType(definition, value, flags),
                        _ => null
                    };
                }
            }
        }

        private readonly struct CustomMetadataAttributeOptions(bool includeStandardEnumMethods, IEnumerable<INamedTypeSymbol> explicitMetadataProviders)
        {
            public readonly bool IncludeStandardEnumMethods = includeStandardEnumMethods;
            public readonly ImmutableArray<INamedTypeSymbol> ExplicitMetadataProviders = explicitMetadataProviders.ToImmutableArray();
        }

        private sealed class MetadataRegistry()
        {
            private readonly Dictionary<string, MetadataRegistryItem> _registry = [];

            public bool TryGetDeclaringType(string metadataName, [NotNullWhen(true)] out INamedTypeSymbol? declaringType)
            {
                declaringType = null;
                if (_registry.TryGetValue(metadataName, out var meta))
                {
                    declaringType = meta.DeclaringType;
                }
                return declaringType is not null;
            }

            public bool TryRegisterMetadataOwner(string metadataName, INamedTypeSymbol declaringType)
            {
                if (_registry.TryGetValue(metadataName, out var registryItem))
                {
                    return SymbolEqualityComparer.Default.Equals(declaringType, registryItem.DeclaringType);
                }
                _registry.Add(metadataName, new(declaringType));
                return true;
            }

            public bool TryAddAlternateId(string altIdName, string altIdValue)
            {
                if (_registry.TryGetValue(altIdName, out var item))
                {
                    item.AlternateIds ??= [];

                    return item.AlternateIds.Add(altIdValue);
                }
                return false;
            }

            private sealed class MetadataRegistryItem(INamedTypeSymbol declaringType)
            {
                public readonly INamedTypeSymbol DeclaringType = declaringType;
                public HashSet<string>? AlternateIds = null;
            }
        }
    }
}
