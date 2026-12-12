namespace Vela.Avalonia.Gallery.Showcase;

/// <summary>
/// Presentation layout mode for <see cref="VelaMorphCollection"/>.
/// Switching between modes morphs every card smoothly to its new geometry via compositor-only FLIP springs.
/// </summary>
public enum VelaCollectionLayoutMode
{
    Grid,
    Masonry,
    List,
    Carousel,
    Helix,
}

/// <summary>
/// Target spatial, 3D perspective, and presentation pose for a single card in <see cref="VelaMorphCollection"/>.
/// </summary>
public readonly record struct VelaMorphCardPose(
    double X,
    double Y,
    double Width,
    double Height,
    double ScaleX,
    double ScaleY,
    double RotateX,
    double RotateY,
    double RotateZ,
    double Opacity,
    int ZIndex,
    double ListBlend,
    double FooterBlend,
    double CornerRadius,
    bool IsInteractive);

/// <summary>
/// Computed layout snapshot for all cards in <see cref="VelaMorphCollection"/>.
/// </summary>
public readonly record struct VelaMorphLayoutResult(
    VelaMorphCardPose[] Poses,
    double ContentHeight,
    int ColumnCount);

/// <summary>
/// Pure, deterministic 5-mode layout geometry engine for <see cref="VelaMorphCollection"/>.
/// Computes Grid, Masonry, List, Carousel, and 3D Helix target poses without UI dependencies.
/// </summary>
public static class VelaMorphLayoutEngine
{
    public const double DefaultStagePadding = 18.0;

    /// <summary>
    /// Computes target poses for all items in the requested <paramref name="mode"/>.
    /// </summary>
    public static VelaMorphLayoutResult Compute(
        VelaCollectionLayoutMode mode,
        IReadOnlyList<double> aspectRatios,
        double stageWidth,
        double stageHeight,
        double focusOffset = 0.0,
        int hoveredIndex = -1)
    {
        var count = aspectRatios.Count;
        var width = SanitizeDimension(stageWidth, 960.0);
        var height = SanitizeDimension(stageHeight, 520.0);

        if (count == 0)
            return new VelaMorphLayoutResult([], height, 1);

        return mode switch
        {
            VelaCollectionLayoutMode.Grid => ComputeGrid(count, width, height, hoveredIndex),
            VelaCollectionLayoutMode.Masonry => ComputeMasonry(aspectRatios, width, height, hoveredIndex),
            VelaCollectionLayoutMode.List => ComputeList(count, width, height, hoveredIndex),
            VelaCollectionLayoutMode.Carousel => ComputeCarousel(count, width, height, focusOffset, hoveredIndex),
            VelaCollectionLayoutMode.Helix => ComputeHelix(count, width, height, focusOffset, hoveredIndex),
            _ => ComputeGrid(count, width, height, hoveredIndex),
        };
    }

    /// <summary>
    /// Returns the shortest signed circular delta from <paramref name="focusOffset"/> to <paramref name="index"/>.
    /// When <paramref name="count"/> is at least 5, wraps seamlessly across collection boundaries.
    /// </summary>
    public static double SignedCircularDelta(int index, double focusOffset, int count)
    {
        if (count <= 0)
            return 0.0;

        if (count < 5)
            return index - focusOffset;

        var raw = PositiveMod(index - focusOffset, count);
        if (raw > count * 0.5)
            raw -= count;
        return raw;
    }

    /// <summary>
    /// Positive modulo helper mapping any real number into <c>[0, modulus)</c>.
    /// </summary>
    public static double PositiveMod(double value, int modulus)
    {
        if (modulus <= 0)
            return 0.0;

        var rem = value % modulus;
        return rem < 0.0 ? rem + modulus : rem;
    }

