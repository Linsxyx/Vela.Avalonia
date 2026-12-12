using System.Collections.Concurrent;
using System.Globalization;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Media.Imaging;

namespace Vela.Avalonia.Gallery.Showcase;

/// <summary>
/// Visual presentation style for a <see cref="VelaMorphItem"/> card preview.
/// </summary>
public enum VelaMorphArtworkKind
{
    Typographic,
    MeshGradient,
    EditorialScene,
    Image,
}

/// <summary>
/// Built-in rich collection item model for <see cref="VelaMorphCollection"/>.
/// Callers may bind a collection of <see cref="VelaMorphItem"/> instances for zero-boilerplate
/// adaptive Grid / Masonry / List / Carousel / Helix cards, or bind arbitrary models with a custom <see cref="VelaMorphCollection.ItemTemplate"/>.
/// </summary>
public sealed class VelaMorphItem
{
    public string Title { get; init; } = string.Empty;
    public string Subtitle { get; init; } = string.Empty;
    public string DetailLine { get; init; } = string.Empty;
    public string MetaText { get; init; } = string.Empty;
    public string Category { get; init; } = string.Empty;
    public string Description { get; init; } = string.Empty;

    /// <summary>
    /// Natural width / height aspect ratio preserved in Masonry mode (e.g. 0.72 portrait, 1.0 square, 1.45 landscape).
    /// </summary>
    public double AspectRatio { get; init; } = 1.0;

    public VelaMorphArtworkKind Kind { get; init; } = VelaMorphArtworkKind.Typographic;

    /// <summary>
    /// Optional 4-color palette used when <see cref="Kind"/> is <see cref="VelaMorphArtworkKind.MeshGradient"/>.
    /// </summary>
    public Color[]? MeshPalette { get; init; }

    /// <summary>
    /// Optional built-in editorial vector scene identifier when <see cref="Kind"/> is <see cref="VelaMorphArtworkKind.EditorialScene"/>.
    /// Supported keys: <c>"OpalLamp"</c>, <c>"LinenThrow"</c>, <c>"OakChair"</c>, <c>"NightCarafe"</c>, <c>"DuskBerlenga"</c>.
    /// </summary>
    public string? SceneKey { get; init; }

    /// <summary>
    /// Optional raster or vector image displayed when <see cref="Kind"/> is <see cref="VelaMorphArtworkKind.Image"/>.
    /// </summary>
    public IImage? ImageSource { get; init; }
}

/// <summary>
/// High-DPI cached vector artwork renderer for <see cref="VelaMorphItem"/> previews.
/// Caches gradient brushes and formatted text per item/size to keep rendering allocation-free during animations.
/// </summary>
public sealed class VelaMorphArtwork : Control
{
    public static readonly StyledProperty<VelaMorphItem?> ItemProperty =
        AvaloniaProperty.Register<VelaMorphArtwork, VelaMorphItem?>(nameof(Item));

    public static readonly StyledProperty<double> CornerRadiusValueProperty =
        AvaloniaProperty.Register<VelaMorphArtwork, double>(nameof(CornerRadiusValue), 10.0);

    public static readonly StyledProperty<IBrush?> TypographicBackgroundProperty =
        AvaloniaProperty.Register<VelaMorphArtwork, IBrush?>(nameof(TypographicBackground));

    public static readonly StyledProperty<IBrush?> TypographicBorderBrushProperty =
        AvaloniaProperty.Register<VelaMorphArtwork, IBrush?>(nameof(TypographicBorderBrush));

    public static readonly StyledProperty<IBrush?> TypographicForegroundProperty =
        AvaloniaProperty.Register<VelaMorphArtwork, IBrush?>(nameof(TypographicForeground));

    public static readonly StyledProperty<IBrush?> TypographicMutedForegroundProperty =
        AvaloniaProperty.Register<VelaMorphArtwork, IBrush?>(nameof(TypographicMutedForeground));

