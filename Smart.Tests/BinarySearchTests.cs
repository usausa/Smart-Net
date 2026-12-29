namespace Smart;

using System.Collections.Immutable;
using System.Collections.ObjectModel;

public sealed class BinarySearchTests
{
    private static void AssertIndex(List<int> expects, List<int> actuals)
    {
        for (var i = 0; i < actuals.Count; i++)
        {
            if (expects[i] >= 0)
            {
                Assert.Equal(expects[i], actuals[i]);
            }
            else
            {
                Assert.True(actuals[i] < 0);
            }
        }
    }

    [Fact]
    public void TestFindFirst()
    {
        var array = new[] { 1, 1, 3, 3, 3, 5, 5, 5, 5 };    // 9
        var list = array.ToList();
        var keys = Enumerable.Range(0, 7);                  // 0-6

        var expects = new List<int>();
        var actuals = new List<int>();

        foreach (var i in keys)
        {
            var key = i;
            expects.Add(list.IndexOf(key));
            actuals.Add(BinarySearch.FindFirst(array, x => x - key));
        }

        AssertIndex(expects, actuals);
    }

    [Fact]
    public void TestFindLast()
    {
        var array = new[] { 1, 1, 3, 3, 3, 5, 5, 5, 5 };    // 9
        var list = array.ToList();
        var keys = Enumerable.Range(0, 7);                  // 0-6

        var expects = new List<int>();
        var actuals = new List<int>();

        foreach (var i in keys)
        {
            var key = i;
            expects.Add(list.LastIndexOf(key));
            actuals.Add(BinarySearch.FindLast(array, x => x - key));
        }

        AssertIndex(expects, actuals);
    }

    [Fact]
    public void TestFindInsertIndex()
    {
        var array = new[] { 1, 1, 3, 3, 3, 5, 5, 5, 5 };    // 9

        Assert.Equal(-1, BinarySearch.Find(array, static x => x - 0));
        Assert.Equal(-3, BinarySearch.Find(array, static x => x - 2));
        Assert.Equal(-6, BinarySearch.Find(array, static x => x - 4));
        Assert.Equal(-10, BinarySearch.Find(array, static x => x - 6));
    }

    [Fact]
    public void FindWithStartLengthReturnsAbsoluteIndex()
    {
        var array = new[] { 1, 1, 3, 3, 3, 5, 5, 5, 5 };    // 9
        var list = array.ToList();

        Assert.Equal(5, BinarySearch.FindFirst(array, 3, 4, static x => x - 5));
        Assert.Equal(5, BinarySearch.FindFirst(list, 3, 4, static x => x - 5));
        Assert.Equal(5, BinarySearch.FindFirst((IList<int>)array, 3, 4, static x => x - 5));
    }

    [Fact]
    public void FindWithStartLengthNotFoundReturnsAbsoluteInsertionPoint()
    {
        var array = new[] { 1, 1, 3, 3, 3, 5, 5, 5, 5 };    // 9
        var list = array.ToList();

        Assert.Equal(~5, BinarySearch.Find(array, 2, 3, static x => x - 4));
        Assert.Equal(~5, BinarySearch.Find(list, 2, 3, static x => x - 4));
        Assert.Equal(~5, BinarySearch.Find((IList<int>)array, 2, 3, static x => x - 4));
    }

    [Fact]
    public void FindAcceptsCollectionImplementingBothListInterfaces()
    {
        var collection = new Collection<int> { 1, 3, 3, 5 };
        var readOnlyCollection = collection.AsReadOnly();
        ImmutableArray<int> immutableArray = [1, 3, 3, 5];

        Assert.Equal(3, BinarySearch.Find(collection, 5));
        Assert.Equal(3, BinarySearch.Find(readOnlyCollection, static x => x - 5));
        Assert.Equal(~3, BinarySearch.Find(immutableArray, 4));

        Assert.Equal(1, BinarySearch.FindFirst(collection, 3));
        Assert.Equal(1, BinarySearch.FindFirst(readOnlyCollection, static x => x - 3));
        Assert.Equal(1, BinarySearch.FindFirst(immutableArray, 0, 3, 3));

        Assert.Equal(2, BinarySearch.FindLast(collection, 3));
        Assert.Equal(2, BinarySearch.FindLast(readOnlyCollection, static x => x - 3));
        Assert.Equal(2, BinarySearch.FindLast(immutableArray, 0, 3, 3));
    }
}
