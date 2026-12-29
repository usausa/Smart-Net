namespace Smart.Text;

public sealed class SpanTokenizerTests
{
    [Theory]
    [InlineData("", new[] { "" })]
    [InlineData("a", new[] { "a" })]
    [InlineData("a,b", new[] { "a", "b" })]
    [InlineData("a,,b", new[] { "a", "", "b" })]
    [InlineData(",a,", new[] { "", "a", "" })]
    public void EnumeratesTokensBetweenSeparators(string value, string[] expected)
    {
        var tokens = new List<string>();
        foreach (var token in new SpanTokenizer<char>(value, ','))
        {
            tokens.Add(token.ToString());
        }

        Assert.Equal(expected, tokens);
    }
}