    public VelaMorphItem? Item
    {
        get => GetValue(ItemProperty);
        set => SetValue(ItemProperty, value);
    }

    public double CornerRadiusValue
    {
        get => GetValue(CornerRadiusValueProperty);
        set => SetValue(CornerRadiusValueProperty, value);
    }

    public IBrush? TypographicBackground
    {
        get => GetValue(TypographicBackgroundProperty);
        set => SetValue(TypographicBackgroundProperty, value);
    }

    public IBrush? TypographicBorderBrush
    {
        get => GetValue(TypographicBorderBrushProperty);
        set => SetValue(TypographicBorderBrushProperty, value);
    }

    public IBrush? TypographicForeground
    {
        get => GetValue(TypographicForegroundProperty);
        set => SetValue(TypographicForegroundProperty, value);
    }

    public IBrush? TypographicMutedForeground
    {
        get => GetValue(TypographicMutedForegroundProperty);
        set => SetValue(TypographicMutedForegroundProperty, value);
    }

    private static readonly Color[] FallbackPalette =
    [
        Color.FromRgb(120, 102, 232),
        Color.FromRgb(236, 106, 72),
        Color.FromRgb(94, 188, 134),
        Color.FromRgb(186, 140, 232),
    ];

    private static readonly IBrush DefaultTypoBg = new SolidColorBrush(Color.FromRgb(248, 248, 248)).ToImmutable();
    private static readonly IBrush DefaultTypoBorder = new SolidColorBrush(Color.FromRgb(236, 236, 236)).ToImmutable();
    private static readonly IBrush DefaultTypoFg = new SolidColorBrush(Color.FromRgb(22, 22, 24)).ToImmutable();
    private static readonly IBrush DefaultTypoMuted = new SolidColorBrush(Color.FromRgb(118, 118, 122)).ToImmutable();
    private static readonly Typeface SemiBoldTypeface = new(FontFamily.Default, FontStyle.Normal, FontWeight.SemiBold);
    private static readonly Typeface RegularTypeface = new(FontFamily.Default, FontStyle.Normal, FontWeight.Normal);

    private static readonly IBrush MeshSheenBrush = new LinearGradientBrush
    {
        StartPoint = new RelativePoint(0.0, 0.0, RelativeUnit.Relative),
        EndPoint = new RelativePoint(0.7, 0.7, RelativeUnit.Relative),
        GradientStops =
        {
            new GradientStop(Color.FromArgb(42, 255, 255, 255), 0.0),
            new GradientStop(Color.FromArgb(0, 255, 255, 255), 0.55),
            new GradientStop(Color.FromArgb(22, 0, 0, 0), 1.0),
        },
    }.ToImmutable();

    // Shared immutable editorial scene brushes (zero per-frame allocations)
    private static readonly IBrush LampWallBrush = CreateLinearBrush(0, 0, 1, 1,
        (Color.FromRgb(210, 198, 182), 0.0), (Color.FromRgb(234, 223, 206), 0.55), (Color.FromRgb(186, 171, 152), 1.0));
    private static readonly IBrush LampHaloBrush = CreateRadialBrush(0.64, 0.36, 0.65, Color.FromRgb(255, 244, 214), 0.92);
    private static readonly IBrush LampTableBrush = CreateLinearBrush(0, 0, 0, 1,
        (Color.FromRgb(64, 46, 36), 0.0), (Color.FromRgb(34, 24, 18), 1.0));
    private static readonly IBrush LampBook1Brush = new SolidColorBrush(Color.FromRgb(168, 156, 142)).ToImmutable();
    private static readonly IBrush LampBook2Brush = new SolidColorBrush(Color.FromRgb(126, 114, 102)).ToImmutable();
    private static readonly IBrush LampStemBrush = CreateLinearBrush(0, 0, 1, 0,
        (Color.FromRgb(226, 220, 212), 0.0), (Color.FromRgb(252, 249, 242), 0.45), (Color.FromRgb(210, 200, 188), 1.0));
    private static readonly IBrush LampDomeBrush = new RadialGradientBrush
    {
        Center = new RelativePoint(0.45, 0.38, RelativeUnit.Relative),
        GradientOrigin = new RelativePoint(0.42, 0.32, RelativeUnit.Relative),
        RadiusX = new RelativeScalar(0.75, RelativeUnit.Relative),
        RadiusY = new RelativeScalar(0.75, RelativeUnit.Relative),
        GradientStops =
        {
            new GradientStop(Color.FromRgb(255, 253, 244), 0.0),
            new GradientStop(Color.FromRgb(248, 238, 214), 0.65),
            new GradientStop(Color.FromRgb(226, 212, 188), 1.0),
        },
    }.ToImmutable();

