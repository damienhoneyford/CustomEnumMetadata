using Dahonoss.CustomEnumMetadata.Infrastructure;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using System.Diagnostics.CodeAnalysis;

namespace Dahonoss.CustomEnumMetadata;

public partial class CustomEnumMetadataGenerator
{
    internal sealed class KnownTypes : IEquatable<KnownTypes>
    {
        // This field stops us being able to make KnownTypes a record :-(
        private readonly Dictionary<TypeName, MetadataDataType> _knownTypeLookup = [];

        public KnownTypes(Compilation compilation)
        {
            SystemBoolean = GetSpecialTypeName(SpecialType.System_Boolean);
            SystemByte = GetSpecialTypeName(SpecialType.System_Byte);
            SystemChar = GetSpecialTypeName(SpecialType.System_Char);
            SystemDateOnly = AddTypeMapping(GetTypeName("System.DateOnly", TypeKind.Struct), MetadataDataType.SystemDateOnly);
            SystemDateTime = GetSpecialTypeName(SpecialType.System_DateTime);
            SystemDateTimeOffset = AddTypeMapping(GetRequiredTypeName("System.DateTimeOffset", TypeKind.Struct), MetadataDataType.SystemDateTimeOffset);
            SystemDouble = GetSpecialTypeName(SpecialType.System_Double);
            SystemGuid = AddTypeMapping(GetRequiredTypeName("System.Guid", TypeKind.Struct), MetadataDataType.SystemGuid);
            SystemHalf = AddTypeMapping(GetTypeName("System.Half", TypeKind.Struct), MetadataDataType.SystemHalf);
            SystemInt16 = GetSpecialTypeName(SpecialType.System_Int16);
            SystemInt32 = GetSpecialTypeName(SpecialType.System_Int32);
            SystemInt64 = GetSpecialTypeName(SpecialType.System_Int64);
            SystemInt128 = AddTypeMapping(GetTypeName("System.Int128", TypeKind.Struct), MetadataDataType.SystemIParsable);
            SystemIParsable = GetRequiredTypeName("System.IParsable`1", TypeKind.Interface);
            SystemNetIpAddress = AddTypeMapping(GetTypeName("System.Net.IPAddress", TypeKind.Class), MetadataDataType.SystemNetIpAddress);
            SystemNetIpNetwork = AddTypeMapping(GetTypeName("System.Net.IPNetwork", TypeKind.Struct), MetadataDataType.SystemIParsable);
            SystemObject = GetSpecialTypeName(SpecialType.System_Object);
            SystemString = AddTypeMapping(GetSpecialTypeName(SpecialType.System_String), MetadataDataType.SystemString);
            SystemStringArray = AddTypeMapping(SystemString.MakeArrayTypeName(), MetadataDataType.SystemString);
            SystemSingle = GetSpecialTypeName(SpecialType.System_Single);
            SystemTimeOnly = AddTypeMapping(GetTypeName("System.TimeOnly", TypeKind.Struct), MetadataDataType.SystemTimeOnly);
            SystemTimeSpan = AddTypeMapping(GetRequiredTypeName("System.TimeSpan", TypeKind.Struct), MetadataDataType.SystemTimeSpan);
            SystemType = AddTypeMapping(GetRequiredTypeName("System.Type", TypeKind.Class), MetadataDataType.SystemType)!;
            SystemUInt128 = AddTypeMapping(GetTypeName("System.UInt128", TypeKind.Struct), MetadataDataType.SystemIParsable);

            CustomMetadataProviderAttribute = GetRequiredTypeName($"{AttributeNamespace}.{CustomMetadataProviderAttributeName}", TypeKind.Class);
            AlternateIdAttribute = GetRequiredTypeName($"{AttributeNamespace}.{AlternativeIdAttributeName}", TypeKind.Class);
            MetadataValueAttribute = GetRequiredTypeName($"{AttributeNamespace}.{MetadataValueAttributeName}", TypeKind.Class);
            MetadataValueGenericAttribute = GetRequiredTypeName($"{AttributeNamespace}.{MetadataValueAttributeName}`1", TypeKind.Class);

            ImmutableArray = GetRequiredTypeName("System.Collections.Immutable.ImmutableArray`1", TypeKind.Struct);

            if (compilation is CSharpCompilation cSharpCompilation)
            {
                LanguageVersion = cSharpCompilation.LanguageVersion;

                GlobalUsings = cSharpCompilation.Options.Usings.AsEquatableArray();
            }
            else
            {
                LanguageVersion = LanguageVersion.Default;

                GlobalUsings = [];
            }

            NullableContextOptions = compilation.Options.NullableContextOptions;

            TypeName? GetTypeName(string fullyQualifiedTypeName, TypeKind kind)
            {
                var rtn = compilation.GetTypeByMetadataName(fullyQualifiedTypeName);

                if (rtn is not null && rtn.TypeKind != kind)
                    throw new InvalidOperationException($"The type '{rtn.Name}' has kind '{rtn.TypeKind}', not '{kind}'");

                return rtn is null
                    ? null
                    : TypeName.Parse(rtn, NullableContextOptions, true);
            }
            TypeName GetRequiredTypeName(string fullyQualifiedTypeName, TypeKind kind)
            {
                return GetTypeName(fullyQualifiedTypeName, kind)
                    ?? throw new InvalidOperationException($"Cannot find required type '{fullyQualifiedTypeName}'");
            }
            TypeName GetSpecialTypeName(SpecialType specialType) =>
                TypeName.Parse(compilation.GetSpecialType(specialType), NullableContextOptions, true);

            [return: NotNullIfNotNull(nameof(typeName))] TypeName? AddTypeMapping(TypeName? typeName, MetadataDataType dataType)
            {
                if (typeName is not null)
                    _knownTypeLookup.Add(typeName, dataType);

                return typeName;
            }
        }

