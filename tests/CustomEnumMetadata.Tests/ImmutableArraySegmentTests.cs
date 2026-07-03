using Dahonoss.CustomEnumMetadata.Infrastructure;
using System.Collections.Immutable;

namespace Dahonoss.CustomEnumMetadata.Tests;

[TestClass]
public class ImmutableArraySegmentTests
{
    private readonly ImmutableArray<int> values = [1, 2, 3, 4, 5, 6, 7, 8, 9, 10];

    [TestMethod]
    public void Segment_WithValueInputs_ReturnsSameValuesAsSlice()
    {
        var segment = values.Segment(2, 4);

        Assert.IsTrue(values.Slice(2, 4).SequenceEqual(segment));
    }

    [TestMethod]
    public void Segment_WithInvalidOffset_Throws()
    {
        Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => values.Segment(-1));
    }

    [TestMethod]
    public void Segment_WithInvalidCount_Throws()
    {
        Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => values.Segment(0, 12));
    }

    [TestMethod]
    public void Segment_WithInvalidOffsetAndCount_Throws()
    {
        Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => values.Segment(-1, 27));
    }

    [TestMethod]
    public void Segment_WithUninitializedArray_Throws()
    {
        ImmutableArray<int> values = default;

        Assert.ThrowsExactly<InvalidOperationException>(() => values.Segment(0, 1));
    }

    [TestMethod]
    public void Segment_WithEmptyArray_Throws()
    {
        ImmutableArray<int> values = [];

        Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => values.Segment(0, 1));
    }

    [TestMethod]
    public void SubSegment_WithValidInputs_ReturnsSameAsSlice()
    {
        var segment = values.Segment(0, 5);
        var slice = values.Slice(0, 5);

        Assert.IsTrue(slice.Slice(1, 3).SequenceEqual(segment.SubSegment(1, 3)));
    }

    [TestMethod]
    public void SubSegment_WithInvalidOffset_Throws()
    {
        Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => values.Segment(3).SubSegment(-1, 2));
    }

    [TestMethod]
    public void SubSegment_WithInvalidCount_Throws()
    {
        Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => values.Segment(0, 5).SubSegment(0, 8));
    }

    [TestMethod]
    public void SubSegment_WithInvalidOffsetAndCount_Throws()
    {
        Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => values.Segment(0, 5).SubSegment(-2, 19));
    }

    [TestMethod]
    public void AsSpan_WithValidInputs_ReturnsImmutableArrayAsSpan()
    {
        var segmentSpan = values.Segment(0, 5).AsSpan(0, 5);
        var span = values.AsSpan(0, 5);

        Assert.IsTrue(span.SequenceEqual(segmentSpan));
    }

    [TestMethod]
    public void AsSpan_ReturnsImmutableArrayAsSpan()
    {
        var segmentSpan = values.Segment(0).AsSpan();
        var span = values.AsSpan();

        Assert.IsTrue(span.SequenceEqual(segmentSpan));
    }

    [TestMethod]
    public void AsSpan_WithInvalidOffset_Throws()
    {
        Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => values.Segment(3).AsSpan(-1, 2));
    }

    [TestMethod]
    public void AsSpan_WithInvalidCount_Throws()
    {
        Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => values.Segment(0, 5).AsSpan(0, 8));
    }

    [TestMethod]
    public void AsSpan_WithInvalidOffsetAndCount_Throws()
    {
        Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => values.Segment(0, 5).AsSpan(-2, 19));
    }

    [TestMethod]
    public void IsDefault_WithDefault_ReturnsTrue()
    {
        ImmutableArraySegment<int> segment = default;

        Assert.IsTrue(segment.IsDefault);
    }

    [TestMethod]
    public void IsDefault_WithNonDefault_ReturnsFalse()
    {
        ImmutableArraySegment<int> segment = values;

        Assert.IsFalse(segment.IsDefault);
    }

    [TestMethod]
    public void IsEmpty_WithEmpty_ReturnsTrue()
    {
        ImmutableArraySegment<int> segment = ImmutableArray.Create(Span<int>.Empty);

        Assert.IsTrue(segment.IsEmpty);
    }

    [TestMethod]
    public void IsEmpty_WithNonEmpty_ReturnsFalse()
    {
        ImmutableArraySegment<int> segment = values;

        Assert.IsFalse(segment.IsEmpty);
    }
}