    private static readonly IBrush LinenBgBrush = CreateLinearBrush(0, 0, 1, 1,
        (Color.FromRgb(82, 86, 88), 0.0), (Color.FromRgb(116, 118, 116), 0.45), (Color.FromRgb(64, 58, 52), 1.0));
    private static readonly IBrush LinenWoodBrush = new SolidColorBrush(Color.FromRgb(88, 72, 58)).ToImmutable();
    private static readonly IBrush[] LinenFoldBrushes =
    [
        CreateFoldBrush(Color.FromRgb(166, 152, 134)),
        CreateFoldBrush(Color.FromRgb(198, 186, 168)),
        CreateFoldBrush(Color.FromRgb(226, 222, 214)),
        CreateFoldBrush(Color.FromRgb(242, 240, 235)),
    ];

    private static readonly IBrush ChairWallBrush = CreateLinearBrush(0, 0, 1, 1,
        (Color.FromRgb(156, 150, 140), 0.0), (Color.FromRgb(186, 182, 174), 0.6), (Color.FromRgb(168, 162, 152), 1.0));
    private static readonly IBrush ChairFloorBrush = new SolidColorBrush(Color.FromRgb(142, 138, 130)).ToImmutable();
    private static readonly IBrush ChairShadowBrush = new SolidColorBrush(Color.FromArgb(65, 32, 28, 22)).ToImmutable();
    private static readonly IBrush ChairOakBrush = new SolidColorBrush(Color.FromRgb(118, 82, 48)).ToImmutable();
    private static readonly IBrush ChairOakLightBrush = new SolidColorBrush(Color.FromRgb(146, 104, 64)).ToImmutable();
    private static readonly IBrush ChairSeatBrush = new SolidColorBrush(Color.FromRgb(186, 148, 102)).ToImmutable();
    private static readonly IBrush ChairThrowBrush = new SolidColorBrush(Color.FromRgb(238, 232, 220)).ToImmutable();

    private static readonly IBrush CarafeBgBrush = CreateLinearBrush(0, 0, 1, 1,
        (Color.FromRgb(226, 226, 224), 0.0), (Color.FromRgb(208, 210, 212), 0.55), (Color.FromRgb(186, 188, 190), 1.0));
    private static readonly IBrush CarafeTrayBrush = new SolidColorBrush(Color.FromArgb(90, 255, 255, 255)).ToImmutable();
    private static readonly IPen CarafeTrayPen = new Pen(new SolidColorBrush(Color.FromArgb(140, 120, 128, 136)).ToImmutable(), 1.2).ToImmutable();
    private static readonly IBrush CarafeGlassBrush = CreateLinearBrush(0, 0, 1, 1,
        (Color.FromArgb(200, 245, 250, 255), 0.0), (Color.FromArgb(120, 165, 182, 198), 0.5), (Color.FromArgb(190, 235, 244, 250), 1.0));
    private static readonly IPen CarafeGlassPen = new Pen(new SolidColorBrush(Color.FromArgb(180, 96, 110, 124)).ToImmutable(), 1.4).ToImmutable();
    private static readonly IBrush CarafeStreamBrush = new SolidColorBrush(Color.FromArgb(210, 224, 240, 252)).ToImmutable();

