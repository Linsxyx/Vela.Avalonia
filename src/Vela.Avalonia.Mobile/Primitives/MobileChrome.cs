using System.Runtime.CompilerServices;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Interactivity;
using Vela.Avalonia.Controls;
using Vela.Avalonia.Primitives;
using Vela.Avalonia.Tokens;

namespace Vela.Avalonia.Mobile;

internal static class MobileChrome
{
    // Only the backdrop changes on a material switch. Hosted controls keep their
    // original logical and visual parents, even with an optional optical provider.
    public static void ApplySurface(Border? backdrop, VelaSurfaceMaterial material, CornerRadius radius = default)
    {
        if (backdrop is null)
            return;

        backdrop.CornerRadius = radius;
        backdrop.Child = material == VelaSurfaceMaterial.Solid
            ? new Border
            {
                CornerRadius = radius,
                [!Border.BackgroundProperty] = VelaResourceBinding.Create("VelaSurfaceRaisedBrush"),
            }
            : VelaSurfaceRegistry.CreateSurfaceOrFallback(new VelaSurfaceRequest
            {
                Material = material,
                CornerRadius = radius,
                ShadowResourceKey = "VelaShadowResting",
            }, null);
        // The registry's fallback normally looks up the optional Glass theme's tint.
        if (backdrop.Child is Border { Child: Border frost })
            frost[!Border.BackgroundProperty] = VelaResourceBinding.Create("VelaMobileFrostedTintBrush");
    }

    // Both optical providers are templated controls. The fallback has an outer
    // shadow host and an inner blur border. Keep them alive throughout a morph.
    public static void SetRadius(Border? backdrop, CornerRadius radius)
    {
        if (backdrop is null || backdrop.CornerRadius == radius)
            return;

        backdrop.CornerRadius = radius;
        switch (backdrop.Child)
        {
            case TemplatedControl surface:
                surface.CornerRadius = radius;
                break;
            case Border border:
                border.CornerRadius = radius;
                if (border.Child is Border inner)
                    inner.CornerRadius = radius;
                break;
        }
    }
}

/// <summary>
/// Routes a platform Back request once, with modal sheets ahead of the expanded
/// player and the page stack, regardless of visual tree attachment order.
/// </summary>
internal sealed class MobileBackHandler
{
    private static readonly ConditionalWeakTable<TopLevel, MobileBackHandler> Handlers = new();
    private readonly List<Control> _controls = new();

    private MobileBackHandler(TopLevel topLevel) => topLevel.BackRequested += OnBackRequested;

    public static void Register(Control control)
    {
        MobileBackHandler? handler = null;
        control.AttachedToVisualTree += (_, _) =>
        {
            if (TopLevel.GetTopLevel(control) is { } topLevel)
            {
                handler = Handlers.GetValue(topLevel, static top => new MobileBackHandler(top));
                handler._controls.Add(control);
            }
        };
        control.DetachedFromVisualTree += (_, _) =>
        {
            handler?._controls.Remove(control);
            handler = null;
        };
    }

    private void OnBackRequested(object? sender, RoutedEventArgs e)
    {
        if (e.Handled)
            return;

        VelaNavigationStack? stack = null;
        VelaExpandableSheet? player = null;
        for (var i = _controls.Count - 1; i >= 0; i--)
        {
            if (!_controls[i].IsEffectivelyVisible)
                continue;
            switch (_controls[i])
            {
                case VelaBottomSheetHost { IsSheetOpen: true } sheet:
                    e.Handled = true;
                    sheet.Close();
                    return;
                case VelaExpandableSheet { IsSheetVisible: true, IsExpanded: true } expanded:
                    player ??= expanded;
                    break;
                case VelaNavigationStack { CanGoBack: true } navigation:
                    stack ??= navigation;
                    break;
            }
        }

        if (player is not null)
        {
            e.Handled = true;
            player.Collapse();
        }
        else if (stack is not null)
        {
            e.Handled = true;
            stack.Pop();
        }
    }
}
