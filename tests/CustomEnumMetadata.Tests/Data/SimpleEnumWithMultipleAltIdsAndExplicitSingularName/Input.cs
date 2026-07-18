using Dahonoss.CustomEnumMetadata.Attributes;

[AttributeUsage(AttributeTargets.Field, AllowMultiple = false, Inherited = true)]
[CustomMetadataProvider]
public class MyMetadataAttribute : System.Attribute
{
    [AlternativeIdentifier(ExplicitSingularOrPluralName = "Moniker")]
    public string[] Names { get; set; }
    public string? Description { get; set; }
}

[HasCustomMetadata(IncludeStandardEnumMethods = false)]
public enum SimpleEnumWithMultipleAltIdsAndExplicitSingularName
{
    [MyMetadata(Names = ["Lorien", "1stOne"], Description = "The First One")]
    First
}