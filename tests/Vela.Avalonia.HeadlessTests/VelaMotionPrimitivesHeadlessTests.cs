using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Media;
using Vela.Avalonia.Controls;
using Vela.Avalonia.HeadlessTests.Infrastructure;
using Vela.Avalonia.Motion;
using Vela.Avalonia.Primitives;
using Vela.Avalonia.Tokens;
using Xunit;

namespace Vela.Avalonia.HeadlessTests;

public sealed class VelaMotionPrimitivesHeadlessTests
{
    [AvaloniaFact]
    public void VelaMotion_PressScale_DoesNotLeakAfterDetach()
    {
        HeadlessLeakVerifier.AssertCollected(() =>
        {
            var button = new Button { Content = "Tap" };
            VelaMotion.SetPressScaleEnabled(button, true);
            return button;
        }, nameof(VelaMotion.PressScaleEnabledProperty));
    }

    [AvaloniaFact]
    public void VelaMotion_RotateAngle_AppliesImmediatelyUnderReducedMotion()
    {
        var previous = VelaMotionOptions.ReducedMotion;
        try
        {
            VelaMotionOptions.ReducedMotion = true;
            var icon = new Border { Width = 16, Height = 16 };
            var window = new Window { Width = 200, Height = 120, Content = icon };
            window.Show();

            VelaMotion.SetRotateAngle(icon, 180.0);
            var rotate = Assert.IsType<RotateTransform>(icon.RenderTransform);
            Assert.Equal(180.0, rotate.Angle, 3);
            window.Close();
        }
        finally
        {
            VelaMotionOptions.ReducedMotion = previous;
        }
    }

    [AvaloniaFact]
    public void VelaCheckMark_SelfDrivesFromStateProperty()
    {
        var previous = VelaMotionOptions.ReducedMotion;
        try
        {
            VelaMotionOptions.ReducedMotion = true;
            var mark = new VelaCheckMark { Width = 18, Height = 18, Stroke = Brushes.White };
            var window = new Window { Width = 100, Height = 100, Content = mark };
            window.Show();

            mark.State = true;
            Assert.Equal(1.0, mark.DrawProgress, 3);
            Assert.Equal(0.0, mark.DashMorph, 3);

            mark.State = null;
            Assert.Equal(1.0, mark.DrawProgress, 3);
            Assert.Equal(1.0, mark.DashMorph, 3);

            mark.State = false;
            Assert.Equal(0.0, mark.DrawProgress, 3);
            window.Close();
        }
        finally
        {
            VelaMotionOptions.ReducedMotion = previous;
        }
    }

    [AvaloniaFact]
    public void VelaSurfaceRegistry_FallsBackGracefullyWhenUnregistered()
    {
        VelaSurfaceRegistry.Unregister(VelaGlassSurfaceProvider.Instance);
        try
        {
            var inner = new TextBlock { Text = "Dialog" };
            var surface = VelaSurfaceRegistry.CreateSurfaceOrFallback(new VelaSurfaceRequest
            {
                Material = VelaSurfaceMaterial.LiquidGlass,
                CornerRadius = new CornerRadius(16),
            }, inner);

            Assert.IsType<Border>(surface);
            Assert.Null(VelaSurfaceRegistry.CreateLens(new VelaLensRequest()));
        }
        finally
        {
            VelaGlassSurfaceProvider.EnsureRegistered();
        }
    }
}
