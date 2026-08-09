namespace Dahonoss.CustomEnumMetadata;

public partial class CustomEnumMetadataGenerator
{
    private const string AlternativeIdAttributeName = "AlternativeIdentifierAttribute";
    private const string CustomMetadataProviderAttributeName = "CustomMetadataProviderAttribute";
    private const string HasCustomMetadataAttributeName = "HasCustomMetadataAttribute";
    private const string IncludeStandardEnumMethodsName = "IncludeStandardEnumMethods";
    private const string ExplicitMetadataProvidersName = "ExplicitMetadataProviders";
    private const string MetadataValueAttributeName = "MetadataValueAttribute";
    private const string MetadataValueAttributeTypeOptionName = "Type";
    private const string MetadataValueAttributeCultureNameOptionName = "CultureName";
    private const string MetadataValueAttributeRuntimeOnlyConversionOptionName = "RuntimeOnlyConversion";
    private const string AlternateIdOppositeGrammaticalNumberName = "ExplicitSingularOrPluralName";

    private static string AlternativeIdAttributeClass() => $$"""
        #nullable enable

        namespace {{AttributeNamespace}};

        /// <summary>
        /// Identifies a Property on a Custom Metadata Provider as being an Alternative Identifier
        /// </summary>
        [Microsoft.CodeAnalysis.Embedded]
        [System.CodeDom.Compiler.GeneratedCode("{{GeneratorName}}", "{{GeneratorVersion}}")]
        [System.AttributeUsage(System.AttributeTargets.Property | System.AttributeTargets.Parameter, AllowMultiple = false, Inherited = true)]
        internal sealed class {{AlternativeIdAttributeName}} : System.Attribute
        {
            /// <summary>
            /// Optionally specifies a value used to form method names with the opposite
            /// grammatical number to the name of the Property this Attribute is applied to,
            /// i.e. the plural or singular version depending on whether the Property is
            /// an Array or a single value
            /// </summary>
            /// <remarks>
            /// If this value is <see langword="null"/> (the default) then the name of
            /// the Property this attribute is applied to is used with some simple English
            /// language rules applied
            /// </remarks>
            public string? {{AlternateIdOppositeGrammaticalNumberName}} { get; set; }
        }
        """;

    private static string CustomMetadataProviderAttributeClass() => $$"""
        namespace {{AttributeNamespace}};

        /// <summary>
        /// Identifies an Attribute class as a provider of custom metadata for values of an enumerated type
        /// </summary>
        [Microsoft.CodeAnalysis.Embedded]
        [System.CodeDom.Compiler.GeneratedCode("{{GeneratorName}}", "{{GeneratorVersion}}")]
        [System.AttributeUsage(System.AttributeTargets.Class, AllowMultiple = false, Inherited = true)]
        internal sealed class {{CustomMetadataProviderAttributeName}} : System.Attribute {}
        """;

    private static string HasCustomMetadataAttributeClass() => $$"""
        #nullable enable

        namespace {{AttributeNamespace}};

        /// <summary>
        /// Identifies an enumerated type as a custom metadata target
        /// </summary>
        [Microsoft.CodeAnalysis.Embedded]
        [System.CodeDom.Compiler.GeneratedCode("{{GeneratorName}}", "{{GeneratorVersion}}")]
        [System.AttributeUsage(System.AttributeTargets.Enum, AllowMultiple = false, Inherited = true)]
        internal sealed class {{HasCustomMetadataAttributeName}} : System.Attribute
        {
            /// <summary>
            /// Specifies whether standard <see cref="System.Enum" /> methods such as
            /// <see cref="Enum.Parse{TEnum}(string)" />, <see cref="System.Enum.TryParse{TEnum}(string, out TEnum)" />,
            /// <see cref="Enum.IsDefined{TEnum}(TEnum)" /> should be included in the generated
            /// extension class
            /// </summary>
            /// <remarks>The default value is <see langword="true" /></remarks>
            public bool {{IncludeStandardEnumMethodsName}} { get; set; } = true;

            /// <summary>
            /// Specifies the <see cref="System.Type" /> of one or more <see cref="System.Attribute" />
            /// decendents that should contribute to available metadata for the enumerated type
            /// </summary>
            /// <remarks>
            /// The default value is <see langword="null" />, meaning that only implicit
            /// Metadata Providers will contribute metadata
            /// </remarks>
            public System.Type[]? {{ExplicitMetadataProvidersName}} { get; set; } = null;
        }
        """;

    private const string MetadataValueAttributeCommonProperties = $$"""
            /// <summary>
            /// Specifies the name of the culture to use for conversion operations, or
            /// <see langword="null" /> to use <see cref="System.Globalization.CultureInfo.CurrentCulture" />
            /// </summary>
            /// <remarks>
            /// The default value is <see langword="null" />, meaning that the
            /// <see cref="System.Globalization.CultureInfo.CurrentCulture" /> is used.
            /// <para>
            /// When <see langword="null" /> and the <see cref="{{MetadataValueAttributeRuntimeOnlyConversionOptionName}}" />
            /// option is not set, the Current Culture at the point of compilation is used,
            /// regardless of whether the conversion actually happens at compilation or runtime.
            /// </para>
            /// </remarks>
            public string? {{MetadataValueAttributeCultureNameOptionName}} { get; set; }
        
            /// <summary>
            /// Specifies whether the conversion should always happen at runtime or whether
            /// it is allowed to be done during the compilation process if supported.
            /// </summary>
            /// <remarks>
            /// The default value is <see langword="false" />, meaning that conversions may
            /// be done during compilation if supported.
            /// </remarks>
            public bool {{MetadataValueAttributeRuntimeOnlyConversionOptionName}} { get; set; }
        """;

    private static string MetadataValueAttributeClass() => $$"""
        #nullable enable

        namespace {{AttributeNamespace}};

        /// <summary>
        /// Allows customisation of the associated metadata value
        /// </summary>
        [Microsoft.CodeAnalysis.Embedded]
        [System.CodeDom.Compiler.GeneratedCode("{{GeneratorName}}", "{{GeneratorVersion}}")]
        [System.AttributeUsage(System.AttributeTargets.Property, AllowMultiple = false, Inherited = true)]
        internal sealed class {{MetadataValueAttributeName}} : System.Attribute
        {
            /// <summary>
            /// Specifies the <see cref="System.Type" /> to convert this metadata value
            /// in to, which must implement the <see cref="System.IParsable{TSelf}" />
            /// interface
            /// </summary>
            /// <remarks>
            /// The default value is <see langword="null" />, meaning that the type is
            /// left unchanged from the declaration
            /// </remarks>
            public System.Type? {{MetadataValueAttributeTypeOptionName}} { get; set; }

        {{MetadataValueAttributeCommonProperties}}
        }
        """;


    private static string MetadataValueGenericAttributeClass() => $$"""
        #nullable enable

        namespace {{AttributeNamespace}};

        /// <summary>
        /// Allows customisation of the associated metadata value
        /// </summary>
        /// <typeparam name="T">
        /// Specifies the Type to convert this metadata value in to, which must implement
        /// the <see cref="System.IParsable{TSelf}" /> interface
        /// </typeparam>
        [Microsoft.CodeAnalysis.Embedded]
        [System.CodeDom.Compiler.GeneratedCode("{{GeneratorName}}", "{{GeneratorVersion}}")]
        [System.AttributeUsage(System.AttributeTargets.Property, AllowMultiple = false, Inherited = true)]
        internal sealed class {{MetadataValueAttributeName}}<T> : System.Attribute
            where T : System.IParsable<T>
        {
        {{MetadataValueAttributeCommonProperties}}
        }
        """;
}
