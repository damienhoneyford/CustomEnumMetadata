using Dahonoss.CustomEnumMetadata.Extensions;
using Dahonoss.CustomEnumMetadata.Infrastructure;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using System.Collections.Immutable;
using System.Diagnostics.CodeAnalysis;

namespace Dahonoss.CustomEnumMetadata;

public partial class CustomEnumMetadataGenerator
{
    internal static class MetadataProviderParser
    {
        public static bool TryParse(INamedTypeSymbol typeSymbol, SyntaxNode? typeSyntax, KnownTypes knownTypes, [NotNullWhen(true)] out MetadataProvider? provider)
        {
            provider = null;

            if (!typeSymbol.IsAttribute())
                return false;

            var attributes = typeSymbol.GetAttributes();
            if (attributes.IsDefaultOrEmpty || !attributes.Any(ad => knownTypes.CustomMetadataProviderAttribute.Equals(ad.AttributeClass)))
                return false;

            provider = Parse(typeSymbol, null, knownTypes);
            return true;
        }

        public static MetadataProvider Parse(INamedTypeSymbol providerSymbol, SyntaxNode? providerSyntax, KnownTypes knownTypes)
        {
            var properties = providerSymbol
                .GetMembers()
                .OfType<IPropertySymbol>()
                // Get all valid properties from the Metadata Provider
                .Where(static p => p.DeclaredAccessibility == Accessibility.Public && p.GetMethod is not null);

            var propertySyntaxes = ((ClassDeclarationSyntax?)providerSyntax)?
                .Members
                .OfType<PropertyDeclarationSyntax>()
                .ToDictionary(static syn => syn.Identifier.Text);

            return new(
                providerSymbol.ToDisplayString(DefaultDisplayNameFormat),
                providerSyntax?.GetLocation().Clone(),
                properties.Select(p =>
                {
                    MetadataDataType inputDataType = GetInputDataType(p.Type, knownTypes, out TypeName inputTypeName);
                    string? altIdAlternateName = null;
                    string? cultureName = null;
                    bool runtimeOnlyConversion = false;
                    INamedTypeSymbol? convertToType = null;
                    EnumMemberMetadataFlags flags = p
                        .GetAttributes()
                        .Aggregate(EnumMemberMetadataFlags.None, (flags, a) =>
                        {
                            if (a.AttributeClass is null)
                                return flags;

                            if (knownTypes.AlternateIdAttribute.Equals(a.AttributeClass))
                            {
                                flags |= EnumMemberMetadataFlags.IsAlternateId;

                                if (a.TryGetNamedArgument(AlternateIdOppositeGrammaticalNumberName, out var altIdAlternateNameValue) && !altIdAlternateNameValue.IsNull)
                                {
                                    altIdAlternateName = (string)altIdAlternateNameValue.Value!;
                                }
                                else
                                {
                                    if (inputTypeName.IsArray)
                                    {
                                        // Try to create a singular from the plural name using common (English) traits
                                        // Note: this is purposefully not exhaustive or using a library to handle it
                                        //       to keep this Source Generator small, light and fast
                                        if (!Pluralizer.TrySingularizePascalCaseIdentifier(p.Name, out altIdAlternateName))
                                            altIdAlternateName = null;
                                    }
                                    else
                                    {
                                        // Create the plural name
                                        altIdAlternateName = Pluralizer.PluralizePascalCaseIdentifier(p.Name);
                                    }
                                }
                            }
                            else if (knownTypes.MetadataValueAttribute.Equals(a.AttributeClass))
                            {
                                var argLookup = a.GetKeyedNamedArguments();

                                // We can ignore any requests for conversion to the same type
                                if (argLookup.TryGetValue(MetadataValueAttributeTypeOptionName, out var typedConstant) && typedConstant.Value is INamedTypeSymbol nts && !SymbolEqualityComparer.Default.Equals(p.Type, nts))
                                {
                                    convertToType = nts;
                                    flags |= EnumMemberMetadataFlags.HasConversion;
                                }
                                if (argLookup.TryGetValue(MetadataValueAttributeCultureNameOptionName, out typedConstant) && !typedConstant.IsNull && typedConstant.Value is string requestedCultureName)
                                {
                                    cultureName = requestedCultureName;
                                }
                                if (argLookup.TryGetValue(MetadataValueAttributeRuntimeOnlyConversionOptionName, out typedConstant) && typedConstant.Value is bool requestedRuntimeOnlyConversion)
                                {
                                    runtimeOnlyConversion = requestedRuntimeOnlyConversion;
                                }
                            }
                            // We can ignore any requests for conversion to the same type
                            else if (knownTypes.MetadataValueGenericAttribute.Equals(a.AttributeClass.OriginalDefinition) && a.AttributeClass.TypeArguments[0] is INamedTypeSymbol nts && !SymbolEqualityComparer.Default.Equals(p.Type, nts))
                            {
                                convertToType = nts;
                                flags |= EnumMemberMetadataFlags.HasConversion;

                                var argLookup = a.GetKeyedNamedArguments();

                                if (argLookup.TryGetValue(MetadataValueAttributeCultureNameOptionName, out var typedConstant) && !typedConstant.IsNull && typedConstant.Value is string requestedCultureName)
                                {
                                    cultureName = requestedCultureName;
                                }
                                if (argLookup.TryGetValue(MetadataValueAttributeRuntimeOnlyConversionOptionName, out typedConstant) && typedConstant.Value is bool requestedRuntimeOnlyConversion)
                                {
                                    runtimeOnlyConversion = requestedRuntimeOnlyConversion;
                                }
                            }
                            return flags;
                        });
                    MetadataDataType outputDataType = GetOutputDataType(inputDataType, inputTypeName, convertToType, knownTypes, runtimeOnlyConversion, out var outputTypeName);

                    // Make sure the output type name is an array if the input was
                    if (outputTypeName is not null && inputTypeName.IsArray && !outputTypeName.IsArray)
                        outputTypeName = outputTypeName.MakeArrayTypeName();

                    Location? location = null;

                    if (propertySyntaxes?.TryGetValue(p.Name, out var syntax) is true)
                    {
                        location = syntax.GetLocation().Clone();
                    }
                    if ((flags & EnumMemberMetadataFlags.HasConversion) != 0 && cultureName is null && !runtimeOnlyConversion)
                    {
#pragma warning disable RS1035 // Do not use APIs banned for analyzers
                        cultureName = System.Globalization.CultureInfo.CurrentCulture.Name;
#pragma warning restore RS1035 // Do not use APIs banned for analyzers
                    }
                    return new MetadataProviderValue(p.Name, inputTypeName, inputDataType, outputDataType == inputDataType ? null : outputTypeName, outputDataType, cultureName, location, flags)
                    {
                        AlternateName = altIdAlternateName
                    };
                }).ToImmutableArray().AsEquatableArray());
        }

