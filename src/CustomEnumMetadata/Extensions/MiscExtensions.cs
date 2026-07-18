using System.Diagnostics.CodeAnalysis;
using System.Globalization;

namespace Dahonoss.CustomEnumMetadata.Extensions;

internal static class MiscExtensions
{
    extension (HashCode)
    {
        [ExcludeFromCodeCoverage]
        internal static int Combine<T1, T2>(T1 input1, T2 input2)
        {
            var rtn = new HashCode();
            rtn.Add(input1);
            rtn.Add(input2);
            return rtn.ToHashCode();
        }

        [ExcludeFromCodeCoverage]
        internal static int Combine<T1, T2, T3>(T1 input1, T2 input2, T3 input3)
        {
            var rtn = new HashCode();
            rtn.Add(input1);
            rtn.Add(input2);
            rtn.Add(input3);
            return rtn.ToHashCode();
        }
    }

    extension (CultureInfo)
    {
        internal static bool TryGetCultureInfo(string? cultureName, [NotNullWhen(true)] out CultureInfo? result)
        {
            result = null;
            try
            {
                if (cultureName is not null)
                {
                    result = CultureInfo.GetCultureInfo(cultureName);
                    return true;
                }
            }
            catch (CultureNotFoundException)
            {
                // Ignore it and return false
            }
            return false;
        }
    }
}
