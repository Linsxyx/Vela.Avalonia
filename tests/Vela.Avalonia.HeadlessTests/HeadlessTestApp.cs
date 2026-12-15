using Avalonia;
using Avalonia.Headless;
using Avalonia.Styling;
using Vela.Avalonia.Data;
using Vela.Avalonia.Gallery.Showcase;
using Vela.Avalonia.Glass;
using Vela.Avalonia.Mobile;
using Vela.Avalonia.Tokens;

[assembly: AvaloniaTestApplication(typeof(Vela.Avalonia.HeadlessTests.HeadlessTestAppBuilder))]

namespace Vela.Avalonia.HeadlessTests;

public sealed class HeadlessTestApp : Application
{
    public VelaTheme Theme { get; } = new();

    public override void Initialize()
    {
        RequestedThemeVariant = ThemeVariant.Light;
        Theme.Accent = VelaAccent.Violet;
        Styles.Add(Theme);
        Styles.Add(new VelaDataTheme());
        Styles.Add(new VelaGlassTheme());
        Styles.Add(new VelaMobileTheme());
        Styles.Add(new ShowcaseThemes());
    }
}

public sealed class HeadlessTestAppBuilder
{
    public static AppBuilder BuildAvaloniaApp() => AppBuilder
        .Configure<HeadlessTestApp>()
        .UseSkia()
        .UseHeadless(new AvaloniaHeadlessPlatformOptions
        {
            UseHeadlessDrawing = false,
        });
}
