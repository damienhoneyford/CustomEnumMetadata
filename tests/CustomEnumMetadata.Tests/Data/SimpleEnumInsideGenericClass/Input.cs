using Dahonoss.CustomEnumMetadata.Attributes;

namespace Dahonoss.Tests;

public class TestGenericOuterClass<T1, T2>
{
    public class TestGenericMiddleClass<T3, T4>
    {
        [HasCustomMetadata(IncludeStandardEnumMethods = true)]
        public enum SimpleEnumInsideGenericClass
        {
            First
        }
    }
}