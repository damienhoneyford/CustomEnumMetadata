using Dahonoss.CustomEnumMetadata.Attributes;

[AttributeUsage(AttributeTargets.Field, AllowMultiple = false, Inherited = true)]
[CustomMetadataProvider]
public class MyMetadataAttribute : System.Attribute
{
    [MetadataValue(Type = typeof(System.Numerics.BigInteger), CultureName = "de-DE")]
    public string? AssociatedValue { get; set; }
}

[HasCustomMetadata(IncludeStandardEnumMethods = false)]
public enum SimpleEnumWithBigIntegerConversionAndSpecificCulture
{
    [MyMetadata(AssociatedValue = "789456123456789456123456789123456789")]
    MyBankBalanceAfterReleasingThisSoftware
}
