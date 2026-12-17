using VisibilityMod;

namespace VisibilityMod.Tests;

public class HighlightMathTests
{
    private static readonly ColorRgba Red = new(1f, 0f, 0f, 1f);

    [Fact]
    public void ApplyRainbow_AtZero_PreservesBaseSaturationAndValue_AndIsOpaque()
    {
        var baseColor = new ColorRgba(0.8f, 0.4f, 0.4f, 0.5f);

        var result = HighlightMath.ApplyRainbow(baseColor, time: 0f, cycleDuration: 1f);

        Assert.Equal(0.8f, result.R, 5);
        Assert.Equal(0.4f, result.G, 5);
        Assert.Equal(0.4f, result.B, 5);
        Assert.Equal(1f, result.A, 5);
    }

    [Fact]
    public void ApplyRainbow_HueStartsAtZero_RegardlessOfBaseHue()
    {
        // Characterization of the existing behavior: the base color supplies only
        // saturation/value; at time 0 the hue is 0 (red).
        var blue = new ColorRgba(0f, 0f, 1f, 1f);

        var result = HighlightMath.ApplyRainbow(blue, time: 0f, cycleDuration: 1f);

        Assert.Equal(1f, result.R, 5);
        Assert.Equal(0f, result.G, 5);
        Assert.Equal(0f, result.B, 5);
        Assert.Equal(1f, result.A, 5);
    }

    [Theory]
    [InlineData(0.25f, 0.5f, 1f, 0f)]
    [InlineData(0.5f, 0f, 1f, 1f)]
    [InlineData(0.75f, 0.5f, 0f, 1f)]
    public void ApplyRainbow_RotatesHueOverCycle(float time, float r, float g, float b)
    {
        var result = HighlightMath.ApplyRainbow(Red, time, cycleDuration: 1f);

        Assert.Equal(r, result.R, 5);
        Assert.Equal(g, result.G, 5);
        Assert.Equal(b, result.B, 5);
        Assert.Equal(1f, result.A, 5);
    }

    [Theory]
    [InlineData(1.25f)]
    [InlineData(2.25f)]
    [InlineData(-0.75f)]
    public void ApplyRainbow_WrapsTimeModuloCycle(float time)
    {
        var wrapped = HighlightMath.ApplyRainbow(Red, 0.25f, cycleDuration: 1f);
        var result = HighlightMath.ApplyRainbow(Red, time, cycleDuration: 1f);

        Assert.Equal(wrapped.R, result.R, 5);
        Assert.Equal(wrapped.G, result.G, 5);
        Assert.Equal(wrapped.B, result.B, 5);
        Assert.Equal(wrapped.A, result.A, 5);
    }

    [Theory]
    [InlineData(0f)]
    [InlineData(-1f)]
    [InlineData(0.01f)]
    public void ApplyRainbow_CycleDurationAtOrBelowMinimum_UsesMinimum(float cycleDuration)
    {
        // 0.025 / 0.05 = 0.5 -> hue halfway around the wheel (cyan for full S/V).
        var result = HighlightMath.ApplyRainbow(Red, time: 0.025f, cycleDuration: cycleDuration);

        Assert.Equal(0f, result.R, 5);
        Assert.Equal(1f, result.G, 5);
        Assert.Equal(1f, result.B, 5);
        Assert.Equal(1f, result.A, 5);
    }

    [Fact]
    public void ApplyRainbow_HalfwayThroughMinimumCycle_WrapsAtFullCycle()
    {
        var result = HighlightMath.ApplyRainbow(
            Red, time: HighlightMath.MinRainbowCycleDuration, cycleDuration: 0f);

        Assert.Equal(1f, result.R, 5);
        Assert.Equal(0f, result.G, 5);
        Assert.Equal(0f, result.B, 5);
    }

    [Theory]
    [InlineData(-10f, 0f)]
    [InlineData(-0.001f, 0f)]
    [InlineData(0f, 0f)]
    [InlineData(0.001f, 0.001f)]
    [InlineData(2.5f, 2.5f)]
    public void ClampIntensity_NegativeValuesBecomeZero(float input, float expected)
    {
        Assert.Equal(expected, HighlightMath.ClampIntensity(input), 5);
    }

    [Fact]
    public void ScaleForHighlight_ScalesRgbAndForcesOpaqueAlpha()
    {
        var color = new ColorRgba(0.5f, 0.25f, 0.1f, 0.2f);

        var result = HighlightMath.ScaleForHighlight(color, intensity: 2f);

        Assert.Equal(1f, result.R, 5);
        Assert.Equal(0.5f, result.G, 5);
        Assert.Equal(0.2f, result.B, 5);
        Assert.Equal(1f, result.A, 5);
    }

    [Fact]
    public void ScaleForHighlight_ZeroIntensity_ReturnsBlackWithOpaqueAlpha()
    {
        var result = HighlightMath.ScaleForHighlight(new ColorRgba(0.5f, 0.25f, 0.1f, 0.2f), 0f);

        Assert.Equal(0f, result.R, 5);
        Assert.Equal(0f, result.G, 5);
        Assert.Equal(0f, result.B, 5);
        Assert.Equal(1f, result.A, 5);
    }

    [Fact]
    public void RgbToHsv_RoundTripsThroughHsvToRgb()
    {
        var original = new ColorRgba(0.2f, 0.6f, 0.9f, 1f);

        HighlightMath.RgbToHsv(original, out float h, out float s, out float v);
        var result = HighlightMath.HsvToRgb(h, s, v);

        Assert.Equal(original.R, result.R, 5);
        Assert.Equal(original.G, result.G, 5);
        Assert.Equal(original.B, result.B, 5);
        Assert.Equal(1f, result.A, 5);
    }
}
