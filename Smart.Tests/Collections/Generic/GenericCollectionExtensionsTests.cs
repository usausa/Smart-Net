namespace Smart.Collections.Generic;

using System.Collections.ObjectModel;

public sealed class GenericCollectionExtensionsTests
{
    [Fact]
    public void IsNullOrEmptyChecksCount()
    {
        Assert.True(((ICollection<int>?)null).IsNullOrEmpty());
        Assert.True(new Collection<int>().IsNullOrEmpty());
        Assert.False(new Collection<int> { 1 }.IsNullOrEmpty());
    }

    [Fact]
    public void AddRangeAddsDerivedItems()
    {
        var collection = new Collection<object> { 1 };

        collection.AddRange(["a", "b"]);

        Assert.Equal([1, "a", "b"], collection);
    }

    [Fact]
    public void RemoveWhereRemovesFromEachCollectionType()
    {
        var list = new List<int> { 1, 2, 4, 3 };
        var set = new HashSet<int> { 1, 2, 4, 3 };
        var collection = new Collection<int> { 1, 2, 4, 3 };
        var linkedList = new LinkedList<int>([1, 2, 4, 3]);

        foreach (var source in new ICollection<int>[] { list, set, collection, linkedList })
        {
            source.RemoveWhere(static x => (x % 2) == 0);

            Assert.Equal([1, 3], source);
        }
    }
}