        private static MetadataDataType GetInputDataType(ITypeSymbol type, KnownTypes knownTypes, out TypeName typeName)
        {
            typeName = TypeName.Parse(type, knownTypes.NullableContextOptions, true);

            if (type is IArrayTypeSymbol arrayType)
                type = arrayType.ElementType;

            return type.SpecialType switch
            {
                SpecialType.System_Boolean => MetadataDataType.SystemBool,
                SpecialType.System_Byte => MetadataDataType.SystemByte,
                SpecialType.System_Char => MetadataDataType.SystemChar,
                SpecialType.System_Double => MetadataDataType.SystemDouble,
                SpecialType.System_Int16 => MetadataDataType.SystemInt16,
                SpecialType.System_Int32 => MetadataDataType.SystemInt32,
                SpecialType.System_Int64 => MetadataDataType.SystemInt64,
                SpecialType.System_Object => MetadataDataType.SystemObject,
                SpecialType.System_Single => MetadataDataType.SystemSingle,
                SpecialType.System_String => MetadataDataType.SystemString,
                _ when type.TypeKind == TypeKind.Enum => MetadataDataType.SystemEnum,
                _ when knownTypes.SystemType.Equals(type, true) => MetadataDataType.SystemType,
                _ => MetadataDataType.Unsupported
            };
        }

        private static MetadataDataType GetOutputDataType(MetadataDataType inputDataType, TypeName inputDataTypeName, INamedTypeSymbol? conversionTypeSymbol, KnownTypes knownTypes, bool runtimeOnlyConversion, out TypeName? outputTypeName)
        {
            if (conversionTypeSymbol is null)
            {
                // No conversion requested, so output will be the same as input

                outputTypeName = inputDataTypeName;

                return inputDataType;
            }

            // Conversion requested, but we need to figure out if it's do-able

            outputTypeName = TypeName.Parse(conversionTypeSymbol, knownTypes.NullableContextOptions, true);

            return conversionTypeSymbol.SpecialType switch
            {
                // These are all types that can be represented within the limitations of
                // Attributes or are too open-ended (I'm looking at you System.Object)
                SpecialType.System_Boolean => MetadataDataType.Unsupported,
                SpecialType.System_Byte => MetadataDataType.Unsupported,
                SpecialType.System_Char => MetadataDataType.Unsupported,
                SpecialType.System_Double => MetadataDataType.Unsupported,
                SpecialType.System_Enum => MetadataDataType.Unsupported,
                SpecialType.System_Int16 => MetadataDataType.Unsupported,
                SpecialType.System_Int32 => MetadataDataType.Unsupported,
                SpecialType.System_Int64 => MetadataDataType.Unsupported,
                SpecialType.System_Object => MetadataDataType.Unsupported,
                SpecialType.System_Single => MetadataDataType.Unsupported,
                SpecialType.System_String => MetadataDataType.Unsupported,

                SpecialType.System_Decimal => runtimeOnlyConversion ? MetadataDataType.SystemIParsable : MetadataDataType.SystemDecimal,
                SpecialType.System_DateTime => runtimeOnlyConversion ? MetadataDataType.SystemIParsable : MetadataDataType.SystemDateTime,
                SpecialType.System_SByte => runtimeOnlyConversion ? MetadataDataType.SystemIParsable : MetadataDataType.SystemSByte,
                SpecialType.System_UInt16 => runtimeOnlyConversion ? MetadataDataType.SystemIParsable : MetadataDataType.SystemUInt16,
                SpecialType.System_UInt32 => runtimeOnlyConversion ? MetadataDataType.SystemIParsable : MetadataDataType.SystemUInt32,
                SpecialType.System_UInt64 => runtimeOnlyConversion ? MetadataDataType.SystemIParsable : MetadataDataType.SystemUInt64,
                _ when knownTypes.TryGetMetadataDataType(outputTypeName, out var dataType) => dataType switch
                {
                    MetadataDataType.SystemDateOnly or
                    MetadataDataType.SystemDateTimeOffset or
                    MetadataDataType.SystemGuid or
                    MetadataDataType.SystemHalf or
                    MetadataDataType.SystemNetIpAddress or
                    MetadataDataType.SystemTimeOnly or
                    MetadataDataType.SystemTimeSpan => runtimeOnlyConversion ? MetadataDataType.SystemIParsable : dataType,
                    _ => MetadataDataType.Unsupported,
                },
                _ => outputTypeName switch
                {
                    _ when conversionTypeSymbol.Implements(knownTypes.SystemIParsable) => MetadataDataType.SystemIParsable,
                    _ => MetadataDataType.Unsupported
                }
            };
        }
    }
}