    private static readonly IBrush DuskSkyBrush = new LinearGradientBrush
    {
        StartPoint = new RelativePoint(0, 0, RelativeUnit.Relative),
        EndPoint = new RelativePoint(0, 1, RelativeUnit.Relative),
        GradientStops =
        {
            new GradientStop(Color.FromRgb(102, 114, 134), 0.0),
            new GradientStop(Color.FromRgb(186, 152, 142), 0.44),
            new GradientStop(Color.FromRgb(226, 174, 140), 0.64),
            new GradientStop(Color.FromRgb(74, 88, 102), 0.65),
            new GradientStop(Color.FromRgb(32, 42, 52), 1.0),
        },
    }.ToImmutable();
    private static readonly IBrush DuskRidge1Brush = new SolidColorBrush(Color.FromRgb(48, 54, 62)).ToImmutable();
    private static readonly IBrush DuskRidge2Brush = new SolidColorBrush(Color.FromRgb(42, 48, 56)).ToImmutable();
    private static readonly IBrush DuskGlowBrush = CreateRadialBrush(0.78, 0.56, 0.14, Color.FromRgb(255, 228, 168), 0.88);
    private static readonly IPen DuskRipplePen = new Pen(new SolidColorBrush(Color.FromArgb(42, 232, 198, 172)).ToImmutable(), 1.0).ToImmutable();

    // Shared lightweight rasterized mesh-gradient texture cache (128x128 smooth blobs -> single GPU blit per card)
    private static readonly ConcurrentDictionary<(Color, Color, Color, Color), RenderTargetBitmap> MeshTextureCache = new();
    private static readonly ConcurrentDictionary<string, RenderTargetBitmap> SceneTextureCache = new();

    // Per-instance cached typographic border pen & formatted text
    private IBrush? _cachedBorderBrush;
    private Pen? _cachedBorderPen;

    private VelaMorphItem? _cachedTextItem;
    private double _cachedTextW = -1;
    private double _cachedTextH = -1;
    private IBrush? _cachedTextFg;
    private IBrush? _cachedTextMuted;
    private FormattedText? _cachedTitleText;
    private FormattedText? _cachedMetaText;
    private double _cachedTextPad;
    private double _cachedMetaY;

    static VelaMorphArtwork()
    {
        AffectsRender<VelaMorphArtwork>(
            ItemProperty,
            CornerRadiusValueProperty,
            TypographicBackgroundProperty,
            TypographicBorderBrushProperty,
            TypographicForegroundProperty,
            TypographicMutedForegroundProperty);
    }

    public override void Render(DrawingContext context)
    {
        var bounds = new Rect(0, 0, Bounds.Width, Bounds.Height);
        if (bounds.Width < 1.0 || bounds.Height < 1.0)
            return;

        var radius = Math.Clamp(CornerRadiusValue, 0.0, Math.Min(bounds.Width, bounds.Height) * 0.5);
        var rounded = new RoundedRect(bounds, radius);

        using var clip = context.PushClip(rounded);

        var item = Item;
        if (item is null)
        {
            context.DrawRectangle(TypographicBackground ?? DefaultTypoBg, null, bounds);
            return;
        }

        switch (item.Kind)
        {
            case VelaMorphArtworkKind.MeshGradient:
                RenderMeshGradient(context, bounds, item);
                break;

            case VelaMorphArtworkKind.EditorialScene:
                RenderEditorialScene(context, bounds, item.SceneKey);
                break;

            case VelaMorphArtworkKind.Image when item.ImageSource is not null:
                RenderCoverImage(context, bounds, item.ImageSource);
                break;

            default:
                RenderTypographic(context, bounds, rounded, item);
                break;
        }
    }

