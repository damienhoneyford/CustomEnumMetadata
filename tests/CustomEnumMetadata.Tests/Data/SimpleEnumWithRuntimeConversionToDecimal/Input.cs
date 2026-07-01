using Dahonoss.CustomEnumMetadata.Attributes;

[AttributeUsage(AttributeTargets.Field, AllowMultiple = false, Inherited = true)]
[CustomMetadataProvider]
public class MyMetadataAttribute : System.Attribute
{
    [MetadataValue(Type = typeof(decimal), RuntimeOnlyConversion = true)]
    public string? AssociatedValue { get; set; }
}

[HasCustomMetadata(IncludeStandardEnumMethods = false)]
public enum SimpleEnumWithRuntimeConversionToDecimal
{
    [MyMetadata(AssociatedValue = "3.14159265359")]
    SweetOrSavouryTheyreSoTasty
}
