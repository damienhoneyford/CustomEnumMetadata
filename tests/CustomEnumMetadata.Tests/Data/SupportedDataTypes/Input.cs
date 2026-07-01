using System;
using System.Collections.Generic;
using Dahonoss.CustomEnumMetadata.Attributes;

[AttributeUsage(AttributeTargets.Field, AllowMultiple = false, Inherited = true)]
[CustomMetadataProvider]
public class MyMetadataAttribute : System.Attribute
{
    {{MetadataValueAttribute}}
    public {{DataType}} Value { get; set; }
}

[HasCustomMetadata(IncludeStandardEnumMethods = false)]
public enum SimpleEnumToTestDataType
{
    [MyMetadata(Value = {{Value}})]
    First
}