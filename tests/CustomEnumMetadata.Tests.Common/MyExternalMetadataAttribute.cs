using Dahonoss.CustomEnumMetadata.Attributes;

namespace Dahonoss.CustomEnumMetadata.Tests.Common;

[AttributeUsage(AttributeTargets.Field, AllowMultiple = false)]
[CustomMetadataProvider]
public sealed class MyExternalMetadataAttribute : Attribute
{
    public string? ExternalValue { get; set; }
}
