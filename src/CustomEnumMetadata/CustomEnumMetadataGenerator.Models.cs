using Dahonoss.CustomEnumMetadata.Extensions;
using Dahonoss.CustomEnumMetadata.Infrastructure;
using Microsoft.CodeAnalysis;
using System.Collections;
using System.Collections.Immutable;
using System.Diagnostics.CodeAnalysis;

namespace Dahonoss.CustomEnumMetadata;

public partial class CustomEnumMetadataGenerator
{
    [Flags]
    internal enum EnumMemberMetadataFlags
    {
        None = 0,
        IsAlternateId = 1,
        HasConversion = 2
    }

    internal enum MetadataDataType
    {
        Unsupported,
        SystemBool,
        SystemByte,
        SystemChar,
        SystemDateOnly,
        SystemDateTime,
        SystemDateTimeOffset,
        SystemDecimal,
        SystemDouble,
        SystemGuid,
        SystemHalf,
        SystemEnum,
        SystemInt16,
        SystemInt32,
        SystemInt64,
        SystemIParsable,
        SystemNetIpAddress,
        SystemObject,
        SystemSByte,
        SystemSingle,
        SystemString,
        SystemTimeOnly,
        SystemTimeSpan,
        SystemType,
        SystemUInt16,
        SystemUInt32,
        SystemUInt64
    }

    internal abstract record class EnumValue(TypeName TypeName, MetadataDataType UnderlyingDataType)
    {
        public EnumValue<TInt>? As<TInt>() => this as EnumValue<TInt>;
    }
    internal sealed record class EnumValue<TInt>(TypeName TypeName, MetadataDataType UnderlyingDataType, TInt Value) : EnumValue(TypeName, UnderlyingDataType);

    internal sealed class EnumValueCollection(TypeName enumTypeName, params IEnumerable<EnumValue> enumValues) : IReadOnlyList<EnumValue>
    {
        private readonly ImmutableArray<EnumValue> _enumValues = [..enumValues];

        public TypeName EnumTypeName { get; } = enumTypeName;

        public int Count => _enumValues.Length;

        public EnumValue this[int index] => _enumValues[index];

        public IEnumerator<EnumValue> GetEnumerator() => ((IEnumerable<EnumValue>)_enumValues).GetEnumerator();

        IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
    }

    internal abstract class Metadata(string name, TypeName inputTypeName, MetadataDataType inputDataType, TypeName? overrideTypeName, MetadataDataType outputDataType, string? cultureName, EnumMemberMetadataFlags flags)
        : IEquatable<Metadata>
    {
        public string Name { get; } = name;
        public string? AlternateName { get; init; }
        public TypeName InputTypeName { get; } = inputTypeName;
        public MetadataDataType InputDataType { get; } = inputDataType;
        public virtual bool IsArray => TypeName.IsArray;
        public TypeName? OverrideTypeName { get; } = overrideTypeName;
        public MetadataDataType OutputDataType { get; } = outputDataType;
        public string? CultureName { get; } = cultureName;
        public EnumMemberMetadataFlags Flags { get; } = flags;

        public bool HasConversion => (Flags & EnumMemberMetadataFlags.HasConversion) == EnumMemberMetadataFlags.HasConversion;

        public bool HasRuntimeConversion => OutputDataType == MetadataDataType.SystemIParsable;

        public bool IsSupported => OutputDataType != MetadataDataType.Unsupported;

        public bool IsAltId => (Flags & EnumMemberMetadataFlags.IsAlternateId) == EnumMemberMetadataFlags.IsAlternateId;

        public TypeName TypeName => OverrideTypeName ?? InputTypeName;

        public virtual bool Equals(Metadata? other)
        {
            if (other is null)
                return false;

            if (ReferenceEquals(this, other))
                return true;

            return Name == other.Name &&
                   AlternateName == other.AlternateName &&
                   InputTypeName == other.InputTypeName &&
                   InputDataType == other.InputDataType &&
                   OverrideTypeName == other.OverrideTypeName &&
                   OutputDataType == other.OutputDataType &&
                   CultureName == other.CultureName &&
                   Flags == other.Flags;
        }

        public override bool Equals(object obj)
        {
            if (obj is Metadata metadata)
                return Equals(metadata);

            return false;
        }

        public override int GetHashCode()
        {
            HashCode rtn = new();
            rtn.Add(Name);
            rtn.Add(AlternateName);
            rtn.Add(InputTypeName);
            rtn.Add(InputDataType);
            rtn.Add(OverrideTypeName);
            rtn.Add(OutputDataType);
            rtn.Add(CultureName);
            rtn.Add(Flags);

            return rtn.ToHashCode();
        }
    }

    internal class EnumMemberMetadata : Metadata, IEquatable<EnumMemberMetadata>
    {
        protected EnumMemberMetadata(string name, TypeName inputTypeName, MetadataDataType inputDataType, TypeName? overrideTypeName, MetadataDataType outputDataType, string? cultureName, EnumMemberMetadataFlags flags)
            : base(name, inputTypeName, inputDataType, overrideTypeName, outputDataType, cultureName, flags)
        {
        }

