using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Media;
using Avalonia.Styling;
using Vela.Avalonia.Controls;
using Vela.Avalonia.Motion;
using Vela.Avalonia.Primitives;
using Vela.Avalonia.Tokens;
using Xunit;

namespace Vela.Avalonia.Tests;

public class Vela035FeaturesTests
{
    [Fact]
    public void VelaMotionOptions_EnableBrushTransitions_TogglesLiveAndNewTransitions()
    {
        var previous = VelaMotionOptions.EnableBrushTransitions;
        try
        {
            VelaMotionOptions.EnableBrushTransitions = true;
            var changedCount = 0;
            void OnChanged(object? s, EventArgs e) => changedCount++;
            VelaMotionOptions.EnableBrushTransitionsChanged += OnChanged;

            try
            {
                var existing = new VelaBrushTransition
                {
                    Property = Border.BackgroundProperty,
                    Duration = TimeSpan.FromMilliseconds(160),
                };

                Assert.Equal(TimeSpan.FromMilliseconds(160), existing.ConfiguredDuration);
                Assert.Equal(TimeSpan.FromMilliseconds(160), existing.Duration);

                VelaMotionOptions.EnableBrushTransitions = false;
                Assert.Equal(1, changedCount);
                Assert.Equal(TimeSpan.Zero, existing.Duration);
                Assert.Equal(TimeSpan.FromMilliseconds(160), existing.ConfiguredDuration);

                // Setting same value does not re-fire event
                VelaMotionOptions.EnableBrushTransitions = false;
                Assert.Equal(1, changedCount);

                // New transitions created while disabled collapse immediately while retaining ConfiguredDuration
                var createdWhileDisabled = new VelaBrushTransition
                {
                    Property = Border.BorderBrushProperty,
                    Duration = TimeSpan.FromMilliseconds(120),
                };
                Assert.Equal(TimeSpan.Zero, createdWhileDisabled.Duration);
                Assert.Equal(TimeSpan.FromMilliseconds(120), createdWhileDisabled.ConfiguredDuration);

                // Re-enabling restores both existing and newly created transitions
                VelaMotionOptions.EnableBrushTransitions = true;
                Assert.Equal(2, changedCount);
                Assert.Equal(TimeSpan.FromMilliseconds(160), existing.Duration);
                Assert.Equal(TimeSpan.FromMilliseconds(120), createdWhileDisabled.Duration);
            }
            finally
            {
                VelaMotionOptions.EnableBrushTransitionsChanged -= OnChanged;
            }
        }
        finally
        {
            VelaMotionOptions.EnableBrushTransitions = previous;
        }
    }

