using Avalonia.Markup.Xaml;
using Avalonia.Styling;

namespace Vela.Avalonia.Gallery.Showcase;

public sealed class ShowcaseThemes : Styles
{
    public ShowcaseThemes(IServiceProvider? sp = null)
    {
        AvaloniaXamlLoader.Load(sp, this);
    }
}
