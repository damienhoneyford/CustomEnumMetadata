using System.Buffers;

namespace Dahonoss.CustomEnumMetadata.Extensions;

internal static class StringExtensions
{
    extension(string? s)
    {
        internal bool HasOneOrMoreLetters()
        {
            if (s is null)
                throw new ArgumentNullException();

            for (int i = 0; i < s.Length; i++)
            {
                if (char.IsLetter(s, i))
                    return true;
            }
            return false;
        }
    }
}

delegate void SpanOfCharAction<in TState>(Span<char> span, TState state);
