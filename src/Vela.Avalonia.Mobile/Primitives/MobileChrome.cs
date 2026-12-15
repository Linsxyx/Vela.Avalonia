using System.Runtime.CompilerServices;
using Avalonia;
using Avalonia.Controls;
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
