using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Text;
using System.Diagnostics.CodeAnalysis;

namespace Dahonoss.CustomEnumMetadata.Infrastructure;

// Copied from https://gist.github.com/dferretti/9d41651178a847ccf56dc2c5f9ab788f
[ExcludeFromCodeCoverage]
public readonly struct CacheableLocation : IEquatable<CacheableLocation>
{
    private readonly TextSpan _sourceSpan;
    private readonly FileLinePositionSpan _fileLineSpan;

    private CacheableLocation(TextSpan sourceSpan, FileLinePositionSpan fileLineSpan)
    {
        _sourceSpan = sourceSpan;
        _fileLineSpan = fileLineSpan;
    }

    public static CacheableLocation FromLocation(Location location)
    {
        if (location is null) throw new ArgumentNullException(nameof(location));
        return new(location.SourceSpan, location.GetLineSpan());
    }

    public Location ToLocation()
        => Location.Create(_fileLineSpan.Path, _sourceSpan, _fileLineSpan.Span);

    public bool Equals(CacheableLocation other)
        => _sourceSpan.Equals(other._sourceSpan)
        && _fileLineSpan.Equals(other._fileLineSpan);

    public override bool Equals(object obj) => obj is CacheableLocation x && this.Equals(x);

    public static bool operator ==(CacheableLocation left, CacheableLocation right)
        => left.Equals(right);

    public static bool operator !=(CacheableLocation left, CacheableLocation right)
        => !left.Equals(right);

    public override int GetHashCode() => (37 * _sourceSpan.GetHashCode()) + _fileLineSpan.GetHashCode();
}
