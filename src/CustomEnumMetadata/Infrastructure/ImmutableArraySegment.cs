using Dahonoss.CustomEnumMetadata.Extensions;
using System.Collections;
using System.Collections.Immutable;
using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;

namespace Dahonoss.CustomEnumMetadata.Infrastructure;

internal static class ImmutableArraySegment
{
    extension<T> (ImmutableArray<T> array)
    {
        internal ImmutableArraySegment<T> Segment(int start)
        {
            if (array.IsDefault)
                ThrowCannotSegmentDefaultArray();

            return new(array, start, array.Length - start);
        }

        internal ImmutableArraySegment<T> Segment(int start, int count)
        {
            if (array.IsDefault)
                ThrowCannotSegmentDefaultArray();

            return new(array, start, count);
        }
    }

    [DoesNotReturn]
    private static void ThrowCannotSegmentDefaultArray()
    {
        throw new InvalidOperationException("You cannot create a Segment for an uninitialized ImmutableArray");
    }
}

/// <summary>
/// Delimits a section of a one-dimensional <see cref="ImmutableArray{T}"/>.
/// </summary>
/// <typeparam name="T">
/// The type of the elements in the array segment.
/// </typeparam>
/// <remarks>
/// <see cref="ImmutableArraySegment{T}"/> is a wrapper around an <see cref="ImmutableArray{T}"/> that delimits
/// a range of elements in that array. Multiple <see cref="ImmutableArraySegment{T}"/> instances can refer to
/// the same original array and can overlap.
/// <para></para>
/// The <see cref="ImmutableArraySegment{T}"/> is useful when you want a <see cref="ReadOnlySpan{T}"/>-like
/// way of viewing parts of an <see cref="ImmutableArray{T}"/> but cannot directly use <see cref="ReadOnlySpan{T}"/>
/// due to it being a <c>ref struct</c>.
/// </remarks>
internal readonly struct ImmutableArraySegment<T> : IReadOnlyList<T>
{
    private readonly ImmutableArray<T> _array;
    private readonly int _offset;
    private readonly int _count;

    internal ImmutableArraySegment(ImmutableArray<T> array)
    {
        _array = array;
        _offset = 0;
        _count = array.Length;
    }

    internal ImmutableArraySegment(ImmutableArray<T> array, int offset, int count)
    {
        // Validate arguments, check is minimal instructions with reduced branching for inlinable fast-path
        // Negative values discovered though conversion to high values when converted to unsigned
        // Failure should be rare and location determination and message is delegated to failure functions
        if (array.IsDefault || (uint)offset > (uint)array.Length || (uint)count > (uint)(array.Length - offset))
            throw new ArgumentOutOfRangeException("The offset and count must point to a location within the given array");

        _array = array;
        _offset = offset;
        _count = count;
    }

    /// <summary>
    /// Gets the original <see cref="ImmutableArray{T}"/> containing the range of elements that the array segment delimits.
    /// </summary>
    public ImmutableArray<T> Array => _array;

    /// <summary>
    /// Gets the position of the first element in the range delimited by the array segment, relative to the start of the original array.
    /// </summary>
    public int Offset => _offset;

    /// <summary>
    /// Gets the number of elements in the range delimited by the array segment.
    /// </summary>
    public int Count => _count;

    /// <summary>
    /// Gets the element at the specified index.
    /// </summary>
    /// <param name="index">The zero-based index of the element to get.</param>
    /// <returns>The element at the specified index.</returns>
    /// <exception cref="ArgumentOutOfRangeException">
    /// <paramref name="index"/> is not a valid index in the <see cref="ImmutableArraySegment{T}"/>.
    /// </exception>
    public T this[int index]
    {
        get
        {
            if ((uint)index > _count)
                throw new ArgumentOutOfRangeException("index");

            return _array[_offset + index];
        }
    }

    public ImmutableArraySegment<T> this[Range range]
    {
        get
        {
            var (start, count) = range.GetOffsetAndLength(_count);
            return SubSegment(start, count);
        }
    }

    /// <summary>
    /// Gets a read-only reference to the element at the specified index in the read-only list.
    /// </summary>
    /// <param name="index">The zero-based index of the element to get a reference to.</param>
    /// <returns>A read-only reference to the element at the specified index in the read-only list.</returns>
    public ref readonly T ItemRef(int index)
    {
        if ((uint)index > _count)
            throw new ArgumentOutOfRangeException("index");

        return ref _array.ItemRef(_offset + index);
    }

    /// <summary>
    /// Gets a value indicating whether this segment is empty.
    /// </summary>
    public bool IsEmpty => _count == 0 || _array.IsEmpty;

    /// <summary>
    /// Gets a value indicating whether this struct was initialized without an actual array instance.
    /// </summary>
    public bool IsDefault => _array.IsDefault;

    /// <summary>
    /// Gets a value indicating whether this struct is empty or uninitialized.
    /// </summary>
    public bool IsDefaultOrEmpty => _count == 0 || _array.IsDefaultOrEmpty;

    /// <summary>
    /// Creates a new read-only span over this <see cref="ImmutableArraySegment{T}"/>.
    /// </summary>
    /// <returns>
    /// The read-only span representation of this <see cref="ImmutableArraySegment{T}"/>.
    /// </returns>
    public ReadOnlySpan<T> AsSpan() => AsSpan(0, _count);

    /// <summary>
    /// Creates a <see cref="ReadOnlySpan{T}"/> over the portion of the current
    /// <see cref="ImmutableArraySegment{T}"/>, beginning at a specified position for a specified length.
    /// </summary>
    /// <param name="start">The index at which to begin the span.</param>
    /// <param name="count">The number of items in the span.</param>
    /// <returns>
    /// The <see cref="ReadOnlySpan{T}"/> representation of the <see cref="ImmutableArraySegment{T}"/>.
    /// </returns>
    public ReadOnlySpan<T> AsSpan(int start, int count)
    {
        ThrowIfArgsOutOfRange(start, count);

        return _array.AsSpan(_offset + start, count);
    }

    public void CopyTo(T[] destination) => CopyTo(destination, 0);

    public void CopyTo(T[] destination, int destinationIndex)
    {
        _array.CopyTo(_offset, destination, destinationIndex, _count);
    }

    public void CopyTo(ArraySegment<T> destination)
    {
        _array.CopyTo(_offset, destination.Array, destination.Offset, _count);
    }

    public void CopyTo(Span<T> destination) => _array.CopyTo(destination);

    public IEnumerator<T> GetEnumerator() => new Enumerator(_array, _offset, _count);

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

    public override int GetHashCode()
    {
        return HashCode.Combine(_offset, _count, _array.GetHashCode());
    }

    public override bool Equals([NotNullWhen(true)] object? obj)
    {
        if (obj is not ImmutableArraySegment<T> otherSegment)
            return false;

        return Equals(otherSegment);
    }

    public bool Equals(ImmutableArraySegment<T> other)
    {
        return _offset == other._offset &&
               _count == other._count &&
               _array.Equals(other._array);
    }

    public bool SequenceEqual([NotNullWhen(true)] ImmutableArraySegment<T>? other) => SequenceEqual(other, EqualityComparer<T>.Default);

    public bool SequenceEqual([NotNullWhen(true)] ImmutableArraySegment<T>? other, IEqualityComparer<T> comparer)
    {
        if (_offset != other?._offset || _count != other?._count)
            return false;

        for (int i = 0; i < _count; i++)
        {
            ref readonly var item = ref _array.ItemRef(i);
            ref readonly var otherItem = ref other.Value._array.ItemRef(i);

            if (!comparer.Equals(item, otherItem))
                return false;
        }
        return true;
    }

    public static bool operator ==(ImmutableArraySegment<T> a, ImmutableArraySegment<T> b) => a.Equals(b);

    public static bool operator !=(ImmutableArraySegment<T> a, ImmutableArraySegment<T> b) => !(a == b);

    public static implicit operator ImmutableArraySegment<T>(ImmutableArray<T> array) => new(array);

    public T[] ToArray()
    {
        T[] rtn = new T[_count];
        _array.CopyTo(_offset, rtn, 0, _count);

        return rtn;
    }

    public ImmutableArray<T> ToImmutableArray() => ImmutableArray.Create(_array, _offset, _count);

    public ImmutableArraySegment<T> SubSegment(int start, int count)
    {
        ThrowIfArgsOutOfRange(start, count);

        return new(_array, _offset + start, count);
    }

    public ImmutableArraySegment<T> SubSegmentOrDefault(int start, int count)
    {
        if ((uint)start > _count || (uint)count > (uint)_count - start)
            return default;

        return new(_array, _offset + start, count);
    }

    private void ThrowIfArgsOutOfRange(int start, int count)
    {
        if ((uint)start > _count || (uint)count > (uint)_count - start)
            throw new ArgumentOutOfRangeException("The Start and Count must identify an area within the current Segment");
    }

    public struct Enumerator(ImmutableArray<T> array, int offset, int count) : IEnumerator<T>
    {
        private readonly ImmutableArray<T> _array = array;
        private readonly int _end = offset + count;
        private readonly int _offset = offset;
        private int _current = -1;

        public readonly T Current
        {
            get
            {
                var index = _offset + _current;
                if (index >= _end)
                    throw new InvalidOperationException();

                return _array[index];
            }
        }

        readonly object? IEnumerator.Current => Current;

        public readonly void Dispose() {}

        public bool MoveNext()
        {
            if ((_offset + _current) < _end)
            {
                _current++;
                return (_offset + _current) < _end;
            }
            return false;
        }

        public void Reset()
        {
            _current = -1;
        }
    }
}