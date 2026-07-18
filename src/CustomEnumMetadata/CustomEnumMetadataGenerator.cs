using Dahonoss.CustomEnumMetadata.Extensions;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using System.Reflection;
using System.Runtime.CompilerServices;

[assembly: InternalsVisibleTo($"{nameof(Dahonoss)}.{nameof(Dahonoss.CustomEnumMetadata)}.Tests")]

namespace Dahonoss.CustomEnumMetadata;

[Generator(LanguageNames.CSharp)]
public sealed partial class CustomEnumMetadataGenerator : IIncrementalGenerator
{
    private const string AttributeNamespace = $"{nameof(Dahonoss)}.{nameof(CustomEnumMetadata)}.Attributes";
    internal static readonly string GeneratorName;
    internal static readonly string GeneratorVersion;
    private static readonly SymbolDisplayFormat DefaultDisplayNameFormat =
        SymbolDisplayFormat.FullyQualifiedFormat.WithGlobalNamespaceStyle(SymbolDisplayGlobalNamespaceStyle.Omitted);

    static CustomEnumMetadataGenerator()
    {
        var assembly = Assembly.GetExecutingAssembly();
        var assemblyName = assembly.GetName();
        GeneratorName = assemblyName.Name;
        GeneratorVersion = assemblyName.Version.ToString();
    }

    public void Initialize(IncrementalGeneratorInitializationContext context)
    {
        // Add the Attribute classes used to enable all of the source generation
        context.RegisterPostInitializationOutput(static postInitContext =>
        {
            postInitContext.AddEmbeddedAttributeDefinition();
            postInitContext.AddSource($"{HasCustomMetadataAttributeName}.g.cs", HasCustomMetadataAttributeClass());
            postInitContext.AddSource($"{CustomMetadataProviderAttributeName}.g.cs", CustomMetadataProviderAttributeClass());
            postInitContext.AddSource($"{AlternativeIdAttributeName}.g.cs", AlternativeIdAttributeClass());
            postInitContext.AddSource($"{MetadataValueAttributeName}.g.cs", MetadataValueAttributeClass());
            postInitContext.AddSource($"{MetadataValueAttributeName}Generic.g.cs", MetadataValueGenericAttributeClass());
        });

        // Lookup some types that we'll need in order to parse the semantic model
        var knownTypes = context.CompilationProvider
            .Select(static (compilation, _) => new KnownTypes(compilation))
            .WithTrackingName("KnownTypes");

        // Find any types decorated with a [CustomMetadataProvider] attribute
        var customMetadataProviders = context
            .SyntaxProvider
            .ForAttributeWithMetadataName(
                $"{AttributeNamespace}.{CustomMetadataProviderAttributeName}",
                static (node, _) => node is ClassDeclarationSyntax,
                static (ctx, _) => (Symbol: (INamedTypeSymbol)ctx.TargetSymbol, Syntax: ctx.TargetNode)
            )
            .Combine(knownTypes)
            .Select(static (tuple, _) => MetadataProviderParser.Parse(tuple.Left.Symbol, tuple.Left.Syntax, tuple.Right));

        var augmentedEnums = context
            .SyntaxProvider
            .ForAttributeWithMetadataName(
                $"{AttributeNamespace}.{HasCustomMetadataAttributeName}",
                static (node, _) => node is EnumDeclarationSyntax,
                static (ctx, _) => (ctx.TargetSymbol, HasCustomMetadataAttribute: ctx.Attributes[0]))
            .WithTrackingName("CustomMetadataEnums")
            .Combine(knownTypes)
            .Select(static (tuple, _) => (tuple.Left.TargetSymbol, tuple.Left.HasCustomMetadataAttribute, KnownTypes: tuple.Right))
            .WithTrackingName("CustomMetadataEnums_Plus_KnownTypes");

        var pipeline = augmentedEnums
            .Combine(customMetadataProviders.Collect())
            .Select((tuple, _) => (tuple.Left.TargetSymbol, tuple.Left.HasCustomMetadataAttribute, tuple.Left.KnownTypes, MetadataProviders: tuple.Right))
            .WithTrackingName("CustomMetadataEnums_Plus_KnownTypesAndExplicitProviders")
            .Select(static (tuple, _) =>
            {
                var model = EnumParser.Parse((INamedTypeSymbol)tuple.TargetSymbol, tuple.HasCustomMetadataAttribute, tuple.KnownTypes, tuple.MetadataProviders, out var diagnostics);
                return (model, tuple.KnownTypes, diagnostics);
            })
            .WithTrackingName("CustomMetadataEnumsResult");

        var justCode = pipeline
            .Where(static t => t.model is not null && (t.model.IncludeStandardEnumMethods || t.model.Members.Any(static m => !m.Metadata.IsEmpty)))
            .Select(static (t, _) => (EnumModel: t.model!, t.KnownTypes))
            .WithTrackingName("GeneratableCode");

        var justDiagnostics = pipeline
            .Select(static (t, _) => t.diagnostics)
            .WithTrackingName("Diagnostics");

        context.RegisterSourceOutput(justCode, static (ctx, t) => EmitCode(ctx, t.EnumModel, t.KnownTypes));

        // Project to just the diagnostics, discarding the model. ImmutableArray<Diagnostic> does not
        // implement value equality, so Roslyn's incremental pipeline uses reference equality for these
        // values — the callback fires on every compilation change. This is by design: diagnostic
        // emission is cheap, and we need fresh SourceLocation instances that are pragma-suppressible
        // (cf. https://github.com/dotnet/runtime/issues/92509).
        // No source code is generated from this pipeline — it exists solely to report diagnostics.
        context.RegisterSourceOutput(justDiagnostics, static (ctx, diagnostics) =>
        {
            foreach (var diagnostic in diagnostics)
            {
                ctx.ReportDiagnostic(diagnostic);
            }
        });
    }

    private static void EmitCode(SourceProductionContext context, EnumSpec enumModel, KnownTypes knownTypes)
    {
        context.AddSource($"{enumModel.TypeName.GetSafeTypeName()}.g.cs", Emitter.EmitExtensionClass(enumModel, knownTypes));
    }
}