        public EnumMemberMetadata<TValue>? As<TValue>()
        {
            return this as EnumMemberMetadata<TValue>;
        }

        public virtual bool IsNull { get; } = true;

        public virtual bool Equals(EnumMemberMetadata other)
        {
            return OutputDataType switch
            {
                MetadataDataType.SystemBool => As<bool?>()!.Equals(other.As<bool?>()),
                MetadataDataType.SystemByte => As<byte?>()!.Equals(other.As<byte?>()),
                MetadataDataType.SystemChar => As<char?>()!.Equals(other.As<char?>()),
                MetadataDataType.SystemDateOnly => As<DateTime?>()!.Equals(other.As<DateTime?>()),
                MetadataDataType.SystemDateTime => As<DateTime?>()!.Equals(other.As<DateTime?>()),
                MetadataDataType.SystemDateTimeOffset => As<DateTimeOffset?>()!.Equals(other.As<DateTimeOffset?>()),
                MetadataDataType.SystemDecimal => As<decimal?>()!.Equals(other.As<decimal?>()),
                MetadataDataType.SystemDouble => As<double?>()!.Equals(other.As<double?>()),
                MetadataDataType.SystemGuid => As<Guid?>()!.Equals(other.As<Guid?>()),
                MetadataDataType.SystemHalf => As<float?>()!.Equals(other.As<float?>()),
                MetadataDataType.SystemEnum => As<Enum?>()!.Equals(other.As<Enum?>()),
                MetadataDataType.SystemInt16 => As<short?>()!.Equals(other.As<short?>()),
                MetadataDataType.SystemInt32 => As<int?>()!.Equals(other.As<int?>()),
                MetadataDataType.SystemInt64 => As<long?>()!.Equals(other.As<long?>()),
                MetadataDataType.SystemIParsable => As<string?>()!.Equals(other.As<string?>()),
                MetadataDataType.SystemNetIpAddress => As<System.Net.IPAddress?>()!.Equals(other.As<System.Net.IPAddress?>()),
                MetadataDataType.SystemObject => As<object?>()!.Equals(other.As<object?>()),
                MetadataDataType.SystemSByte => As<sbyte?>()!.Equals(other.As<sbyte?>()),
                MetadataDataType.SystemSingle => As<float?>()!.Equals(other.As<float?>()),
                MetadataDataType.SystemString => As<string?>()!.Equals(other.As<string?>()),
                MetadataDataType.SystemTimeOnly => As<DateTime?>()!.Equals(other.As<DateTime?>()),
                MetadataDataType.SystemTimeSpan => As<TimeSpan?>()!.Equals(other.As<TimeSpan?>()),
                MetadataDataType.SystemType => As<TypeName?>()!.Equals(other.As<TypeName?>()),
                MetadataDataType.SystemUInt16 => As<ushort?>()!.Equals(other.As<ushort?>()),
                MetadataDataType.SystemUInt32 => As<uint?>()!.Equals(other.As<uint?>()),
                MetadataDataType.SystemUInt64 => As<ulong?>()!.Equals(other.As<ulong?>()),
                _ => As<object?>()!.Equals(other.As<object?>())
            };
        }

        public static EnumMemberMetadata<TValue> Create<TValue>(Metadata definition, TValue value,
            TypeName? overrideOutputTypeName = null, MetadataDataType? overrideOutputDataType = null, EnumMemberMetadataFlags? overrideFlags = null)
        {
            return new EnumMemberMetadata<TValue>(definition.Name, value,
                definition.InputTypeName, definition.InputDataType,
                overrideOutputTypeName ?? definition.OverrideTypeName,
                overrideOutputDataType ?? definition.OutputDataType,
                definition.CultureName, overrideFlags ?? definition.Flags)
            {
                AlternateName = definition.AlternateName
            };
        }

        public static EnumMemberMetadata<TValue> Create<TValue>(Metadata definition, IReadOnlyCollection<TValue?> values,
            TypeName? overrideOutputTypeName = null, MetadataDataType? overrideOutputDataType = null, EnumMemberMetadataFlags? overrideFlags = null)
        {
            return new EnumMemberMetadata<TValue>(definition.Name, values,
                definition.InputTypeName, definition.InputDataType,
                overrideOutputTypeName ?? definition.OverrideTypeName,
                overrideOutputDataType ?? definition.OutputDataType,
                definition.CultureName, overrideFlags ?? definition.Flags)
            {
                AlternateName = definition.AlternateName
            };
        }

        public static EnumMemberMetadata Null(Metadata definition)
        {
            return new EnumMemberMetadata(definition.Name, definition.InputTypeName, definition.InputDataType,
                definition.OverrideTypeName, definition.OutputDataType, definition.CultureName, definition.Flags)
            {
                AlternateName = definition.AlternateName
            };
        }
    }

