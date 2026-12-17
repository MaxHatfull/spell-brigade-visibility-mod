using System.Diagnostics.CodeAnalysis;
using VisibilityMod;

namespace VisibilityMod.Tests;

public class HtmlColorTests
{
    [Theory]
    [InlineData("#FF2828", 1f, 0x28 / 255f, 0x28 / 255f, 1f)]
    [InlineData("#ff2828", 1f, 0x28 / 255f, 0x28 / 255f, 1f)]
    [InlineData("#FF282880", 1f, 0x28 / 255f, 0x28 / 255f, 0x80 / 255f)]
    [InlineData("#00FFFF", 0f, 1f, 1f, 1f)]
    [InlineData("#00000000", 0f, 0f, 0f, 0f)]
    public void TryParse_ValidHex_ParsesChannels(
        string input, float r, float g, float b, float a)
    {
        Assert.True(HtmlColor.TryParse(input, out var color));

        Assert.Equal(r, color.R, 5);
        Assert.Equal(g, color.G, 5);
        Assert.Equal(b, color.B, 5);
        Assert.Equal(a, color.A, 5);
    }

    [Theory]
    [InlineData("red", 1f, 0f, 0f)]
    [InlineData("Red", 1f, 0f, 0f)]
    [InlineData("magenta", 1f, 0f, 1f)]
    [InlineData("darkblue", 0f, 0f, 0x8B / 255f)]
    [InlineData("grey", 0x80 / 255f, 0x80 / 255f, 0x80 / 255f)]
    public void TryParse_NamedColor_ParsesOpaqueColor(
        string input, float r, float g, float b)
    {
        Assert.True(HtmlColor.TryParse(input, out var color));

        Assert.Equal(r, color.R, 5);
        Assert.Equal(g, color.G, 5);
        Assert.Equal(b, color.B, 5);
        Assert.Equal(1f, color.A, 5);
    }

    [Fact]
    public void TryParse_ShorthandHex_ExpandsNibbles()
    {
        Assert.True(HtmlColor.TryParse("#F0A", out var color));

        Assert.Equal(1f, color.R, 5);
        Assert.Equal(0f, color.G, 5);
        Assert.Equal(0xAA / 255f, color.B, 5);
        Assert.Equal(1f, color.A, 5);
    }

    [Fact]
    public void TryParse_ShorthandHexWithAlpha_ExpandsNibbles()
    {
        Assert.True(HtmlColor.TryParse("#F0A8", out var color));

        Assert.Equal(1f, color.R, 5);
        Assert.Equal(0f, color.G, 5);
        Assert.Equal(0xAA / 255f, color.B, 5);
        Assert.Equal(0x88 / 255f, color.A, 5);
    }

    [SuppressMessage("Usage", "xUnit1012", Justification = "Null is an intentional invalid input.")]
    [Theory]
    [InlineData(null)]
    public void TryParse_NullInput_ReturnsFalse(string? input)
    {
        Assert.False(HtmlColor.TryParse(input, out _));
    }

    [Theory]
    [InlineData("")]
    [InlineData("#")]
    [InlineData("#F")]
    [InlineData("#FF")]
    [InlineData("#FFFFF")]
    [InlineData("#FFFFFFFFF")]
    [InlineData("#GG0000")]
    [InlineData("#FF00ZZ")]
    [InlineData("FF2828")]
    [InlineData("notacolor")]
    [InlineData(" #FF0000")]
    public void TryParse_InvalidInput_ReturnsFalse(string input)
    {
        Assert.False(HtmlColor.TryParse(input, out _));
    }
}
