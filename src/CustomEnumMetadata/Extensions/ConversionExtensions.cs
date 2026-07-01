using System.Diagnostics.CodeAnalysis;

namespace Dahonoss.CustomEnumMetadata.Extensions;

internal delegate bool TryConvertDelegate<TValue>(string? value, IFormatProvider? formatProvider, [NotNullWhen(true)] out TValue? result);

internal static class ConversionExtensions
{
    extension (DateTime)
    {
        internal static bool TryParse(string? s, IFormatProvider? provider, out DateTime result)
            => DateTime.TryParse(s, provider, System.Globalization.DateTimeStyles.None, out result);

        internal static bool TryParseDateOnly(string? s, IFormatProvider? provider, out DateTime result)
        {
            if (!DateTime.TryParse(s, provider, System.Globalization.DateTimeStyles.None, out result))
                return false;

            return result.TimeOfDay == TimeSpan.Zero;
        }

        internal static bool TryParseTimeOnly(string? s, IFormatProvider? provider, out DateTime result)
        {
            if (!DateTime.TryParse(s, provider, System.Globalization.DateTimeStyles.NoCurrentDateDefault, out result))
                return false;

            // Because we're using DateTime to handle a TimeOnly value (in lieu of having TimeOnly),
            // we need to make sure that no date or timezone was included in the input string
            return result is { Year: 1, Month: 1, Day: 1, Kind: DateTimeKind.Unspecified };
        }
    }

    extension (DateTimeOffset)
    {
        internal static bool TryParse(string? s, IFormatProvider? provider, out DateTimeOffset result)
            => DateTimeOffset.TryParse(s, provider, System.Globalization.DateTimeStyles.None, out result);
    }

    extension (decimal)
    {
        internal static bool TryParse(string? s, IFormatProvider? provider, out decimal result)
            => decimal.TryParse(s, System.Globalization.NumberStyles.Number, provider, out result);
    }

    extension (Guid)
    {
        [SuppressMessage("Style", "IDE0060:Remove unused parameter", Justification = "Required for consistent interface")]
        internal static bool TryParse(string? s, IFormatProvider? provider, out Guid result)
            => Guid.TryParse(s, out result);
    }

    extension (System.Net.IPAddress)
    {
        [SuppressMessage("Style", "IDE0060:Remove unused parameter", Justification = "Required for consistent interface")]
        internal static bool TryParse(string? s, IFormatProvider? provider, out System.Net.IPAddress result)
            => System.Net.IPAddress.TryParse(s, out result);
    }

    extension (sbyte)
    {
        internal static bool TryParse(string? s, IFormatProvider? provider, out sbyte result)
            => sbyte.TryParse(s, System.Globalization.NumberStyles.Integer, provider, out result);
    }

    extension (float)
    {
        internal static bool TryParse(string? s, IFormatProvider? provider, out float result)
            => float.TryParse(s, System.Globalization.NumberStyles.Number, provider, out result);
    }

    extension (ushort)
    {
        internal static bool TryParse(string? s, IFormatProvider? provider, out ushort result)
            => ushort.TryParse(s, System.Globalization.NumberStyles.Integer, provider, out result);
    }

    extension (uint)
    {
        internal static bool TryParse(string? s, IFormatProvider? provider, out uint result)
            => uint.TryParse(s, System.Globalization.NumberStyles.Integer, provider, out result);
    }

    extension(ulong)
    {
        internal static bool TryParse(string? s, IFormatProvider? provider, out ulong result)
            => ulong.TryParse(s, System.Globalization.NumberStyles.Integer, provider, out result);
    }
}
