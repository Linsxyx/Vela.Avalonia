using System.Windows.Input;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Vela.Avalonia.Controls;
using Vela.Avalonia.Motion;
using Xunit;

namespace Vela.Avalonia.HeadlessTests;

public class VelaCommandPaletteHeadlessTests
{
    private sealed class DelegateCommand(Action<object?> execute) : ICommand
    {
        public event EventHandler? CanExecuteChanged { add { } remove { } }
        public bool CanExecute(object? parameter) => true;
        public void Execute(object? parameter) => execute(parameter);
    }

    [AvaloniaFact]
    public void IsOpen_And_SearchText_SyncTwoWay_And_RetainTextWhenClearSearchOnOpenIsFalse()
    {
        var previousReducedMotion = VelaMotionOptions.ReducedMotion;
        VelaMotionOptions.ReducedMotion = true;
        try
        {
            var palette = new VelaCommandPalette
            {
                ClearSearchOnOpen = false,
                ShowClearButton = true,
                PanelWidth = 720,
                PanelMaxHeight = 560,
                Content = new TextBlock { Text = "Host" }
            };

            var window = new Window { Width = 900, Height = 700, Content = palette };
            window.Show();
            window.UpdateLayout();

            palette.SearchText = "周杰伦";
            palette.IsOpen = true;
            Dispatcher.UIThread.RunJobs();
            window.UpdateLayout();

            Assert.True(palette.IsPaletteOpen);
            var textBox = palette.GetVisualDescendants().OfType<TextBox>().FirstOrDefault();
            Assert.NotNull(textBox);
            Assert.Equal("周杰伦", textBox!.Text);

            textBox.Text = "晴天";
            Dispatcher.UIThread.RunJobs();
            Assert.Equal("晴天", palette.SearchText);

            palette.IsOpen = false;
            Dispatcher.UIThread.RunJobs();
            Assert.False(palette.IsPaletteOpen);

            palette.Open();
            Dispatcher.UIThread.RunJobs();
            Assert.True(palette.IsOpen);
            Assert.Equal("晴天", textBox.Text);

            window.Close();
        }
        finally
        {
            VelaMotionOptions.ReducedMotion = previousReducedMotion;
        }
    }

    [AvaloniaFact]
    public void CustomSlots_RenderHeaderAndResults_And_EnterInvokesSearchCommand()
    {
        var previousReducedMotion = VelaMotionOptions.ReducedMotion;
        VelaMotionOptions.ReducedMotion = true;
        try
        {
            string? submitted = null;
            var headerControl = new TextBlock { Text = "TabsHeader" };
            var resultsControl = new TextBlock { Text = "CustomResultsBody" };
            var footerControl = new TextBlock { Text = "FooterHint" };

            var palette = new VelaCommandPalette
            {
                ClearSearchOnOpen = false,
                HeaderContent = headerControl,
                ResultsContent = resultsControl,
                FooterContent = footerControl,
                SearchCommand = new DelegateCommand(p => submitted = p as string),
                Content = new TextBlock { Text = "Host" }
            };

            var window = new Window { Width = 900, Height = 700, Content = palette };
            window.Show();
            window.UpdateLayout();

            palette.SearchText = "稻香";
            palette.Open();
            Dispatcher.UIThread.RunJobs();
            window.UpdateLayout();

            Assert.True(headerControl.IsEffectivelyVisible);
            Assert.True(resultsControl.IsEffectivelyVisible);
            Assert.True(footerControl.IsEffectivelyVisible);

            window.KeyPressQwerty(PhysicalKey.Enter, RawInputModifiers.None);
            Dispatcher.UIThread.RunJobs();

            Assert.Equal("稻香", submitted);
            Assert.True(palette.IsOpen);

            window.Close();
        }
        finally
        {
            VelaMotionOptions.ReducedMotion = previousReducedMotion;
        }
    }

    [AvaloniaFact]
    public void CloseOnEscape_False_PreventsEscapeFromClosingPalette()
    {
        var previousReducedMotion = VelaMotionOptions.ReducedMotion;
        VelaMotionOptions.ReducedMotion = true;
        try
        {
            var palette = new VelaCommandPalette
            {
                CloseOnEscape = false,
                Content = new TextBlock { Text = "Host" }
            };

            var window = new Window { Width = 800, Height = 600, Content = palette };
            window.Show();
            window.UpdateLayout();

            palette.Open();
            Dispatcher.UIThread.RunJobs();
            Assert.True(palette.IsOpen);

            window.KeyPressQwerty(PhysicalKey.Escape, RawInputModifiers.None);
            Dispatcher.UIThread.RunJobs();
            Assert.True(palette.IsOpen);

            palette.CloseOnEscape = true;
            window.KeyPressQwerty(PhysicalKey.Escape, RawInputModifiers.None);
            Dispatcher.UIThread.RunJobs();
            Assert.False(palette.IsOpen);

            window.Close();
        }
        finally
        {
            VelaMotionOptions.ReducedMotion = previousReducedMotion;
        }
    }
}
