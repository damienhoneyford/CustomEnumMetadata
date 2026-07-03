using Dahonoss.CustomEnumMetadata.Attributes;
using Dahonoss.CustomEnumMetadata.Tests.Common;

[HasCustomMetadata(IncludeStandardEnumMethods = false)]
public enum TestEnum
{
    [MyExternalMetadata(ExternalValue = "Test!")]
    First
}