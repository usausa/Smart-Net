namespace Smart.Collections.Generic;

public sealed class ComparersEnumerableTests
{
    private static readonly string[] Source = ["bb", "a", "ccc", "aa", "b"];

    [Fact]
    public void OrderByUsesComparison()
    {
        Assert.Equal(["ccc", "bb", "aa", "a", "b"], Source.OrderBy(static x => x.Length, static (x, y) => y - x));
        Assert.Equal(["a", "aa", "b", "bb", "ccc"], Source.OrderBy(static x => x, String.CompareOrdinal));
    }

    [Fact]
    public void OrderByDescendingUsesComparison()
    {
        Assert.Equal(["a", "b", "bb", "aa", "ccc"], Source.OrderByDescending(static x => x.Length, static (x, y) => y - x));
    }

    [Fact]
    public void ThenByUsesComparison()
    {
        Assert.Equal(["b", "a", "bb", "aa", "ccc"], Source.OrderBy(static x => x.Length).ThenBy(static x => x[0], static (x, y) => y - x));
    }

    [Fact]
    public void ThenByDescendingUsesComparison()
    {
        Assert.Equal(["a", "b", "aa", "bb", "ccc"], Source.OrderBy(static x => x.Length).ThenByDescending(static x => x[0], static (x, y) => y - x));
    }

    [Fact]
    public void ContainsUsesCompareKey()
    {
        Assert.True(Source.Contains("x", static x => x.Length));
        Assert.False(Source.Contains("xxxx", static x => x.Length));
    }

    [Fact]
    public void SetOperatorsUseCompareKey()
    {
        Assert.Equal(["bb", "a", "ccc"], Source.Distinct(static x => x.Length));
        Assert.Equal(["ccc"], Source.Except(["x", "xx"], static x => x.Length));
        Assert.Equal(["bb", "a"], Source.Intersect(["x", "xx"], static x => x.Length));
        Assert.Equal(["bb", "a", "ccc", "xxxx"], Source.Union(["x", "xxxx"], static x => x.Length));
        Assert.True(Source.SequenceEqual(["xx", "x", "xxx", "xx", "x"], static x => x.Length));
        Assert.False(Source.SequenceEqual(["x", "x", "xxx", "xx", "x"], static x => x.Length));
    }

    [Fact]
    public void GroupByUsesCompareKey()
    {
        Assert.Equal(
            ["bb:2", "a:2", "ccc:1"],
            Source.GroupBy(static x => x, static (key, items) => $"{key}:{items.Count()}", static x => x.Length));
        Assert.Equal(
            ["bb:BB,AA", "a:A,B", "ccc:CCC"],
            Source.GroupBy(static x => x, static x => x.ToUpperInvariant(), static x => x.Length).Select(static x => $"{x.Key}:{String.Join(',', x)}"));
        Assert.Equal(
            ["bb:BB,AA", "a:A,B", "ccc:CCC"],
            Source.GroupBy(static x => x, static x => x.ToUpperInvariant(), static (key, items) => $"{key}:{String.Join(',', items)}", static x => x.Length));
    }

    [Fact]
    public void JoinOperatorsUseCompareKey()
    {
        string[] inner = ["x", "yy"];

        Assert.Equal(
            ["bb:yy", "a:x", "aa:yy", "b:x"],
            Source.Join(inner, static x => x, static x => x, static (outer, x) => $"{outer}:{x}", static x => x.Length));
        Assert.Equal(
            ["bb:1", "a:1", "ccc:0", "aa:1", "b:1"],
            Source.GroupJoin(inner, static x => x, static x => x, static (outer, items) => $"{outer}:{items.Count()}", static x => x.Length));
    }

    [Fact]
    public void ToDictionaryUsesCompareKey()
    {
        var dictionary = Source.Take(2).ToDictionary(static x => x, static x => x.ToUpperInvariant(), static x => x.Length);

        Assert.Equal("A", dictionary["x"]);
        Assert.Equal("BB", dictionary["xx"]);
    }

    [Fact]
    public void ToLookupUsesCompareKey()
    {
        var lookup = Source.ToLookup(static x => x, static x => x.ToUpperInvariant(), static x => x.Length);

        Assert.Equal(["A", "B"], lookup["x"]);
        Assert.Equal(["CCC"], lookup["xxx"]);
    }
}
