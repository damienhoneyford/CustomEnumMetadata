using Microsoft.CodeAnalysis;

namespace Dahonoss.CustomEnumMetadata.Extensions;

internal static partial class ITypeSymbolExtensions
{
    public static bool IsAttribute(this ITypeSymbol symbol)
    {
        for (var t = symbol.BaseType; t is not null; t = t.BaseType)
        {
            if (t is { MetadataName: "Attribute", ContainingType: null, ContainingNamespace: { Name: "System", ContainingNamespace.IsGlobalNamespace: true } })
                return true;
        }

        return false;
    }

    public static bool Implements(this ITypeSymbol type, Infrastructure.TypeName interfaceTypeName)
    {
        if (interfaceTypeName.IsGeneric && !interfaceTypeName.IsGenericDefinition)
            interfaceTypeName = interfaceTypeName.OriginalDefinition!;

        return type.AllInterfaces.Any(t =>
        {
            if (t.IsGenericType && !t.IsDefinition)
                t = t.OriginalDefinition;

            return interfaceTypeName.Equals(t);
        });
    }
}