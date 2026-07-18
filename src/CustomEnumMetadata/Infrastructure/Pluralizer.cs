using System.Collections.Frozen;

namespace Dahonoss.CustomEnumMetadata.Infrastructure;

/// <summary>
/// Generates Plural/Singular versions of English words
/// </summary>
/// <remarks>
/// This is based on some GitHub Copilot code and is not meant to be
/// exhaustive or handle all possible edge-cases
/// </remarks>
internal static class Pluralizer
{
    private const string Vowels = "AEIOUaeiou";
    private static readonly FrozenDictionary<string, (string Value, bool IsPlural)> Irregulars = new Dictionary<string, (string, bool)>
    {
        { "child", ("children", true) },
        { "children", ("child", false) },
        { "person", ("people", true) },
        { "people", ("person", false) },
        { "man", ("men", true) },
        { "men", ("man", false) },
        { "woman", ("women", true) },
        { "women", ("woman", false) },
        { "tooth", ("teeth", true) },
        { "teeth", ("tooth", false) },
        { "foot", ("feet", true) },
        { "feet", ("foot", false) },
        { "mouse", ("mice", true) },
        { "mice", ("mouse", false) },
        { "goose", ("geese", true) },
        { "geese", ("goose", false) },
        { "ox", ("oxen", true) },
        { "oxen", ("ox", false) },
        { "lives", ("life", false) },
        { "wives", ("wife", false) },
        { "knives", ("knife", false) }
    }.ToFrozenDictionary(StringComparer.OrdinalIgnoreCase);

    private static readonly FrozenSet<string> Unchangeable = new string[] { "sheep", "deer", "fish", "moose" }
        .ToFrozenSet(StringComparer.OrdinalIgnoreCase);

    /// <summary>
    /// Gets the plural version of a singular word
    /// </summary>
    public static string Pluralize(string word)
    {
        if (string.IsNullOrEmpty(word)) return word;

        if (Irregulars.TryGetValue(word, out var irregular) && irregular.IsPlural)
            return PreserveCase(word, irregular.Value);

        if (Unchangeable.Contains(word))
            return word;

        return word[^1] switch
        {
            'y' or 'Y' when !IsVowel(word[^2]) => word[..^1] + "ies",
            's' or 'S' or 'x' or 'X' or 'z' or 'Z' => word + "es",
            'o' or 'O' when !IsVowel(word[^2]) => word + "es",
            'f' or 'F' => word[..^1] + "ves",
            _ when word.EndsWith("sh", StringComparison.OrdinalIgnoreCase) => word + "es",
            _ when word.EndsWith("ch", StringComparison.OrdinalIgnoreCase) => word + "es",
            _ when word.EndsWith("fe", StringComparison.OrdinalIgnoreCase) => word[..^2] + "ves",
            _ => word + 's'
        };
    }

    /// <summary>
    /// Gets the plural version of a PascalCase identifier
    /// </summary>
    public static string PluralizePascalCaseIdentifier(string identifier)
    {
        if (!TryFindLastWordInPascalCaseString(identifier, out var wordRange))
            return Pluralize(identifier);

        var plural = Pluralize(identifier[wordRange]);
        
        return identifier[0..wordRange.Start.Value] + plural;
    }

    /// <summary>
    /// Attempts to get the singular version of a plural word
    /// </summary>
    public static bool TrySingularize(string word, out string result)
    {
        result = word;

        if (string.IsNullOrEmpty(word))
            return false;

        if (Irregulars.TryGetValue(word, out var irregular) && !irregular.IsPlural)
        {
            result = PreserveCase(word, irregular.Value);
            return true;
        }
        if (Unchangeable.Contains(word))
        {
            return true;
        }
        if (word.Length > 4)
        {
            var tail = word.AsSpan()[^4..];

            switch (tail)
            {
                case "sses":
                case "ches":
                case "shes":
                    result = word[..^2];
                    return true;
            }
        }
        if (word.Length > 3)
        {
            var tail = word.AsSpan()[^3..];

            switch (tail)
            {
                case "ies" when word.Length > 4:
                    result = word[..^3] + 'y';
                    return true;
                case "ves":
                    result = word[..^3] + 'f';
                    return true;
                case "xes":
                case "zes":
                case "oes":
                    result = word[..^2];
                    return true;
            }
        }
        if (word.Length > 1 && word[^1] is 's' or 'S')
        {
            result = word[..^1];
            return true;
        }
        return false;
    }

    public static bool TrySingularizePascalCaseIdentifier(string identifier, out string result)
    {
        if (!TryFindLastWordInPascalCaseString(identifier, out var wordRange))
            return TrySingularize(identifier, out result);

        if (!TrySingularize(identifier[wordRange], out var singular))
        {
            result = identifier;
            return false;
        }

        result = identifier[0..wordRange.Start.Value] + singular;
        return true;
    }

    private static bool TryFindLastWordInPascalCaseString(string s, out Range result)
    {
        result = default;
        if (s is null)
            throw new ArgumentNullException();

        var length = s.Length;

        if (length <= 1)
            return false;

        // Move backwards to find the start of the last word
        // A new word starts when we encounter an uppercase letter followed by a lowercase letter
        for (int i = length - 1; i > 0; i--)
        {
            char currentChar = s[i];
            char previousChar = s[i - 1];

            if (char.IsUpper(currentChar) && char.IsLower(previousChar))
            {
                // Found a transition from lowercase to uppercase (normal word boundary)
                result = new(i, length);
                return true;
            }

            if (char.IsLower(currentChar) && char.IsUpper(previousChar))
            {
                // Found a transition from uppercase to lowercase
                // This means the previous character is the last character of an acronym
                result = new(i - 1, length);
                return true;
            }
        }
        return false;
    }

    private static bool IsVowel(char c) => Vowels.AsSpan().IndexOf(c) != -1;

    private static string PreserveCase(string original, string modified)
    {
        if (char.IsUpper(original[0]))
            return char.ToUpper(modified[0]) + modified[1..];
        return modified;
    }
}