    /// <summary>
    /// Normalizes a continuous focus index to the nearest valid item index <c>[0, count - 1]</c>.
    /// </summary>
    public static int NormalizeFocusIndex(double focusOffset, int count)
    {
        if (count <= 0)
            return 0;

        var rounded = (int)Math.Round(focusOffset);
        if (count < 5)
            return Math.Clamp(rounded, 0, count - 1);

        var mod = rounded % count;
        return mod < 0 ? mod + count : mod;
    }

    private static VelaMorphLayoutResult ComputeGrid(int count, double width, double height, int hoveredIndex)
    {
        var pad = DefaultStagePadding;
        var gap = width >= 700 ? 12.0 : 10.0;
        var cols = ResolveGridColumns(width);
        var usableW = Math.Max(120.0, width - pad * 2.0);
        var colW = (usableW - gap * (cols - 1)) / cols;
        var cardH = Math.Max(118.0, colW + 44.0);

        var poses = new VelaMorphCardPose[count];
        var rows = (int)Math.Ceiling((double)count / cols);

        for (var i = 0; i < count; i++)
        {
            var col = i % cols;
            var row = i / cols;
            var x = pad + col * (colW + gap);
            var y = pad + row * (cardH + gap);
            var isHovered = i == hoveredIndex;

            poses[i] = new VelaMorphCardPose(
                X: x,
                Y: isHovered ? y - 3.0 : y,
                Width: colW,
                Height: cardH,
                ScaleX: isHovered ? 1.015 : 1.0,
                ScaleY: isHovered ? 1.015 : 1.0,
                RotateX: 0.0,
                RotateY: 0.0,
                RotateZ: 0.0,
                Opacity: 1.0,
                ZIndex: isHovered ? 40 : 10,
                ListBlend: 0.0,
                FooterBlend: 1.0,
                CornerRadius: 14.0,
                IsInteractive: true);
        }

        var contentH = pad * 2.0 + rows * cardH + Math.Max(0, rows - 1) * gap;
        return new VelaMorphLayoutResult(poses, Math.Max(height, contentH), cols);
    }

    private static VelaMorphLayoutResult ComputeMasonry(
        IReadOnlyList<double> aspectRatios,
        double width,
        double height,
        int hoveredIndex)
    {
        var count = aspectRatios.Count;
        var pad = DefaultStagePadding;
        var gap = width >= 700 ? 12.0 : 10.0;
        var cols = ResolveGridColumns(width);
        var usableW = Math.Max(120.0, width - pad * 2.0);
        var colW = (usableW - gap * (cols - 1)) / cols;

        var colBottoms = new double[cols];
        for (var c = 0; c < cols; c++)
            colBottoms[c] = pad;

        var poses = new VelaMorphCardPose[count];

        for (var i = 0; i < count; i++)
        {
            var targetCol = 0;
            var minBottom = colBottoms[0];
            for (var c = 1; c < cols; c++)
            {
                if (colBottoms[c] < minBottom - 0.5)
                {
                    minBottom = colBottoms[c];
                    targetCol = c;
                }
            }

            var aspect = SanitizeAspectRatio(aspectRatios[i]);
            var cardH = Math.Clamp(colW / aspect, colW * 0.62, colW * 1.78);
            var x = pad + targetCol * (colW + gap);
            var y = colBottoms[targetCol];
            colBottoms[targetCol] = y + cardH + gap;

            var isHovered = i == hoveredIndex;

            poses[i] = new VelaMorphCardPose(
                X: x,
                Y: isHovered ? y - 2.5 : y,
                Width: colW,
                Height: cardH,
                ScaleX: isHovered ? 1.018 : 1.0,
                ScaleY: isHovered ? 1.018 : 1.0,
                RotateX: 0.0,
                RotateY: 0.0,
                RotateZ: 0.0,
                Opacity: 1.0,
                ZIndex: isHovered ? 45 : 10,
                ListBlend: 0.0,
                FooterBlend: 0.0,
                CornerRadius: 14.0,
                IsInteractive: true);
        }

        var maxBottom = pad;
        for (var c = 0; c < cols; c++)
            maxBottom = Math.Max(maxBottom, colBottoms[c]);

        var contentH = maxBottom - gap + pad;
        return new VelaMorphLayoutResult(poses, Math.Max(height, contentH), cols);
    }

