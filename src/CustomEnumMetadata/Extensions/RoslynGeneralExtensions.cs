using Dahonoss.CustomEnumMetadata.Infrastructure;
using Microsoft.CodeAnalysis;

namespace Dahonoss.CustomEnumMetadata.Extensions;

internal static class RoslynGeneralExtensions
{
    extension(Location location)
    {
        internal Location Clone()
        {
            return CacheableLocation
                .FromLocation(location)
                .ToLocation();
        }
    }

    extension(SyntaxReference? syntaxReference)
    {
        internal Location? GetLocation()
        {
            if (syntaxReference is null)
                return null;

            return Location.Create(syntaxReference.SyntaxTree, syntaxReference.Span);
        }
    }

    extension(AttributeData attributeData)
    {
        internal bool TryGetNamedArgument(string name, out TypedConstant value)
        {
            value = default;

            foreach (var attr in attributeData.NamedArguments)
            {
                if (attr.Key == name)
                {
                    value = attr.Value;
                    return true;
                }
            }
            return false;
        }

        internal Dictionary<string, TypedConstant> GetKeyedNamedArguments()
        {
            return attributeData
                .NamedArguments
                .ToDictionary(static k => k.Key, static v => v.Value);
        }
    }
}
