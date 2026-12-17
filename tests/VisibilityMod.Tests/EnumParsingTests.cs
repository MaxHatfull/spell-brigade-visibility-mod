using VisibilityMod;

namespace VisibilityMod.Tests;

public class EnumParsingTests
{
    public enum SampleKey
    {
        F7,
        F8,
        F9,
    }

    [Theory]
    [InlineData("F8", SampleKey.F8)]
    [InlineData("f8", SampleKey.F8)]
    [InlineData("f9", SampleKey.F9)]
    [InlineData("1", SampleKey.F8)]
    public void ParseOrDefault_ValidValue_ParsesCaseInsensitively(string input, SampleKey expected)
    {
        Assert.Equal(expected, EnumParsing.ParseOrDefault(input, SampleKey.F7));
    }

    [Fact]
    public void ParseOrDefault_NullValue_ReturnsFallback()
    {
        Assert.Equal(SampleKey.F7, EnumParsing.ParseOrDefault(null, SampleKey.F7));
    }

    [Theory]
    [InlineData("")]
    [InlineData("NotAKey")]
    public void ParseOrDefault_InvalidValue_ReturnsFallback(string input)
    {
        Assert.Equal(SampleKey.F7, EnumParsing.ParseOrDefault(input, SampleKey.F7));
    }
}
