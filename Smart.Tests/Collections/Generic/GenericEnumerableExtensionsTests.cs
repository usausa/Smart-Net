namespace Smart.Collections.Generic;

public sealed class GenericEnumerableExtensionsTests
{
    [Fact]
    public void IsNullOrEmptyChecksFirstItem()
    {
        Assert.True(((IEnumerable<int>?)null).IsNullOrEmpty());
        Assert.True(Enumerable.Range(0, 0).IsNullOrEmpty());
        Assert.False(Enumerable.Range(0, 1).IsNullOrEmpty());
    }

    [Fact]
    public void EmptyIfNullReturnsSourceWhenNotNull()
    {
        var source = Enumerable.Range(0, 1);

        Assert.Same(source, source.EmptyIfNull());
        Assert.Empty(((IEnumerable<int>?)null).EmptyIfNull());
    }
}
