using Microsoft.CodeAnalysis;

namespace Dahonoss.CustomEnumMetadata;

public partial class CustomEnumMetadataGenerator
{
    private const string DiagnosticCategory = "Enum Metadata";

    public static readonly DiagnosticDescriptor LanguageVersionTooLow = new("CEM000", "Language version too low",
        "C# Language version 14 or later is required to use this package", DiagnosticCategory, DiagnosticSeverity.Error, isEnabledByDefault: true);
    public static readonly DiagnosticDescriptor MetadataNameAlreadyInUse = new("CEM001", "Metadata Name in use",
        "The metadata name '{0}' is defined by another type and will be ignored", DiagnosticCategory, DiagnosticSeverity.Warning, isEnabledByDefault: true);
    public static readonly DiagnosticDescriptor MetadataPropertyCannotBeDetermined = new("CEM002", "Metadata Property cannot be determined",
        "There is no corresponding property for the constructor parameter '{0}' so its value will be ignored", DiagnosticCategory, DiagnosticSeverity.Warning, isEnabledByDefault: true);
    public static readonly DiagnosticDescriptor AlternateIdPropertyMustBeStringOrStringArray = new("CEM003", "Alternative Identifier has incorrect type",
        "Alternative Identifiers must be of type 'string' or 'string[]' but is '{0}'", DiagnosticCategory, DiagnosticSeverity.Error, isEnabledByDefault: true);
    public static readonly DiagnosticDescriptor AlternateIdNull = new("CEM004", "Alternative Identifiers are invalid",
        "Alternative Identifiers cannot be 'null'", DiagnosticCategory, DiagnosticSeverity.Error, isEnabledByDefault: true);
    public static readonly DiagnosticDescriptor AlternateIdInvalid = new("CEM005", "Alternative Identifiers are invalid",
        "Alternative Identifiers must be unique, but '{0}' is defined on another member", DiagnosticCategory, DiagnosticSeverity.Error, isEnabledByDefault: true);
    public static readonly DiagnosticDescriptor MetadataProviderMustBeAttributeClass = new("CEM006", "Invalid Metadata Provider",
        "The Type '{0}' cannot be used as a Metadata Provider as it is not an Attribute class", DiagnosticCategory, DiagnosticSeverity.Error, isEnabledByDefault: true);
    public static readonly DiagnosticDescriptor MetadataValueConversionMustBeFromStringOrStringArray = new("CEM007", "Invalid Metadata Value",
        "Metadata values can only be converted from 'string' or 'string[]', not '{0}'", DiagnosticCategory, DiagnosticSeverity.Error, isEnabledByDefault: true);
    public static readonly DiagnosticDescriptor MetadataValueInvalidConversion = new("CEM008", "Invalid Metadata Value",
        "Metadata values can only be converted to a type that implements 'IParsable<TSelf>', which '{0}' does not", DiagnosticCategory, DiagnosticSeverity.Error, isEnabledByDefault: true);
    public static readonly DiagnosticDescriptor MetadataValueConversionFailed = new("CEM009", "Invalid Metadata Value",
        "The Metadata value '{0}' cannot be converted to '{1}'", DiagnosticCategory, DiagnosticSeverity.Error, isEnabledByDefault: true);
    public static readonly DiagnosticDescriptor CustomMetadataProvidersShouldNotBeExplicitlyAdded = new("CEM010", "Invalid Metadata Provider",
        "The Type '{0}' has a CustomMetadataProviderAttribute and does not need to be registered explicitly", DiagnosticCategory, DiagnosticSeverity.Warning, isEnabledByDefault: true);
    public static readonly DiagnosticDescriptor UnsupportedAccessibility = new("CEM011", "Invalid Accessibility",
        "The enumerated type must be Internal or Public to use Custom Metadata", DiagnosticCategory, DiagnosticSeverity.Error, isEnabledByDefault: true);
    public static readonly DiagnosticDescriptor AlternateIdNeedsExplicitPrimaryIdentifier = new("CEM012", "Alternative Identifier needs explicit name for Primary Identifier",
        $"A Primary Identifier Name must be explicitly set for the Alternative Identifier '{{0}}' using the {AlternateIdOppositeGrammaticalNumberName} Property on {AlternativeIdAttributeName}", DiagnosticCategory, DiagnosticSeverity.Error, isEnabledByDefault: true);
    public static readonly DiagnosticDescriptor AlternateIdSingularOrPluralNameClash = new("CEM013", "Alternative Identifier Singular or Plural Name must be unique",
        "The Singular or Plural Name '{0}' for the Alternative Identifier '{1}' is not unique", DiagnosticCategory, DiagnosticSeverity.Error, isEnabledByDefault: true);
    public static readonly DiagnosticDescriptor AlternateIdPrimaryIdentifierInvalid = new("CEM014", "Primary Alternative Identifier Name must be a valid C# identifier",
        "The Primary Identifier Name '{0}' for the Alternative Identifier '{1}' is not a valid C# identifier", DiagnosticCategory, DiagnosticSeverity.Error, isEnabledByDefault: true);
    public static readonly DiagnosticDescriptor MetadataNameClashesWithStandardEnumMethod = new("CEM015", "Metadata Name cannot be the same as a Standard Enum Method",
        "The Metadata Name '{0}' conflicts with a Standard Enum method; disable inclusion of Standard Enum Methods or rename the Metadata Property", DiagnosticCategory, DiagnosticSeverity.Error, isEnabledByDefault: true);
    public static readonly DiagnosticDescriptor MetadataValueUnsupportedType = new("CEM016", "Invalid Metadata Value",
        "Conversion to type '{0}' is either not supported or is redundant as it is a standard Attribute data type and should be used directly", DiagnosticCategory, DiagnosticSeverity.Error, isEnabledByDefault: true);
}
