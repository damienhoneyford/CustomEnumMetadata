using Dahonoss.CustomEnumMetadata.Attributes;

public class MyMetadataAttribute : System.Attribute
{
    private int _internalValue = 43;

    internal int InternalValue { set { _internalValue = value; } }
    public required string Description { get; set; }
}

[HasCustomMetadata(ExplicitMetadataProviders = [typeof(MyMetadataAttribute)], IncludeStandardEnumMethods = false)]
public enum SimpleEnumWithOnlyPublicMetadataProperties
{
    [MyMetadata(Description = "The First One")]
    First
}