    [Fact]
    public void VelaTheme_SurfaceProfile_DefaultsToOpaque_AndAmbientMergesTranslucentTokens()
    {
        var theme = new VelaTheme();
        Assert.Equal(VelaSurfaceProfile.Opaque, theme.SurfaceProfile);

        // Opaque Light & Dark control surfaces remain solid (A == 255)
        AssertSolidColor(theme, "VelaControlSurfaceBrush", ThemeVariant.Light, expectedOpaque: true);
        AssertSolidColor(theme, "VelaControlSurfaceBrush", ThemeVariant.Dark, expectedOpaque: true);
        AssertSolidColor(theme, "VelaControlTrackBrush", ThemeVariant.Light, expectedOpaque: true);
        AssertSolidColor(theme, "VelaControlTrackBrush", ThemeVariant.Dark, expectedOpaque: true);
        AssertSolidColor(theme, "VelaSurfaceRaisedBrush", ThemeVariant.Dark, expectedOpaque: true);

        // Opaque transparent rest brush matches VelaSurfaceMuted RGB with A == 0 (premultiplied-safe)
        AssertTransparentMatchesMutedRgb(theme, ThemeVariant.Light);
        AssertTransparentMatchesMutedRgb(theme, ThemeVariant.Dark);

        VelaSurfaceProfile? observed = null;
        void OnChanged(object? s, VelaSurfaceProfile p)
        {
            if (ReferenceEquals(s, theme))
                observed = p;
        }

        VelaTheme.SurfaceProfileChanged += OnChanged;
        try
        {
            theme.SurfaceProfile = VelaSurfaceProfile.Ambient;
            Assert.Equal(VelaSurfaceProfile.Ambient, observed);

            foreach (var variant in new[] { ThemeVariant.Light, ThemeVariant.Dark })
            {
                foreach (var key in new[]
                {
                    "VelaSurfaceBrush",
                    "VelaSurfaceRaisedBrush",
                    "VelaSurfaceMutedBrush",
                    "VelaSidebarBackgroundBrush",
                    "VelaBorderBrush",
                    "VelaBorderSubtleBrush",
                    "VelaBorderStrongBrush",
                    "VelaControlSurfaceBrush",
                    "VelaControlHoverBrush",
                    "VelaControlSelectedBrush",
                    "VelaControlBorderBrush",
                    "VelaControlBorderHoverBrush",
                    "VelaControlTrackBrush",
                    "VelaControlTrackHoverBrush",
                    "VelaControlTrackSurfaceBrush",
                    "VelaInputSurfaceBrush",
                    "VelaInputHoverBrush",
                    "VelaSkeletonBrush",
                })
                {
                    var color = AssertSolidColor(theme, key, variant, expectedOpaque: false);
                    Assert.True(color.A is > 0 and < 255, $"{key} ({variant}) should be translucent in Ambient profile, got {color}");
                }

                AssertTransparentMatchesMutedRgb(theme, variant);
            }

            // Dark Ambient transparent rest brush must be premultiplied-safe #00FFFFFF
            var darkAmbientTransparent = GetColor(theme, "VelaTransparentColor", ThemeVariant.Dark);
            Assert.Equal(Color.FromArgb(0x00, 0xFF, 0xFF, 0xFF), darkAmbientTransparent);

            // Accent switching works seamlessly alongside Ambient surface profile
            theme.Accent = VelaAccent.Blue;
            Assert.Equal(VelaAccentPalettes.Get(VelaAccent.Blue, isDark: true).Accent, GetColor(theme, "VelaAccentColor", ThemeVariant.Dark));
            Assert.Equal(Color.FromArgb(0x00, 0xFF, 0xFF, 0xFF), GetColor(theme, "VelaTransparentColor", ThemeVariant.Dark));

            // Switching back to Opaque restores opaque tokens cleanly
            theme.SurfaceProfile = VelaSurfaceProfile.Opaque;
            Assert.Equal(VelaSurfaceProfile.Opaque, observed);
            AssertSolidColor(theme, "VelaControlSurfaceBrush", ThemeVariant.Dark, expectedOpaque: true);
            AssertSolidColor(theme, "VelaControlTrackBrush", ThemeVariant.Light, expectedOpaque: true);
            AssertSolidColor(theme, "VelaSurfaceRaisedBrush", ThemeVariant.Dark, expectedOpaque: true);
        }
        finally
        {
            VelaTheme.SurfaceProfileChanged -= OnChanged;
        }
    }

    [Fact]
    public void VelaSettingsRow_CompactBreakpoint_DefaultsToZero_CoercesAndResolvesCleanly()
    {
        var row = new VelaSettingsRow();
        Assert.Equal(0.0, row.CompactBreakpoint);

        row.CompactBreakpoint = -100.0;
        Assert.Equal(0.0, row.CompactBreakpoint);

        row.CompactBreakpoint = double.NaN;
        Assert.Equal(0.0, row.CompactBreakpoint);

        row.CompactBreakpoint = 480.0;
        Assert.Equal(480.0, row.CompactBreakpoint);

        Assert.False(VelaSettingsRow.ResolveCompact(360, 0));
        Assert.False(VelaSettingsRow.ResolveCompact(0, 480));
        Assert.False(VelaSettingsRow.ResolveCompact(double.PositiveInfinity, 480));
        Assert.False(VelaSettingsRow.ResolveCompact(480, 480));
        Assert.False(VelaSettingsRow.ResolveCompact(600, 480));
        Assert.True(VelaSettingsRow.ResolveCompact(479.9, 480));
        Assert.True(VelaSettingsRow.ResolveCompact(320, 480));
    }

