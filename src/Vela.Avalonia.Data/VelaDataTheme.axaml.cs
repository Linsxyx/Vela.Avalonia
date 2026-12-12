using Avalonia.Markup.Xaml;
using Avalonia.Styling;

namespace Vela.Avalonia.Data;

/// <summary>
/// Theme entry point for <c>Vela.Avalonia.Data</c> (DataGrid, TreeView, TreeTable, DragList).
/// Add <c>&lt;velaData:VelaDataTheme /&gt;</c> after <c>&lt;vela:VelaTheme /&gt;</c> in <c>Application.Styles</c>.
/// </summary>
public class VelaDataTheme : Styles
{
    public VelaDataTheme(IServiceProvider? sp = null)
    {
        AvaloniaXamlLoader.Load(sp, this);
    }
}
