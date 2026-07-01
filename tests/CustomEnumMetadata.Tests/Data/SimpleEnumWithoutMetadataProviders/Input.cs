using Dahonoss.CustomEnumMetadata.Attributes;
using System.ComponentModel;

[HasCustomMetadata(IncludeStandardEnumMethods = false)]
public enum SimpleEnumWithoutMetadataProviders
{
    [Description("The First One")]
    First
}