    [Fact]
    public void VelaWindow_SnapLayout_MetadataHitTestCoordsAndHoverClass_AreAotSafeAndAccurate()
    {
        Assert.True(VelaWindow.EnableWindowsSnapLayoutProperty.GetDefaultValue(typeof(VelaWindow)));

        Assert.Throws<ArgumentNullException>(() => VelaWindow.AttachWindowsSnapLayout(null!, new Button()));

        var bounds = new Rect(0, 0, 34, 28);

        // Inside with mouse up -> HTMAXBUTTON (9)
        var hitHover = VelaWindow.EvaluateSnapLayoutHitTest(
            canMaximize: true, WindowState.Normal, isButtonVisible: true, isButtonEnabled: true,
            bounds, new Point(17, 14), isLeftMouseButtonDown: false, out var isInside, out var handled);
        Assert.True(isInside);
        Assert.True(handled);
        Assert.Equal(9, hitHover);

        // Inside with left mouse down -> HTCLIENT (1) so Avalonia Button handles Click
        var hitPress = VelaWindow.EvaluateSnapLayoutHitTest(
            canMaximize: true, WindowState.Normal, isButtonVisible: true, isButtonEnabled: true,
            bounds, new Point(17, 14), isLeftMouseButtonDown: true, out isInside, out handled);
        Assert.True(isInside);
        Assert.True(handled);
        Assert.Equal(1, hitPress);

        // Outside button bounds -> unhandled
        var hitMiss = VelaWindow.EvaluateSnapLayoutHitTest(
            canMaximize: true, WindowState.Normal, isButtonVisible: true, isButtonEnabled: true,
            bounds, new Point(40, 14), isLeftMouseButtonDown: false, out isInside, out handled);
        Assert.False(isInside);
        Assert.False(handled);
        Assert.Equal(0, hitMiss);

        // FullScreen, !CanMaximize, hidden, or disabled -> unhandled
        Assert.Equal(0, VelaWindow.EvaluateSnapLayoutHitTest(true, WindowState.FullScreen, true, true, bounds, new Point(10, 10), false, out isInside, out handled));
        Assert.False(isInside);
        Assert.False(handled);

        Assert.Equal(0, VelaWindow.EvaluateSnapLayoutHitTest(false, WindowState.Normal, true, true, bounds, new Point(10, 10), false, out isInside, out handled));
        Assert.Equal(0, VelaWindow.EvaluateSnapLayoutHitTest(true, WindowState.Normal, false, true, bounds, new Point(10, 10), false, out isInside, out handled));
        Assert.Equal(0, VelaWindow.EvaluateSnapLayoutHitTest(true, WindowState.Normal, true, false, bounds, new Point(10, 10), false, out isInside, out handled));

        // Signed 16-bit multi-monitor negative coordinate unpacking
        var negX = unchecked((ushort)(short)-120);
        var negY = unchecked((ushort)(short)-40);
        nint packed = (int)((negY << 16) | negX);
        Assert.Equal(new PixelPoint(-120, -40), VelaWindow.UnpackScreenPoint(packed));

        // Zero-reflection class toggle
        var btn = new Button();
        Assert.DoesNotContain("snap-hover", btn.Classes);
        VelaWindow.ApplySnapHoverClass(btn, true);
        Assert.Contains("snap-hover", btn.Classes);
        VelaWindow.ApplySnapHoverClass(btn, false);
        Assert.DoesNotContain("snap-hover", btn.Classes);
    }

    [Fact]
    public void VelaActionSheet_Columns_DefaultsToOne_CoercesAndTogglesGridPseudoClass()
    {
        var sheet = new VelaActionSheet();
        Assert.Equal(1, sheet.Columns);
        Assert.DoesNotContain(":grid", sheet.Classes);

        sheet.Columns = 0;
        Assert.Equal(1, sheet.Columns);
        Assert.DoesNotContain(":grid", sheet.Classes);

        sheet.Columns = -3;
        Assert.Equal(1, sheet.Columns);

        sheet.Columns = 4;
        Assert.Equal(4, sheet.Columns);
        Assert.Contains(":grid", sheet.Classes);

        sheet.Columns = 1;
        Assert.DoesNotContain(":grid", sheet.Classes);
    }

    private static Color GetColor(VelaTheme theme, string key, ThemeVariant variant)
    {
        Assert.True(theme.Resources.TryGetResource(key, variant, out var value), $"Missing resource {key} ({variant})");
        return Assert.IsType<Color>(value);
    }

    private static Color AssertSolidColor(VelaTheme theme, string key, ThemeVariant variant, bool expectedOpaque)
    {
        Assert.True(theme.Resources.TryGetResource(key, variant, out var value), $"Missing resource {key} ({variant})");
        var brush = Assert.IsAssignableFrom<ISolidColorBrush>(value);
        if (expectedOpaque)
            Assert.Equal(255, brush.Color.A);
        return brush.Color;
    }

    private static void AssertTransparentMatchesMutedRgb(VelaTheme theme, ThemeVariant variant)
    {
        var transparent = GetColor(theme, "VelaTransparentColor", variant);
        var muted = GetColor(theme, "VelaSurfaceMutedColor", variant);
        Assert.Equal(0, transparent.A);
        Assert.Equal(muted.R, transparent.R);
        Assert.Equal(muted.G, transparent.G);
        Assert.Equal(muted.B, transparent.B);
    }
}
