using SkiaSharp;
using Vela.Avalonia.Controls;
using Xunit;

namespace Vela.Avalonia.Tests;

public class VelaShaderBackgroundTests
{
    [Theory]
    [InlineData(60)]
    [InlineData(120)]
    [InlineData(144)]
    public void Palette_FollowsExponentialCurveAndStopsAtExactTarget(int hz)
    {
        var color = new VelaShaderBackground.PaletteColor();
        var target = new SKColor(19, 251, 0);
        color.SetTarget(new SKColor(251, 19, 255), snap: true);
        color.SetTarget(target, snap: false);
        var factor = 1f - MathF.Exp(-6.5f / hz);

        for (var frame = 1; frame <= hz; frame++)
        {
            color.Advance(factor);
            var remaining = Math.Exp(-6.5 * frame / hz);
            Assert.InRange(Math.Abs(color.Value.Red - (19 + 232 * remaining)), 0, 0.501);
            Assert.InRange(Math.Abs(color.Value.Green - (251 - 232 * remaining)), 0, 0.501);
        }

        Assert.False(color.IsAnimating);
        Assert.Equal(target, color.Value);
        color.Advance(factor);
        Assert.Equal(target, color.Value);
    }

    [Theory]
    [InlineData(60)]
    [InlineData(120)]
    [InlineData(144)]
    public void Palette_AccumulatesStepsSmallerThanHalfAByte(int hz)
    {
        var color = new VelaShaderBackground.PaletteColor();
        var start = new SKColor(123, 101, 55, 128);
        var target = new SKColor(125, 99, 56, 127);
        var factor = 1f - MathF.Exp(-6.5f / hz);
        color.SetTarget(start, snap: true);
        color.SetTarget(target, snap: false);
        color.Advance(factor);
        Assert.Equal(start, color.Value);
        Assert.True(color.IsAnimating);

        for (var frame = 1; frame < hz / 4; frame++)
            color.Advance(factor);

        Assert.False(color.IsAnimating);
        Assert.Equal(target, color.Value);
    }

    [Fact]
    public void Palette_SnapAndRetargetDiscardStaleFractionalProgress()
    {
        var color = new VelaShaderBackground.PaletteColor();
        var start = new SKColor(40, 40, 40);
        var target = new SKColor(42, 42, 42);
        color.SetTarget(start, snap: true);
        color.SetTarget(target, snap: false);
        color.Advance(0.2f);
        color.SetTarget(start, snap: false);
        Assert.False(color.IsAnimating);

        color.SetTarget(target, snap: false);
        color.Advance(0.2f);
        Assert.Equal(start, color.Value);
        color.SetTarget(target, snap: true);
        Assert.False(color.IsAnimating);
        Assert.Equal(target, color.Value);
    }
}
