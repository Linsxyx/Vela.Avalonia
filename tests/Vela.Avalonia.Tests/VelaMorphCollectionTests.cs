using Vela.Avalonia.Controls;
using Vela.Avalonia.Gallery.Showcase;
using Xunit;

namespace Vela.Avalonia.Tests;

public class VelaMorphCollectionTests
{
    private static readonly double[] SampleAspects =
    [
        1.0, 0.72, 0.66, 0.68, 0.88, 0.84, 0.96, 0.78,
        0.66, 1.06, 0.80, 0.72, 0.92, 0.74, 0.90, 1.04,
        1.25, 0.80, 0.82, 0.94, 0.76, 0.96, 0.72, 0.86,
    ];

    [Theory]
    [InlineData(VelaCollectionLayoutMode.Grid)]
    [InlineData(VelaCollectionLayoutMode.Masonry)]
    [InlineData(VelaCollectionLayoutMode.List)]
    [InlineData(VelaCollectionLayoutMode.Carousel)]
    [InlineData(VelaCollectionLayoutMode.Helix)]
    public void LayoutEngine_AllModes_ProduceFiniteValidPoses(VelaCollectionLayoutMode mode)
    {
        var result = VelaMorphLayoutEngine.Compute(mode, SampleAspects, 1080, 540, focusOffset: 4.0);

        Assert.Equal(SampleAspects.Length, result.Poses.Length);
        Assert.True(result.ContentHeight >= 540.0);

        foreach (var pose in result.Poses)
        {
            Assert.False(double.IsNaN(pose.X) || double.IsInfinity(pose.X));
            Assert.False(double.IsNaN(pose.Y) || double.IsInfinity(pose.Y));
            Assert.True(pose.Width > 10.0 && !double.IsNaN(pose.Width));
            Assert.True(pose.Height > 10.0 && !double.IsNaN(pose.Height));
            Assert.True(pose.ScaleX > 0.0 && pose.ScaleY > 0.0);
            Assert.InRange(pose.Opacity, 0.0, 1.0);
            Assert.InRange(pose.ListBlend, 0.0, 1.0);
            Assert.InRange(pose.FooterBlend, 0.0, 1.0);
        }
    }

    [Fact]
    public void Grid_UsesEightColumnsAtDesktopWidth_AndUniformCardHeight()
    {
        var result = VelaMorphLayoutEngine.Compute(VelaCollectionLayoutMode.Grid, SampleAspects, 1040, 540);

        Assert.Equal(8, result.ColumnCount);
        var firstH = result.Poses[0].Height;
        Assert.All(result.Poses, p =>
        {
            Assert.Equal(firstH, p.Height, precision: 3);
            Assert.Equal(0.0, p.ListBlend);
            Assert.Equal(1.0, p.FooterBlend);
        });
    }

    [Fact]
    public void Masonry_PreservesAspectRatioProportions_AndHidesFooter()
    {
        var aspects = new[] { 0.65, 1.45, 1.0 };
        var result = VelaMorphLayoutEngine.Compute(VelaCollectionLayoutMode.Masonry, aspects, 960, 540);

        Assert.True(result.Poses[0].Height > result.Poses[2].Height);
        Assert.True(result.Poses[2].Height > result.Poses[1].Height);
        Assert.All(result.Poses, p =>
        {
            Assert.Equal(0.0, p.FooterBlend);
            Assert.Equal(0.0, p.ListBlend);
        });
    }

    [Fact]
    public void List_UsesThreeColumnMajorOrder_AndFullListBlend()
    {
        var result = VelaMorphLayoutEngine.Compute(VelaCollectionLayoutMode.List, SampleAspects, 1000, 540);

        Assert.Equal(3, result.ColumnCount);
        // Items 0..7 are column 0, item 8 starts column 1 at same Y as item 0
        Assert.Equal(result.Poses[0].X, result.Poses[1].X, precision: 2);
        Assert.True(result.Poses[1].Y > result.Poses[0].Y);
        Assert.True(result.Poses[8].X > result.Poses[0].X);
        Assert.Equal(result.Poses[0].Y, result.Poses[8].Y, precision: 2);
        Assert.All(result.Poses, p => Assert.Equal(1.0, p.ListBlend));
    }

    [Fact]
    public void Carousel_CentersFocusedCard_AndAppliesOpposing3DPerspectiveToNeighbors()
    {
        var result = VelaMorphLayoutEngine.Compute(VelaCollectionLayoutMode.Carousel, SampleAspects, 1000, 540, focusOffset: 8.0);

        var left = result.Poses[7];
        var center = result.Poses[8];
        var right = result.Poses[9];

        Assert.Equal(0.0, center.RotateY, precision: 3);
        Assert.True(left.RotateY < -5.0);
        Assert.True(right.RotateY > 5.0);
        Assert.True(center.ZIndex > left.ZIndex);
        Assert.True(center.ZIndex > right.ZIndex);
        Assert.True(center.ScaleX > left.ScaleX);
        Assert.True(left.X < center.X && center.X < right.X);
    }

    [Fact]
    public void Helix_SortsFrontCardsAboveBackCards_WithCylindricalDepthScaling()
    {
        var result = VelaMorphLayoutEngine.Compute(VelaCollectionLayoutMode.Helix, SampleAspects, 1000, 540, focusOffset: 0.0);

        var front = result.Poses[0];
        var side = result.Poses[3];
        var back = result.Poses[7]; // ~7 * 0.44 rad ≈ 3.08 rad ≈ PI (opposite side of cylinder)

        Assert.True(front.ZIndex > back.ZIndex);
        Assert.True(front.ScaleX > back.ScaleX);
        Assert.True(front.Opacity > back.Opacity);
        Assert.True(Math.Abs(side.RotateY) > 15.0);
    }

    [Fact]
    public void LayoutEngine_HandlesEmptyAndInvalidDimensionsGracefully()
    {
        var empty = VelaMorphLayoutEngine.Compute(VelaCollectionLayoutMode.Grid, [], double.NaN, -100);
        Assert.Empty(empty.Poses);
        Assert.True(empty.ContentHeight > 0);

        var badAspect = VelaMorphLayoutEngine.Compute(VelaCollectionLayoutMode.Masonry, [double.NaN, -2.0, 0.0], 0, 0);
        Assert.Equal(3, badAspect.Poses.Length);
        Assert.All(badAspect.Poses, p => Assert.True(p.Height > 10.0 && !double.IsNaN(p.Height)));
    }
}
