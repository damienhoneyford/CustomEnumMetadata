using Dahonoss.CustomEnumMetadata.Attributes;

[AttributeUsage(AttributeTargets.Field, AllowMultiple = false, Inherited = true)]
[CustomMetadataProvider]
public class MyMetadataAttribute : System.Attribute
{
    [AlternativeIdentifier(ExplicitSingularOrPluralName = "Monikers")]
    public string Name { get; set; }
    public string? Description { get; set; }
}

[HasCustomMetadata(IncludeStandardEnumMethods = false)]
public enum SimpleEnumWithSingleAltIdAndExplicitPluralName
{
    [MyMetadata(Name = "Lorien", Description = "The First One")]
    First
}