        public TypeName SystemBoolean { get; }
        public TypeName SystemByte { get; }
        public TypeName SystemChar { get; }
        public TypeName? SystemDateOnly { get; }
        public TypeName SystemDateTime { get; }
        public TypeName SystemDateTimeOffset { get; }
        public TypeName SystemDouble { get; }
        public TypeName SystemGuid { get; }
        public TypeName? SystemHalf { get; }
        public TypeName SystemInt16 { get; }
        public TypeName SystemInt32 { get; }
        public TypeName SystemInt64 { get; }
        public TypeName? SystemInt128 { get; }
        public TypeName SystemIParsable { get; }
        public TypeName? SystemNetIpAddress { get; }
        public TypeName? SystemNetIpNetwork { get; }
        public TypeName SystemObject { get; }
        public TypeName SystemSingle { get; }
        public TypeName SystemString { get; }
        public TypeName SystemStringArray { get; }
        public TypeName? SystemTimeOnly { get; }
        public TypeName SystemTimeSpan { get; }
        public TypeName SystemType { get; }
        public TypeName? SystemUInt128 { get; }
        public TypeName CustomMetadataProviderAttribute { get; }
        public TypeName AlternateIdAttribute { get; }
        public TypeName MetadataValueAttribute { get; }
        public TypeName MetadataValueGenericAttribute { get; }
        public TypeName ImmutableArray { get; }

        public LanguageVersion LanguageVersion { get; }

        public NullableContextOptions NullableContextOptions { get; }

        public EquatableArray<string> GlobalUsings { get; }

        public bool TryGetMetadataDataType(TypeName typeName, out MetadataDataType dataType)
        {
            return _knownTypeLookup.TryGetValue(typeName, out dataType);
        }

        public override bool Equals(object obj)
        {
            if (obj is KnownTypes otherKnownTypes)
                return Equals(otherKnownTypes);

            return false;
        }

        public bool Equals(KnownTypes other)
        {
            return SystemDateOnly == other.SystemDateOnly &&
                   SystemDateTimeOffset == other.SystemDateTimeOffset &&
                   SystemGuid == other.SystemGuid &&
                   SystemHalf == other.SystemHalf &&
                   SystemInt128 == other.SystemInt128 &&
                   SystemIParsable == other.SystemIParsable &&
                   SystemNetIpAddress == other.SystemNetIpAddress &&
                   SystemNetIpNetwork == other.SystemNetIpNetwork &&
                   SystemObject == other.SystemObject &&
                   SystemString == other.SystemString &&
                   SystemStringArray == other.SystemStringArray &&
                   SystemTimeOnly == other.SystemTimeOnly &&
                   SystemTimeSpan == other.SystemTimeSpan &&
                   SystemType == other.SystemType &&
                   SystemUInt128 == other.SystemUInt128 &&
                   CustomMetadataProviderAttribute == other.CustomMetadataProviderAttribute &&
                   AlternateIdAttribute == other.AlternateIdAttribute &&
                   MetadataValueAttribute == other.MetadataValueAttribute &&
                   ImmutableArray == other.ImmutableArray &&
                   LanguageVersion == other.LanguageVersion &&
                   NullableContextOptions == other.NullableContextOptions &&
                   GlobalUsings == other.GlobalUsings;
        }

        public override int GetHashCode()
        {
            var hashCode = new HashCode();
            hashCode.Add(SystemDateOnly);
            hashCode.Add(SystemDateTimeOffset);
            hashCode.Add(SystemGuid);
            hashCode.Add(SystemHalf);
            hashCode.Add(SystemInt128);
            hashCode.Add(SystemIParsable);
            hashCode.Add(SystemNetIpAddress);
            hashCode.Add(SystemNetIpNetwork);
            hashCode.Add(SystemObject);
            hashCode.Add(SystemString);
            hashCode.Add(SystemStringArray);
            hashCode.Add(SystemTimeOnly);
            hashCode.Add(SystemTimeSpan);
            hashCode.Add(SystemType);
            hashCode.Add(SystemUInt128);
            hashCode.Add(CustomMetadataProviderAttribute);
            hashCode.Add(AlternateIdAttribute);
            hashCode.Add(MetadataValueAttribute);
            hashCode.Add(ImmutableArray);
            hashCode.Add(LanguageVersion);
            hashCode.Add(NullableContextOptions);
            hashCode.Add(GlobalUsings);

            return hashCode.ToHashCode();
        }
    }
}
