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

    [TestMethod]
    public void Indexer_WithValidIndex_ReturnsCorrectValue()
    {
        ImmutableArraySegment<int> segment = values.Segment(1);

        Assert.AreEqual(3, segment[1]);
    }

    [TestMethod]
    public void Indexer_WithInvalidIndex_Throws()
    {
        ImmutableArraySegment<int> segment = values.Segment(1);

        Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => segment[15]);
    }

    [TestMethod]
    public void ItemRef_WithValidIndex_ReturnsCorrectValue()
    {
        ImmutableArraySegment<int> segment = values.Segment(1);

        ref readonly var value = ref segment.ItemRef(1);

        Assert.AreEqual(3, value);
    }

    [TestMethod]
    public void ItemRef_WithInvalidIndex_Throws()
    {
        ImmutableArraySegment<int> segment = values.Segment(1);

        Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => segment.ItemRef(15));
    }

    [TestMethod]
    public void CopyTo_WithArray_CopiesCorrectData()
    {
        var destArray = new int[10];
        ImmutableArraySegment<int> segment = values;

        segment.CopyTo(destArray);

        CollectionAssert.AreEqual(values, destArray);
    }

    [TestMethod]
    public void CopyTo_WithArrayAndPosition_CopiesCorrectData()
    {
        var destArray = new int[10];
        ImmutableArraySegment<int> segment = values.Segment(1, 8);

        segment.CopyTo(destArray, 1);

        CollectionAssert.AreEqual(new int[] { 0, 2, 3, 4, 5, 6, 7, 8, 9, 0 }, destArray);
    }

    [TestMethod]
    public void CopyTo_WithArraySegment_CopiesCorrectData()
    {
        var destArray = new int[5];
        var dest = new ArraySegment<int>(destArray, 1, 3);
        var segment = values.Segment(3, 3);

        segment.CopyTo(dest);

        CollectionAssert.AreEqual(new[] { 0, 4, 5, 6, 0 }, destArray);
    }

    [TestMethod]
    public void CopyTo_WithSpan_CopiesCorrectData()
    {
        var destArray = new int[5];
        var dest = destArray.AsSpan(1, 3);
        var segment = values.Segment(3, 3);

        segment.CopyTo(dest);

        CollectionAssert.AreEqual(new[] { 0, 4, 5, 6, 0 }, destArray);
    }

    [TestMethod]
    public void GetHashCode_ReturnsStableValue()
    {
        ImmutableArraySegment<int> segment = values;

        ImmutableArraySegment<int> otherSegment = values;

        Assert.AreEqual(segment.GetHashCode(), otherSegment.GetHashCode());
    }

    [TestMethod]
    public void Equals_WithImmutableArrayAsObject_ReturnsFalse()
    {
        ImmutableArraySegment<int> segment = values;

        Assert.IsFalse(segment.Equals((object)values));
    }

    [TestMethod]
    public void Equals_WithImmutableArraySegmentAsObject_ReturnsEqual()
    {
        ImmutableArraySegment<int> segment = values;

        Assert.IsTrue(segment.Equals((object)values.Segment(0)));
    }

    [TestMethod]
    public void Equals_WithImmutableArray_ReturnsFalse()
    {
        ImmutableArraySegment<int> segment = values;

        Assert.IsTrue(segment.Equals(values));
    }

    [TestMethod]
    public void Equals_WithEqualSegments_ReturnsTrue()
    {
        ImmutableArraySegment<int> segment = values.Segment(1, 5);

        ImmutableArraySegment<int> otherSegment = values.Segment(1, 5);

        Assert.IsTrue(segment.Equals(otherSegment));
    }

    [TestMethod]
    public void Equals_WithUnequalSegments_ReturnsFalse()
    {
        ImmutableArraySegment<int> segment = values.Segment(1, 5);

        ImmutableArraySegment<int> otherSegment = values.Segment(2, 5);

        Assert.IsFalse(segment.Equals(otherSegment));
    }

    [TestMethod]
    public void Equals_WithOtherwiseEqualSegmentsFromDifferentArrays_ReturnsFalse()
    {
        ImmutableArraySegment<int> segment = values.Segment(1, 5);

        ImmutableArraySegment<int> otherSegment = ImmutableArray.Create(2, 3, 4, 5, 6);

        Assert.IsFalse(segment.Equals(otherSegment));
    }

    [TestMethod]
    public void SequenceEqual_WithOtherwiseEqualSegmentsFromDifferentArrays_ReturnsTrue()
    {
        ImmutableArraySegment<int> segment = values.Segment(1, 5);

        ImmutableArraySegment<int> otherSegment = ImmutableArray.Create(2, 3, 4, 5, 6);

        Assert.IsTrue(segment.SequenceEqual(otherSegment));
    }

    [TestMethod]
    public void SequenceEqual_WithUnequalSegmentsFromDifferentArrays_ReturnsFalse()
    {
        ImmutableArraySegment<int> segment = values.Segment(1, 5);

        ImmutableArraySegment<int> otherSegment = ImmutableArray.Create(1, 2, 3, 4, 5);

        Assert.IsFalse(segment.SequenceEqual(otherSegment));
    }

    [TestMethod]
    public void SequenceEqual_WithUnequalSizedSegments_ReturnsFalse()
    {
        ImmutableArraySegment<int> segment = values.Segment(1, 5);

        ImmutableArraySegment<int> otherSegment = values.Segment(2, 4);

        Assert.IsFalse(segment.SequenceEqual(otherSegment));
    }

    [TestMethod]
    public void EqualityOperation_ReturnsSameAsEquals()
    {
        ImmutableArraySegment<int> segment = values;

        ImmutableArraySegment<int> otherSegment = values;

        Assert.AreEqual(segment.Equals(otherSegment), segment == otherSegment);
    }

    [TestMethod]
    public void InequalityOperation_ReturnsOppositeOfEquals()
    {
        ImmutableArraySegment<int> segment = values;

        ImmutableArraySegment<int> otherSegment = values;

        Assert.AreEqual(!segment.Equals(otherSegment), segment != otherSegment);
    }

    [TestMethod]
    public void ToArray_ReturnsCorrectValue()
    {
        ImmutableArraySegment<int> segment = values.Segment(1, 5);

        var result = segment.ToArray();

        Assert.IsTrue(segment.SequenceEqual(result));
    }

    [TestMethod]
    public void ToImmutableArray_ReturnsCorrectValue()
    {
        ImmutableArraySegment<int> segment = values.Segment(1, 5);

        var result = segment.ToImmutableArray();

        Assert.IsTrue(segment.SequenceEqual(result));
    }

    [TestMethod]
    public void GetEnumerator_ReturnsWorkingEnumerator()
    {
        System.Collections.IEnumerable segment = values.Segment(1, 5);

        int count = 0;
        var enumerator = segment.GetEnumerator();

        while (enumerator.MoveNext())
        {
            Assert.AreEqual(values[count + 1], enumerator.Current);

            count++;
        }
        Assert.AreEqual(5, count);
        Assert.IsFalse(enumerator.MoveNext());
    }

    [TestMethod]
    public void GetEnumeratorOfT_ReturnsWorkingEnumerator()
    {
        ImmutableArraySegment<int> segment = values.Segment(1, 5);

        int count = 0;
        using var enumerator = segment.GetEnumerator();

        while (enumerator.MoveNext())
        {
            Assert.AreEqual(values[count + 1], enumerator.Current);

            count++;
        }
        Assert.AreEqual(5, count);
        Assert.IsFalse(enumerator.MoveNext());
    }

    [TestMethod]
    public void Enumerator_Reset_ResetsEnumerator()
    {
        ImmutableArraySegment<int> segment = values.Segment(1, 5);

        using var enumerator = segment.GetEnumerator();

        for (int i = 0; i < 2; i++)
        {
            enumerator.MoveNext();
        }
        enumerator.Reset();
        enumerator.MoveNext();

        // Segment has a 1-offset
        Assert.AreEqual(values[1], enumerator.Current);
    }
}
