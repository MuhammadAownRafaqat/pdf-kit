namespace PdfKit.Core.Tests;

public class PageRangeParserTests
{
    [Theory]
    [InlineData("1-3, 5", 10, new[] { 1, 2, 3, 5 })]
    [InlineData("8-", 10, new[] { 8, 9, 10 })]
    [InlineData("-2", 10, new[] { 1, 2 })]
    [InlineData("-1", 10, new[] { 1 })]
    [InlineData("4", 10, new[] { 4 })]
    [InlineData("1-", 4, new[] { 1, 2, 3, 4 })]
    [InlineData("-", 3, new[] { 1, 2, 3 })]
    [InlineData(" 2 - 4 ; 1 ", 10, new[] { 2, 3, 4, 1 })]
    [InlineData("2, 2, 1-2", 10, new[] { 2, 2, 1, 2 })]
    [InlineData("3,1", 10, new[] { 3, 1 })]
    [InlineData("1-2,", 10, new[] { 1, 2 })]
    [InlineData("1\u20133", 10, new[] { 1, 2, 3 })]
    [InlineData("5-5", 10, new[] { 5 })]
    public void Parse_ReturnsPagesInWrittenOrder(string text, int pageCount, int[] expected)
    {
        Assert.Equal(expected, PageRangeParser.Parse(text, pageCount));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(",")]
    public void Parse_EmptyText_Throws(string? text)
    {
        Assert.Throws<InvalidPageSelectionException>(() => PageRangeParser.Parse(text, 5));
    }

    [Theory]
    [InlineData("0", 5)]
    [InlineData("6", 5)]
    [InlineData("1-6", 5)]
    [InlineData("3-1", 5)]
    [InlineData("abc", 5)]
    [InlineData("1-2-3", 5)]
    [InlineData("1--3", 5)]
    [InlineData("-0", 5)]
    [InlineData("1.5", 5)]
    [InlineData("-6", 5)]
    public void Parse_InvalidText_ThrowsWithClearMessage(string text, int pageCount)
    {
        var error = Assert.Throws<InvalidPageSelectionException>(() => PageRangeParser.Parse(text, pageCount));
        Assert.False(string.IsNullOrWhiteSpace(error.Message));
    }

    [Fact]
    public void Parse_PageBeyondEnd_MentionsPageCount()
    {
        var error = Assert.Throws<InvalidPageSelectionException>(() => PageRangeParser.Parse("9", 4));
        Assert.Contains("4 pages", error.Message);
    }

    [Fact]
    public void Parse_BackwardsRange_ExplainsTheFix()
    {
        var error = Assert.Throws<InvalidPageSelectionException>(() => PageRangeParser.Parse("5-2", 10));
        Assert.Contains("2-5", error.Message);
    }

    [Fact]
    public void Parse_ZeroPages_ThrowsArgumentOutOfRange()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => PageRangeParser.Parse("1", 0));
    }

    [Fact]
    public void Format_CompressesConsecutivePages()
    {
        Assert.Equal("1-3, 5", PageRangeParser.Format(new[] { 1, 2, 3, 5 }));
        Assert.Equal("2, 1", PageRangeParser.Format(new[] { 2, 1 }));
        Assert.Equal("4", PageRangeParser.Format(new[] { 4 }));
        Assert.Equal(string.Empty, PageRangeParser.Format(Array.Empty<int>()));
    }

    [Fact]
    public void Format_AndParse_RoundTrip()
    {
        var pages = new[] { 1, 2, 3, 6, 8, 9 };
        Assert.Equal(pages, PageRangeParser.Parse(PageRangeParser.Format(pages), 10));
    }
}