    private void RenderTypographic(DrawingContext context, Rect bounds, RoundedRect rounded, VelaMorphItem item)
    {
        var bg = TypographicBackground ?? DefaultTypoBg;
        var borderBrush = TypographicBorderBrush ?? DefaultTypoBorder;
        var fg = TypographicForeground ?? DefaultTypoFg;
        var muted = TypographicMutedForeground ?? DefaultTypoMuted;

        if (!ReferenceEquals(_cachedBorderBrush, borderBrush) || _cachedBorderPen is null)
        {
            _cachedBorderBrush = borderBrush;
            _cachedBorderPen = new Pen(borderBrush, 1.0);
        }

        context.DrawRectangle(bg, _cachedBorderPen, rounded);

        if (!ReferenceEquals(_cachedTextItem, item) ||
            Math.Abs(_cachedTextW - bounds.Width) > 0.5 ||
            Math.Abs(_cachedTextH - bounds.Height) > 0.5 ||
            !ReferenceEquals(_cachedTextFg, fg) ||
            !ReferenceEquals(_cachedTextMuted, muted))
        {
            RebuildTypographicCache(bounds, item, fg, muted);
        }

        if (_cachedTitleText is not null)
            context.DrawText(_cachedTitleText, new Point(_cachedTextPad, _cachedTextPad));

        if (_cachedMetaText is not null)
            context.DrawText(_cachedMetaText, new Point(_cachedTextPad, _cachedMetaY));
    }

    private void RebuildTypographicCache(Rect bounds, VelaMorphItem item, IBrush fg, IBrush muted)
    {
        _cachedTextItem = item;
        _cachedTextW = bounds.Width;
        _cachedTextH = bounds.Height;
        _cachedTextFg = fg;
        _cachedTextMuted = muted;

        var minDim = Math.Min(bounds.Width, bounds.Height);
        var isThumb = minDim < 58.0;
        var pad = isThumb ? 4.5 : Math.Clamp(minDim * 0.11, 10.0, 22.0);
        var titleSize = isThumb ? 7.8 : Math.Clamp(minDim * 0.108, 12.0, 21.0);
        var metaSize = isThumb ? 7.4 : Math.Clamp(minDim * 0.095, 11.0, 17.5);
        var maxTextW = Math.Max(12.0, bounds.Width - pad * 2.0);
        _cachedTextPad = pad;

        if (!string.IsNullOrEmpty(item.Title))
        {
            _cachedTitleText = new FormattedText(
                item.Title,
                CultureInfo.CurrentUICulture,
                FlowDirection.LeftToRight,
                SemiBoldTypeface,
                titleSize,
                fg)
            {
                MaxTextWidth = maxTextW,
                MaxTextHeight = Math.Max(titleSize * 1.4, bounds.Height * 0.56),
                Trimming = TextTrimming.CharacterEllipsis,
            };
        }
        else
        {
            _cachedTitleText = null;
        }

        if (!string.IsNullOrEmpty(item.MetaText))
        {
            _cachedMetaText = new FormattedText(
                item.MetaText,
                CultureInfo.CurrentUICulture,
                FlowDirection.LeftToRight,
                RegularTypeface,
                metaSize,
                muted)
            {
                MaxTextWidth = maxTextW,
                MaxLineCount = 1,
                Trimming = TextTrimming.CharacterEllipsis,
            };
            _cachedMetaY = Math.Max(pad + titleSize + 2.0, bounds.Height - pad - _cachedMetaText.Height);
        }
        else
        {
            _cachedMetaText = null;
        }
    }

    private void RenderMeshGradient(DrawingContext context, Rect bounds, VelaMorphItem item)
    {
        var colors = item.MeshPalette is { Length: >= 3 } ? item.MeshPalette : FallbackPalette;
        var c0 = colors[0];
        var c1 = colors[1];
        var c2 = colors[2];
        var c3 = colors.Length >= 4 ? colors[3] : BlendColors(c0, c2, 0.5);
        var key = (c0, c1, c2, c3);

        var bitmap = GetOrCreateMeshBitmap(key);
        if (bitmap is not null)
        {
            context.DrawImage(bitmap, bounds);
            return;
        }

        DrawMeshGradientDirect(context, bounds, c0, c1, c2, c3);
    }