    private static VelaMorphLayoutResult ComputeList(int count, double width, double height, int hoveredIndex)
    {
        var pad = DefaultStagePadding;
        var gapX = 14.0;
        var gapY = 9.0;
        var cols = width >= 840 ? 3 : width >= 540 ? 2 : 1;
        var rowsPerCol = (int)Math.Ceiling((double)count / cols);
        var usableW = Math.Max(200.0, width - pad * 2.0);
        var colW = (usableW - gapX * (cols - 1)) / cols;
        var rowH = 56.0;

        var poses = new VelaMorphCardPose[count];

        for (var i = 0; i < count; i++)
        {
            var col = i / rowsPerCol;
            var row = i % rowsPerCol;
            var x = pad + col * (colW + gapX);
            var y = pad + row * (rowH + gapY);
            var isHovered = i == hoveredIndex;

            poses[i] = new VelaMorphCardPose(
                X: x,
                Y: isHovered ? y - 1.5 : y,
                Width: colW,
                Height: rowH,
                ScaleX: 1.0,
                ScaleY: 1.0,
                RotateX: 0.0,
                RotateY: 0.0,
                RotateZ: 0.0,
                Opacity: 1.0,
                ZIndex: isHovered ? 35 : 10,
                ListBlend: 1.0,
                FooterBlend: 0.0,
                CornerRadius: 14.0,
                IsInteractive: true);
        }

        var contentH = pad * 2.0 + rowsPerCol * rowH + Math.Max(0, rowsPerCol - 1) * gapY;
        return new VelaMorphLayoutResult(poses, Math.Max(height, contentH), cols);
    }

    private static VelaMorphLayoutResult ComputeCarousel(
        int count,
        double width,
        double height,
        double focusOffset,
        int hoveredIndex)
    {
        var cardW = Math.Clamp(Math.Min(width * 0.285, height * 0.64), 220.0, 324.0);
        var cardH = Math.Min(height - 76.0, cardW * 1.24);
        var cx = width * 0.5;
        var cy = height * 0.5 - 4.0;
        var stepX = cardW * 0.96;

        var poses = new VelaMorphCardPose[count];

        for (var i = 0; i < count; i++)
        {
            var delta = SignedCircularDelta(i, focusOffset, count);
            var absD = Math.Abs(delta);
            var sign = Math.Sign(delta);

            var compress = absD > 0.5 ? Math.Pow(absD - 0.5, 1.28) * 12.0 : 0.0;
            var xCenter = cx + delta * stepX - sign * compress;
            var scale = Math.Max(0.76, 1.0 - Math.Min(absD, 3.0) * 0.072);

            var isHovered = i == hoveredIndex && absD < 2.2;
            if (isHovered)
                scale += 0.014;

            // Coverflow perspective angle: outer edges recede gently (concave gallery arc)
            var rotateY = Math.Clamp(delta * 14.5, -34.0, 34.0);
            var yLift = isHovered ? -4.0 : Math.Min(absD, 2.5) * 3.0;

            double opacity;
            if (absD <= 1.8)
                opacity = 1.0;
            else if (absD <= 3.0)
                opacity = Math.Clamp(1.0 - (absD - 1.8) * 0.84, 0.0, 1.0);
            else
                opacity = 0.0;

            poses[i] = new VelaMorphCardPose(
                X: xCenter - cardW * 0.5,
                Y: cy - cardH * 0.5 + yLift,
                Width: cardW,
                Height: cardH,
                ScaleX: scale,
                ScaleY: scale,
                RotateX: 0.0,
                RotateY: rotateY,
                RotateZ: 0.0,
                Opacity: opacity,
                ZIndex: 100 - (int)Math.Round(absD * 14.0),
                ListBlend: 0.0,
                FooterBlend: 1.0,
                CornerRadius: 18.0,
                IsInteractive: absD <= 2.35);
        }

        return new VelaMorphLayoutResult(poses, height, 1);
    }

