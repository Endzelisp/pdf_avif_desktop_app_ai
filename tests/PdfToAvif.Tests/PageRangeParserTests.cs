using System;
using PdfToAvif.Helpers;
using Xunit;

namespace PdfToAvif.Tests;

public class PageRangeParserTests
{
    [Fact]
    public void Parse_SinglePage_ReturnsThatPage()
        => Assert.Equal(new[] { 3 }, PageRangeParser.Parse("3", 10));

    [Fact]
    public void Parse_Range_ReturnsAllPagesInOrder()
        => Assert.Equal(new[] { 1, 2, 3 }, PageRangeParser.Parse("1-3", 10));

    [Fact]
    public void Parse_ReversedRange_IsNormalized()
        => Assert.Equal(new[] { 3, 4, 5 }, PageRangeParser.Parse("5-3", 10));

    [Fact]
    public void Parse_MixedSegments_DeduplicatesAndSorts()
        => Assert.Equal(new[] { 1, 2, 3, 5 }, PageRangeParser.Parse("5,1-3,2", 10));

    [Fact]
    public void Parse_EmptyInput_Throws()
        => Assert.Throws<ArgumentException>(() => PageRangeParser.Parse("   ", 10));

    [Fact]
    public void Parse_PageOutOfRange_Throws()
        => Assert.Throws<ArgumentOutOfRangeException>(() => PageRangeParser.Parse("1-11", 10));

    [Fact]
    public void Parse_NonNumeric_Throws()
        => Assert.Throws<FormatException>(() => PageRangeParser.Parse("abc", 10));

    [Fact]
    public void Parse_MalformedRange_Throws()
        => Assert.Throws<FormatException>(() => PageRangeParser.Parse("1-3-5", 10));

    [Fact]
    public void Parse_ZeroPage_ThrowsOutOfRange()
        => Assert.Throws<ArgumentOutOfRangeException>(() => PageRangeParser.Parse("0", 10));

    [Fact]
    public void Parse_OnlyDash_ThrowsFormat()
        => Assert.Throws<FormatException>(() => PageRangeParser.Parse("-", 10));

    [Fact]
    public void Parse_DashWithOnlyEnd_ThrowsFormat()
        => Assert.Throws<FormatException>(() => PageRangeParser.Parse("-5", 10));

    [Fact]
    public void Parse_OnlyCommas_ReturnsEmptyList()
    {
        // Odd behavior recorded on purpose: empty comma segments are dropped by
        // Split(RemoveEmptyEntries), so this returns an empty list instead of
        // throwing. This test documents current behavior, not a desired one.
        Assert.Empty(PageRangeParser.Parse(",,", 10));
    }

    [Fact]
    public void Parse_LeadingPlus_ReturnsPage()
        => Assert.Equal(new[] { 3 }, PageRangeParser.Parse("+3", 10));

    [Fact]
    public void Parse_RangeWithSpaces_ReturnsAllPages()
        => Assert.Equal(new[] { 1, 2, 3 }, PageRangeParser.Parse("1 - 3", 10));

    [Fact]
    public void Parse_HugeNumber_ThrowsFormat()
        => Assert.Throws<FormatException>(() => PageRangeParser.Parse("99999999999", 10));

    [Fact]
    public void Parse_RangeWithIntMaxValue_ThrowsOutOfRange()
        => Assert.Throws<ArgumentOutOfRangeException>(() => PageRangeParser.Parse("1-2147483647", 10));

    [Fact]
    public void Parse_RepeatedPage_Deduplicates()
        => Assert.Equal(new[] { 3 }, PageRangeParser.Parse("3,3,3", 10));
}
