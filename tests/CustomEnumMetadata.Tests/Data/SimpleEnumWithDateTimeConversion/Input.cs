using Dahonoss.CustomEnumMetadata.Attributes;

[AttributeUsage(AttributeTargets.Field, AllowMultiple = false, Inherited = true)]
[CustomMetadataProvider]
public class MyMetadataAttribute : System.Attribute
{
    [MetadataValue(Type = typeof(System.DateTime))]
    public required string AssociatedDate { get; set; }
}

[HasCustomMetadata(IncludeStandardEnumMethods = false)]
public enum SimpleEnumWithDateTimeConversion
{
    [MyMetadata(AssociatedDate = "2026-12-25")]
    Christmas
}