    private static RenderTargetBitmap? GetOrCreateMeshBitmap((Color C0, Color C1, Color C2, Color C3) key)
    {
        if (MeshTextureCache.TryGetValue(key, out var existing))
            return existing;

        try
        {
            const int size = 128;
            var rtb = new RenderTargetBitmap(new PixelSize(size, size), new Vector(96, 96));
            using (var ctx = rtb.CreateDrawingContext())
            {
                DrawMeshGradientDirect(ctx, new Rect(0, 0, size, size), key.C0, key.C1, key.C2, key.C3);
            }

            return MeshTextureCache.GetOrAdd(key, rtb);
        }
        catch
        {
            return null;
        }
    }

    private static void DrawMeshGradientDirect(DrawingContext context, Rect bounds, Color c0, Color c1, Color c2, Color c3)
    {
        var meshBase = CreateLinearBrush(0.0, 0.0, 1.0, 1.0, (c0, 0.0), (c3, 0.52), (c2, 1.0));
        var lobe0 = CreateRadialBrush(0.22, 0.20, 0.85, c0, 0.94);
        var lobe1 = CreateRadialBrush(0.84, 0.28, 0.82, c3, 0.90);
        var lobe2 = CreateRadialBrush(0.24, 0.84, 0.88, c1, 0.96);
        var lobe3 = CreateRadialBrush(0.82, 0.82, 0.80, c2, 0.92);

        context.DrawRectangle(meshBase, null, bounds);
        context.DrawRectangle(lobe0, null, bounds);
        context.DrawRectangle(lobe1, null, bounds);
        context.DrawRectangle(lobe2, null, bounds);
        context.DrawRectangle(lobe3, null, bounds);
        context.DrawRectangle(MeshSheenBrush, null, bounds);
    }

    private static void RenderCoverImage(DrawingContext context, Rect bounds, IImage image)
    {
        var imgSize = image.Size;
        if (imgSize.Width <= 0 || imgSize.Height <= 0)
            return;

        var scale = Math.Max(bounds.Width / imgSize.Width, bounds.Height / imgSize.Height);
        var drawW = imgSize.Width * scale;
        var drawH = imgSize.Height * scale;
        var dest = new Rect(
            (bounds.Width - drawW) * 0.5,
            (bounds.Height - drawH) * 0.5,
            drawW,
            drawH);
        context.DrawImage(image, dest);
    }

    private static void RenderEditorialScene(DrawingContext context, Rect bounds, string? sceneKey)
    {
        if (!string.IsNullOrEmpty(sceneKey))
        {
            var bitmap = GetOrCreateSceneBitmap(sceneKey);
            if (bitmap is not null)
            {
                RenderCoverImage(context, bounds, bitmap);
                return;
            }
        }

        DrawEditorialSceneDirect(context, bounds, sceneKey);
    }

    private static RenderTargetBitmap? GetOrCreateSceneBitmap(string sceneKey)
    {
        if (SceneTextureCache.TryGetValue(sceneKey, out var existing))
            return existing;

        try
        {
            const int size = 256;
            var rtb = new RenderTargetBitmap(new PixelSize(size, size), new Vector(96, 96));
            using (var ctx = rtb.CreateDrawingContext())
            {
                DrawEditorialSceneDirect(ctx, new Rect(0, 0, size, size), sceneKey);
            }

            return SceneTextureCache.GetOrAdd(sceneKey, rtb);
        }
        catch
        {
            return null;
        }
    }

    private static void DrawEditorialSceneDirect(DrawingContext context, Rect bounds, string? sceneKey)
    {
        switch (sceneKey)
        {
            case "OpalLamp":
                RenderOpalLampScene(context, bounds);
                break;
            case "LinenThrow":
                RenderLinenThrowScene(context, bounds);
                break;
            case "OakChair":
                RenderOakChairScene(context, bounds);
                break;
            case "NightCarafe":
                RenderNightCarafeScene(context, bounds);
                break;
            case "DuskBerlenga":
                RenderDuskBerlengaScene(context, bounds);
                break;
            default:
                context.DrawRectangle(LampWallBrush, null, bounds);
                break;
        }
    }