    internal sealed class EnumMemberMetadata<TValue> : EnumMemberMetadata, IEquatable<EnumMemberMetadata<TValue>>
    {
        internal EnumMemberMetadata(string name, TValue value, TypeName inputTypeName, MetadataDataType inputDataType,
            TypeName? overrideTypeName, MetadataDataType outputDataType, string? cultureName, EnumMemberMetadataFlags flags)

            : base(name, inputTypeName, inputDataType, overrideTypeName, outputDataType, cultureName, flags)
        {
            Value = value;
            Values = [];
            IsArray = false;
            IsNull = false;
        }

        internal EnumMemberMetadata(string name, IReadOnlyCollection<TValue?> values, TypeName inputTypeName, MetadataDataType inputDataType,
            TypeName? overrideTypeName, MetadataDataType outputDataType, string? cultureName, EnumMemberMetadataFlags flags)

            : base(name, inputTypeName, inputDataType, overrideTypeName, outputDataType, cultureName, flags)
        {
            Value = default;
            if (values is IReadOnlyList<TValue?> listOfValues)
                Values = listOfValues;
            else
                Values = [.. values];
            IsArray = true;
            IsNull = false;
        }

        public TValue? Value { get; }
        public IReadOnlyList<TValue?> Values { get; }

        public override bool IsArray { get; }

        [MemberNotNull(nameof(Value))]
        public override bool IsNull { get; }

        public bool Equals(EnumMemberMetadata<TValue>? other)
        {
            if (!Equals((Metadata?)other))
                return false;

            if (IsArray)
            {
                if (Values is object?[] objectArray && other.Values is object?[] otherObjectArray)
                    return objectArray.SequenceEqual(otherObjectArray, PerElementEqualityComparer.Instance);

                return Values.SequenceEqual(other.Values);
            }
            
            if (Value is null)
                return other.Value is null;
            
            if (other.Value is null)
                return false;

            return EqualityComparer<TValue>.Default.Equals(Value, other.Value);
        }
    }

    internal sealed record EnumMemberSpec(long Value, string Name, EquatableArray<EnumMemberMetadata> Metadata);

    internal sealed record EnumSpec(TypeName TypeName, string UnderlyingTypeName, string Accessibility, bool IncludeStandardEnumMethods, EquatableArray<EnumMemberSpec> Members);

    internal sealed class MetadataProviderValue(string name, TypeName inputTypeName, MetadataDataType inputDataType, TypeName? overrideTypeName, MetadataDataType outputDataType, string? cultureName, Location? location, EnumMemberMetadataFlags flags)
        : Metadata ( name, inputTypeName, inputDataType, overrideTypeName, outputDataType, cultureName, flags), IEquatable<MetadataProviderValue>
    {
        public Location? Location { get; } = location;

        public bool Equals(MetadataProviderValue other)
        {
            return base.Equals(other);
        }
    }

    internal sealed record MetadataProvider(string FullTypeName, Location? Location, EquatableArray<MetadataProviderValue> Values);

    internal sealed class PerElementEqualityComparer : IEqualityComparer<object?>
    {
        public static readonly PerElementEqualityComparer Instance = new();

        public new bool Equals(object? x, object? y)
        {
            return x switch
            {
                bool xBool when y is bool yBool => xBool == yBool,
                byte xByte when y is byte yByte => xByte == yByte,
                char xChar when y is char yChar => xChar == yChar,
                double xDouble when y is double yDouble => xDouble == yDouble,
                EnumValue xEnum when y is EnumValue yEnum => xEnum == yEnum,
                short xShort when y is short yShort => xShort == yShort,
                int xInt when y is int yInt => xInt == yInt,
                long xLong when y is long yLong => xLong == yLong,
                string xString when y is string yString => xString == yString,
                float xFloat when y is float yFloat => xFloat == yFloat,
                TypeName xType when y is TypeName yType => xType == yType,
                null when y is null => true,
                _ => false
            };
        }

        public int GetHashCode(object? obj)
        {
            return obj switch
            {
                bool aBool => HashCode.Combine(MetadataDataType.SystemBool, aBool),
                byte aByte => HashCode.Combine(MetadataDataType.SystemByte, aByte),
                char aChar => HashCode.Combine(MetadataDataType.SystemChar, aChar),
                double aDouble => HashCode.Combine(MetadataDataType.SystemDouble, aDouble),
                EnumValue anEnum => HashCode.Combine(MetadataDataType.SystemEnum, anEnum),
                short aShort => HashCode.Combine(MetadataDataType.SystemInt16, aShort),
                int anInt => HashCode.Combine(MetadataDataType.SystemInt32, anInt),
                long aLong => HashCode.Combine(MetadataDataType.SystemInt64, aLong),
                string aString => HashCode.Combine(MetadataDataType.SystemString, aString),
                float aFloat => HashCode.Combine(MetadataDataType.SystemSingle, aFloat),
                TypeName aType => HashCode.Combine(MetadataDataType.SystemType, aType),
                _ => 0
            };
        }
    }
}
