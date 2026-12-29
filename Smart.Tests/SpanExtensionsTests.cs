namespace Smart;

public sealed class SpanExtensionsTests
{
    [Theory]
    [InlineData("", new string[0])]
    [InlineData("a", new[] { "a" })]
    [InlineData("a\nb", new[] { "a", "b" })]
    [InlineData("a\rb", new[] { "a", "b" })]
    [InlineData("a\r\nb", new[] { "a", "b" })]
    [InlineData("a\n\rb", new[] { "a", "", "b" })]
    [InlineData("\r\n\r\na", new[] { "", "", "a" })]
    [InlineData("a\r\n", new[] { "a" })]
    [InlineData("a\r", new[] { "a" })]
    public void SplitLinesSplitsByEachNewLine(string value, string[] expected)
    {
        var lines = new List<string>();
        foreach (var line in value.AsSpan().SplitLines())
        {
            lines.Add(line.ToString());
        }

        Assert.Equal(expected, lines);
    }

    [Fact]
    public void GetUnsafeReferenceReturnsReferenceOfFirstItem()
    {
        var array = new[] { 1, 2, 3 };

        array.GetUnsafeReference()++;
        Assert.Equal(2, array[0]);

        array.AsSpan(1).GetUnsafeReference()++;
        Assert.Equal(3, array[1]);

        Assert.Equal(3, ((ReadOnlySpan<int>)array)[2..].GetUnsafeReference());
    }

    [Fact]
    public void GetUnsafeReferenceAtReturnsReferenceOfItem()
    {
        var array = new[] { 1, 2, 3 };

        array.GetUnsafeReferenceAt(1)++;
        Assert.Equal(3, array[1]);

        array.AsSpan(1).GetUnsafeReferenceAt(1)++;
        Assert.Equal(4, array[2]);

        Assert.Equal(4, ((ReadOnlySpan<int>)array)[1..].GetUnsafeReferenceAt(1));
    }
}
