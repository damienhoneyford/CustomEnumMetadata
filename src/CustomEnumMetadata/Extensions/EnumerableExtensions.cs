namespace Dahonoss.CustomEnumMetadata.Extensions;

internal static class EnumerableExtensions
{
    internal static IEnumerable<T> NotNull<T>(this IEnumerable<T?> sequence) where T : class
    {
        foreach (var item in sequence)
            if (item is not null)
                yield return item;
    }
}