    private static void RenderOpalLampScene(DrawingContext context, Rect b)
    {
        context.DrawRectangle(LampWallBrush, null, b);
        context.DrawRectangle(LampHaloBrush, null, b);

        var tableY = b.Height * 0.84;
        context.DrawRectangle(LampTableBrush, null, new Rect(0, tableY, b.Width, b.Height - tableY));

        var bookW = b.Width * 0.14;
        context.DrawRectangle(LampBook1Brush, null, new Rect(b.Width * 0.02, b.Height * 0.52, bookW, tableY - b.Height * 0.52));
        context.DrawRectangle(LampBook2Brush, null, new Rect(b.Width * 0.17, b.Height * 0.56, bookW * 0.72, tableY - b.Height * 0.56));

        var stemW = b.Width * 0.25;
        var stemX = b.Width * 0.52;
        var stemTop = b.Height * 0.44;
        context.DrawRectangle(LampStemBrush, null, new RoundedRect(new Rect(stemX, stemTop, stemW, tableY - stemTop + 2), 4));

        var domeW = b.Width * 0.62;
        var domeH = b.Height * 0.36;
        var domeRect = new Rect(stemX + (stemW - domeW) * 0.5, b.Height * 0.17, domeW, domeH);
        context.DrawRectangle(LampDomeBrush, null, new RoundedRect(domeRect, domeW * 0.5, domeW * 0.5, 10, 10));
    }

    private static void RenderLinenThrowScene(DrawingContext context, Rect b)
    {
        context.DrawRectangle(LinenBgBrush, null, b);
        context.DrawRectangle(LinenWoodBrush, null, new Rect(0, b.Height * 0.72, b.Width, b.Height * 0.28));

        for (var i = 0; i < LinenFoldBrushes.Length; i++)
        {
            var top = b.Height * (0.62 - i * 0.13);
            var h = b.Height * 0.22;
            var left = b.Width * (0.04 + (i % 2) * 0.05);
            var w = b.Width * (0.90 - i * 0.05);
            context.DrawRectangle(LinenFoldBrushes[i], null, new RoundedRect(new Rect(left, top, w, h), b.Width * 0.08));
        }
    }

    private static void RenderOakChairScene(DrawingContext context, Rect b)
    {
        context.DrawRectangle(ChairWallBrush, null, b);
        var floorY = b.Height * 0.78;
        context.DrawRectangle(ChairFloorBrush, null, new Rect(0, floorY, b.Width, b.Height - floorY));

        context.DrawEllipse(ChairShadowBrush, null, new Point(b.Width * 0.52, b.Height * 0.86), b.Width * 0.34, b.Height * 0.055);

        var oakPen = new Pen(ChairOakBrush, Math.Max(2.2, b.Width * 0.028), lineCap: PenLineCap.Round);
        var oakLightPen = new Pen(ChairOakLightBrush, Math.Max(2.0, b.Width * 0.024), lineCap: PenLineCap.Round);

        context.DrawLine(oakPen, new Point(b.Width * 0.26, b.Height * 0.44), new Point(b.Width * 0.34, b.Height * 0.84));
        context.DrawLine(oakPen, new Point(b.Width * 0.72, b.Height * 0.58), new Point(b.Width * 0.64, b.Height * 0.86));
        context.DrawLine(oakLightPen, new Point(b.Width * 0.32, b.Height * 0.64), new Point(b.Width * 0.76, b.Height * 0.58));

        context.DrawRectangle(ChairSeatBrush, null, new RoundedRect(new Rect(b.Width * 0.22, b.Height * 0.44, b.Width * 0.46, b.Height * 0.24), 8));
        context.DrawRectangle(ChairThrowBrush, null, new RoundedRect(new Rect(b.Width * 0.25, b.Height * 0.40, b.Width * 0.30, b.Height * 0.22), 10));
    }

