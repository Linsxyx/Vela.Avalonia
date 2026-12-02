using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Vela.Avalonia.Controls;
using Xunit;

namespace Vela.Avalonia.Tests;

public class VelaContextMenuTests
{
    [Fact]
    public void AttachedMenuProperty_RoundTripsOnControl()
    {
        var border = new Border();
        var menu = new VelaContextMenu();
        VelaContextMenu.SetMenu(border, menu);

        Assert.Same(menu, VelaContextMenu.GetMenu(border));

        VelaContextMenu.SetMenu(border, null);
        Assert.Null(VelaContextMenu.GetMenu(border));
    }

    [Fact]
    public void OpeningCancel_PreventsMenuFromOpening()
    {
        var target = new Border();
        var menu = new VelaContextMenu();
        menu.Items.Add(new VelaMenuItem { Header = "Play" });
        menu.Opening += (_, e) => e.Cancel = true;

        menu.ShowAt(target);

        Assert.False(menu.IsOpen);
    }

    [Fact]
    public void ComputeNextFocusableIndex_SkipsDisabledAndWraps()
    {
        var flags = new[] { false, true, false, true, false };

        Assert.Equal(1, VelaContextMenu.ComputeNextFocusableIndex(flags, -1, Key.Down));
        Assert.Equal(3, VelaContextMenu.ComputeNextFocusableIndex(flags, 1, Key.Down));
        Assert.Equal(1, VelaContextMenu.ComputeNextFocusableIndex(flags, 3, Key.Down));

        Assert.Equal(3, VelaContextMenu.ComputeNextFocusableIndex(flags, -1, Key.Up));
        Assert.Equal(1, VelaContextMenu.ComputeNextFocusableIndex(flags, 3, Key.Up));
        Assert.Equal(3, VelaContextMenu.ComputeNextFocusableIndex(flags, 1, Key.Up));

        Assert.Equal(1, VelaContextMenu.ComputeNextFocusableIndex(flags, 3, Key.Home));
        Assert.Equal(3, VelaContextMenu.ComputeNextFocusableIndex(flags, 1, Key.End));
    }

    [Fact]
    public void ComputeNextFocusableIndex_ReturnsNegativeOneWhenAllDisabled()
    {
        var flags = new[] { false, false };

        Assert.Equal(-1, VelaContextMenu.ComputeNextFocusableIndex(flags, -1, Key.Down));
        Assert.Equal(-1, VelaContextMenu.ComputeNextFocusableIndex(flags, 0, Key.Home));
    }

    [Theory]
    [InlineData(PlacementMode.Pointer, 0, 0, -20, -14)]
    [InlineData(PlacementMode.BottomEdgeAlignedLeft, 0, 6, -20, -8)]
    [InlineData(PlacementMode.BottomEdgeAlignedRight, 0, 6, 20, -8)]
    [InlineData(PlacementMode.Bottom, 0, 6, 0, -8)]
    [InlineData(PlacementMode.Top, 0, -6, 0, 20)]
    [InlineData(PlacementMode.TopEdgeAlignedLeft, 0, -6, -20, 20)]
    [InlineData(PlacementMode.TopEdgeAlignedRight, 0, -6, 20, 20)]
    [InlineData(PlacementMode.RightEdgeAlignedTop, 10, -5, -10, -19)]
    [InlineData(PlacementMode.LeftEdgeAlignedTop, -4, 0, 16, -14)]
    [InlineData(PlacementMode.Right, 4, 0, -16, 6)]
    [InlineData(PlacementMode.Left, -4, 0, 16, 6)]
    public void ComputeShadowCompensatedOffsets_AlignsVisibleCardAcrossPlacements(
        PlacementMode placement,
        double requestedX,
        double requestedY,
        double expectedX,
        double expectedY)
    {
        var (actualX, actualY) = VelaPopupSurface.ComputeShadowCompensatedOffsets(
            placement,
            VelaPopupSurface.DefaultShadowMargin,
            requestedX,
            requestedY);

        Assert.Equal(expectedX, actualX, precision: 6);
        Assert.Equal(expectedY, actualY, precision: 6);
    }
}
