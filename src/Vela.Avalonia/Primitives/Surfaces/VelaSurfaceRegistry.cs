using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Vela.Avalonia.Controls;
using Vela.Avalonia.Tokens;

namespace Vela.Avalonia.Primitives;

/// <summary>
/// Global registry for optional optical surface providers (e.g. <c>Vela.Avalonia.Glass</c>).
/// When no provider is registered for a requested material, gracefully degrades to Avalonia's
/// native Frosted <see cref="Visual.BackdropEffect"/> or an opaque surface.
/// </summary>
public static class VelaSurfaceRegistry
{
    private static readonly object Gate = new();
    private static readonly List<IVelaSurfaceProvider> Providers = new();

    public static bool HasProvider
    {
        get
        {
            lock (Gate)
                return Providers.Count > 0;
        }
    }

    public static void Register(IVelaSurfaceProvider provider)
    {
        ArgumentNullException.ThrowIfNull(provider);
        lock (Gate)
        {
            if (!Providers.Contains(provider))
                Providers.Add(provider);
        }
    }

    public static void Unregister(IVelaSurfaceProvider provider)
    {
        lock (Gate)
            Providers.Remove(provider);
    }

    public static void Clear()
    {
        lock (Gate)
            Providers.Clear();
    }

    public static bool TryCreateSurface(VelaSurfaceRequest request, Control? content, out Control? surface)
    {
        IVelaSurfaceProvider[] snapshot;
        lock (Gate)
            snapshot = Providers.Count == 0 ? [] : Providers.ToArray();

        for (var i = snapshot.Length - 1; i >= 0; i--)
        {
            var provider = snapshot[i];
            if (provider.CanCreateSurface(request.Material))
            {
                var created = provider.CreateSurface(request, content);
                if (created is not null)
                {
                    surface = created;
                    return true;
                }
            }
        }

        surface = null;
        return false;
    }

    /// <summary>
    /// Creates the requested optical surface via a registered provider, or falls back to a native
    /// frosted/solid <see cref="Border"/> when <c>Vela.Avalonia.Glass</c> is not loaded.
    /// </summary>
    public static Control CreateSurfaceOrFallback(VelaSurfaceRequest request, Control? content)
    {
        if (TryCreateSurface(request, content, out var surface) && surface is not null)
            return surface;

        return CreateFallbackSurface(request, content);
    }

    public static Control? CreateLens(VelaLensRequest request)
    {
        IVelaSurfaceProvider[] snapshot;
        lock (Gate)
            snapshot = Providers.Count == 0 ? [] : Providers.ToArray();

        for (var i = snapshot.Length - 1; i >= 0; i--)
        {
            var lens = snapshot[i].CreateLens(request);
            if (lens is not null)
                return lens;
        }

        return null;
    }

    public static Control? CreateShaderBackground(VelaShaderBackgroundRequest request)
    {
        IVelaSurfaceProvider[] snapshot;
        lock (Gate)
            snapshot = Providers.Count == 0 ? [] : Providers.ToArray();

        for (var i = snapshot.Length - 1; i >= 0; i--)
        {
            var bg = snapshot[i].CreateShaderBackground(request);
            if (bg is not null)
                return bg;
        }

        return null;
    }

    public static Control? CreateProgressiveBlur(VelaProgressiveBlurRequest request)
    {
        IVelaSurfaceProvider[] snapshot;
        lock (Gate)
            snapshot = Providers.Count == 0 ? [] : Providers.ToArray();

        for (var i = snapshot.Length - 1; i >= 0; i--)
        {
            var blur = snapshot[i].CreateProgressiveBlur(request);
            if (blur is not null)
                return blur;
        }

        return null;
    }

    private static Control CreateFallbackSurface(VelaSurfaceRequest request, Control? content)
    {
        var border = new Border
        {
            CornerRadius = request.CornerRadius,
            Padding = request.Padding,
            BorderThickness = new Thickness(1),
            ClipToBounds = true,
            Child = content,
            [!Border.BorderBrushProperty] = VelaResourceBinding.Create("VelaBorderBrush"),
        };

        if (request.MinWidth.HasValue)
            border.MinWidth = request.MinWidth.Value;
        if (request.MaxWidth.HasValue)
            border.MaxWidth = request.MaxWidth.Value;

        if (request.Material is VelaSurfaceMaterial.Frosted or VelaSurfaceMaterial.LiquidGlass or VelaSurfaceMaterial.GlassCard)
        {
            border[!Border.BackgroundProperty] = VelaResourceBinding.Create("VelaLiquidGlassTintBrush");
            VelaBackdropCacheHelper.ApplyBlur(border, enabled: true, radius: Math.Clamp(request.BlurRadius, 8.0, 24.0));
        }
        else
        {
            border[!Border.BackgroundProperty] = VelaResourceBinding.Create("VelaSurfaceRaisedBrush");
        }

        var shadowHost = new Border
        {
            CornerRadius = request.CornerRadius,
            Background = Brushes.Transparent,
            BorderThickness = new Thickness(0),
            ClipToBounds = false,
            Child = border,
        };
        if (!string.IsNullOrEmpty(request.ShadowResourceKey))
            shadowHost[!Border.BoxShadowProperty] = VelaResourceBinding.Create(request.ShadowResourceKey);

        return shadowHost;
    }
}