    private static void RenderNightCarafeScene(DrawingContext context, Rect b)
    {
        context.DrawRectangle(CarafeBgBrush, null, b);
        context.DrawEllipse(CarafeTrayBrush, CarafeTrayPen, new Point(b.Width * 0.52, b.Height * 0.82), b.Width * 0.44, b.Height * 0.14);
        context.DrawRectangle(CarafeGlassBrush, CarafeGlassPen, new RoundedRect(new Rect(b.Width * 0.34, b.Height * 0.24, b.Width * 0.36, b.Height * 0.32), 14));
        context.DrawRectangle(CarafeGlassBrush, CarafeGlassPen, new RoundedRect(new Rect(b.Width * 0.56, b.Height * 0.58, b.Width * 0.22, b.Height * 0.26), 6));
        context.DrawLine(new Pen(CarafeStreamBrush, Math.Max(2.0, b.Width * 0.025), lineCap: PenLineCap.Round), new Point(b.Width * 0.66, b.Height * 0.48), new Point(b.Width * 0.67, b.Height * 0.72));
    }

    private static void RenderDuskBerlengaScene(DrawingContext context, Rect b)
    {
        context.DrawRectangle(DuskSkyBrush, null, b);
        var ridgeY = b.Height * 0.63;
        context.DrawEllipse(DuskRidge1Brush, null, new Point(b.Width * 0.25, ridgeY), b.Width * 0.40, b.Height * 0.08);
        context.DrawEllipse(DuskRidge2Brush, null, new Point(b.Width * 0.80, ridgeY + 2), b.Width * 0.30, b.Height * 0.06);
        context.DrawRectangle(DuskGlowBrush, null, b);

        for (var i = 0; i < 6; i++)
        {
            var y = b.Height * (0.69 + i * 0.052);
            context.DrawLine(DuskRipplePen, new Point(b.Width * 0.06, y), new Point(b.Width * 0.94, y));
        }
    }

    private static IBrush CreateLinearBrush(double x0, double y0, double x1, double y1, params (Color Color, double Offset)[] stops)
    {
        var brush = new LinearGradientBrush
        {
            StartPoint = new RelativePoint(x0, y0, RelativeUnit.Relative),
            EndPoint = new RelativePoint(x1, y1, RelativeUnit.Relative),
        };
        foreach (var (color, offset) in stops)
            brush.GradientStops.Add(new GradientStop(color, offset));
        return brush.ToImmutable();
    }

    private static IBrush CreateRadialBrush(double rx, double ry, double radius, Color color, double peakOpacity)
    {
        return new RadialGradientBrush
        {
            Center = new RelativePoint(rx, ry, RelativeUnit.Relative),
            GradientOrigin = new RelativePoint(rx, ry, RelativeUnit.Relative),
            RadiusX = new RelativeScalar(radius, RelativeUnit.Relative),
            RadiusY = new RelativeScalar(radius, RelativeUnit.Relative),
            GradientStops =
            {
                new GradientStop(Color.FromArgb((byte)(peakOpacity * 255), color.R, color.G, color.B), 0.0),
                new GradientStop(Color.FromArgb((byte)(peakOpacity * 145), color.R, color.G, color.B), 0.45),
                new GradientStop(Color.FromArgb(0, color.R, color.G, color.B), 1.0),
            },
        }.ToImmutable();
    }

    private static IBrush CreateFoldBrush(Color c)
        => CreateLinearBrush(0, 0, 1, 0.8, (BlendColors(c, Colors.White, 0.18), 0.0), (c, 0.55), (BlendColors(c, Colors.Black, 0.22), 1.0));

    private static Color BlendColors(Color a, Color b, double t)
    {
        t = Math.Clamp(t, 0.0, 1.0);
        return Color.FromArgb(
            (byte)(a.A + (b.A - a.A) * t),
            (byte)(a.R + (b.R - a.R) * t),
            (byte)(a.G + (b.G - a.G) * t),
            (byte)(a.B + (b.B - a.B) * t));
    }
}
