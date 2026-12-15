using Avalonia.Markup.Xaml;
using Avalonia.Styling;

namespace Vela.Avalonia.Mobile;

/// <summary>
/// Theme entry point for <c>Vela.Avalonia.Mobile</c>.
/// Add <c>&lt;velaMobile:VelaMobileTheme /&gt;</c> after <c>&lt;vela:VelaTheme /&gt;</c> in <c>Application.Styles</c>.
/// </summary>
public class VelaMobileTheme : Styles
{
    public VelaMobileTheme(IServiceProvider? sp = null)
    {
        AvaloniaXamlLoader.Load(sp, this);
    }
}