    private static VelaMorphLayoutResult ComputeHelix(
        int count,
        double width,
        double height,
        double focusOffset,
        int hoveredIndex)
    {
        var cardW = Math.Clamp(Math.Min(width * 0.17, height * 0.34), 124.0, 178.0);
        var cardH = cardW * 1.24;
        var cx = width * 0.5;
        var cy = height * 0.5;

        var radiusX = Math.Clamp(width * 0.34, 180.0, 350.0);
        var angleStep = 0.44;
        var pitchY = Math.Clamp(height * 0.064, 22.0, 38.0);
        var maxVerticalSpan = height * 0.58;

        var poses = new VelaMorphCardPose[count];

        for (var i = 0; i < count; i++)
        {
            var delta = SignedCircularDelta(i, focusOffset, count);
            var theta = delta * angleStep;
            var sinT = Math.Sin(theta);
            var cosT = Math.Cos(theta);

            var perspDepth = 0.82 + 0.18 * cosT;
            var xCenter = cx + sinT * radiusX * perspDepth;
            var yOffset = delta * pitchY * (0.86 + 0.14 * cosT);
            var yCenter = cy + yOffset;

            var scale = Math.Clamp(0.60 + (cosT + 1.0) * 0.24, 0.56, 1.08);
            var isHovered = i == hoveredIndex && cosT > 0.15;
            if (isHovered)
                scale += 0.04;

            var rotateY = Math.Clamp(-sinT * 56.0, -62.0, 62.0);
            var rotateX = Math.Clamp(-delta * 1.25, -10.0, 10.0);
            var rotateZ = cosT * 2.2;

            var depthOpacity = cosT >= 0.0
                ? 0.72 + cosT * 0.28
                : Math.Clamp(0.24 + (cosT + 1.0) * 0.42, 0.18, 0.66);

            var verticalDist = Math.Abs(yOffset);
            var verticalFade = verticalDist <= maxVerticalSpan * 0.72
                ? 1.0
                : Math.Clamp(1.0 - (verticalDist - maxVerticalSpan * 0.72) / (maxVerticalSpan * 0.48), 0.0, 1.0);

            var opacity = depthOpacity * verticalFade;
            var zIndex = 55 + (int)Math.Round(cosT * 45.0) - (int)Math.Round(Math.Abs(delta) * 0.4);

            poses[i] = new VelaMorphCardPose(
                X: xCenter - cardW * 0.5,
                Y: yCenter - cardH * 0.5,
                Width: cardW,
                Height: cardH,
                ScaleX: scale,
                ScaleY: scale,
                RotateX: rotateX,
                RotateY: rotateY,
                RotateZ: rotateZ,
                Opacity: opacity,
                ZIndex: Math.Max(1, zIndex),
                ListBlend: 0.0,
                FooterBlend: 1.0,
                CornerRadius: 15.0,
                IsInteractive: opacity > 0.35 && cosT > -0.15);
        }

        return new VelaMorphLayoutResult(poses, height, 1);
    }

    private static int ResolveGridColumns(double width)
    {
        if (width >= 920.0) return 8;
        if (width >= 680.0) return 6;
        if (width >= 460.0) return 4;
        return 2;
    }

    private static double SanitizeDimension(double value, double fallback)
        => double.IsNaN(value) || double.IsInfinity(value) || value <= 1.0 ? fallback : value;

    private static double SanitizeAspectRatio(double aspect)
        => double.IsNaN(aspect) || double.IsInfinity(aspect) || aspect <= 0.05 ? 1.0 : aspect;
}
