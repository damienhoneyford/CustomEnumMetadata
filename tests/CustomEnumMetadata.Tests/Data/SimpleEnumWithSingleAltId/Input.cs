using Dahonoss.CustomEnumMetadata.Attributes;

[AttributeUsage(AttributeTargets.Field, AllowMultiple = false, Inherited = true)]
[CustomMetadataProvider]
public class MyMetadataAttribute : System.Attribute
{
    [AlternativeIdentifier]
    public string Name { get; set; }
    public string? Description { get; set; }
}

[HasCustomMetadata(IncludeStandardEnumMethods = false)]
public enum SimpleEnumWithSingleAltId
{
    [MyMetadata(Name = "Lorien", Description = "The First One")]
    First
}