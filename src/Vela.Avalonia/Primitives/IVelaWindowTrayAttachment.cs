using Avalonia.Controls;
using Avalonia.LogicalTree;

namespace Vela.Avalonia.Primitives;

/// <summary>
/// Minimal contract implemented by desktop tray icon components (such as <c>VelaTrayIcon</c> in
/// <c>Vela.Avalonia.Desktop</c>) so <see cref="Controls.VelaWindow"/> can host a tray icon without
/// taking a compile-time dependency on platform interop or Skia assemblies.
/// </summary>
public interface IVelaWindowTrayAttachment : ILogical
{
    Window? TargetWindow { get; }

    void AttachToWindow(Window window);

    void DetachFromWindow();

    void Detach();

    void RequestRealClose();
}
