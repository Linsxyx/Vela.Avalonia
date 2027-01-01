using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Styling;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Vela.Avalonia.Controls;
using Vela.Avalonia.Motion;
using Vela.Avalonia.Primitives;
using Xunit;

namespace Vela.Avalonia.HeadlessTests;

public class VelaImePreeditHeadlessTests
{
    [AvaloniaFact]
    public void TextBox_Watermark_HidesDuringPreeditAndRestoresWhenCancelled()
    {
        var textBox = new TextBox
        {
            PlaceholderText = "请输入内容...",
            Width = 260,
        };
        var window = new Window { Width = 400, Height = 200, Content = textBox };
        try
        {
            window.Show();
            window.UpdateLayout();

            var watermark = FindWatermark(textBox);
            var presenter = FindTextPresenter(textBox);
            Assert.NotNull(watermark);
            Assert.NotNull(presenter);

            Assert.True(watermark!.IsVisible);
            Assert.False(VelaImeHelper.IsComposing(textBox));

            // Uncommitted Chinese Pinyin preedit while Text is still empty
            presenter!.PreeditText = "nihao";
            Dispatcher.UIThread.RunJobs();
            window.UpdateLayout();

            Assert.False(watermark.IsVisible);
            Assert.True(VelaImeHelper.IsComposing(textBox));

            // Cancel composition without committing text
            presenter.PreeditText = null;
            Dispatcher.UIThread.RunJobs();
            window.UpdateLayout();

            Assert.True(watermark.IsVisible);
            Assert.False(VelaImeHelper.IsComposing(textBox));

            // Commit text
            textBox.Text = "你好";
            Dispatcher.UIThread.RunJobs();
            window.UpdateLayout();

            Assert.False(watermark.IsVisible);
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void VelaBareTextBoxTheme_Watermark_HidesDuringPreeditAndRestoresWhenCancelled()
    {
        var textBox = new TextBox
        {
            PlaceholderText = "搜索...",
            Width = 240,
        };
        var window = new Window { Width = 400, Height = 200, Content = textBox };
        try
        {
            Assert.True(window.TryFindResource("VelaBareTextBoxTheme", window.ActualThemeVariant, out var res));
            textBox.Theme = Assert.IsType<ControlTheme>(res);

            window.Show();
            window.UpdateLayout();

            var watermark = FindWatermark(textBox);
            var presenter = FindTextPresenter(textBox);
            Assert.NotNull(watermark);
            Assert.NotNull(presenter);

            Assert.True(watermark!.IsVisible);

            presenter!.PreeditText = "sousuo";
            Dispatcher.UIThread.RunJobs();
            window.UpdateLayout();

            Assert.False(watermark.IsVisible);

            presenter.PreeditText = string.Empty;
            Dispatcher.UIThread.RunJobs();
            window.UpdateLayout();

            Assert.True(watermark.IsVisible);
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void VelaTagInput_DoesNotDeleteTagOrCommit_WhilePreeditActive()
    {
        var previousReducedMotion = VelaMotionOptions.ReducedMotion;
        VelaMotionOptions.ReducedMotion = true;
        var tagInput = new VelaTagInput { Width = 360 };
        tagInput.Tags.Add("Avalonia");
        var window = new Window { Width = 500, Height = 240, Content = tagInput };
        try
        {
            window.Show();
            window.UpdateLayout();

            var entryBox = tagInput.GetVisualDescendants().OfType<TextBox>().Single();
            var presenter = FindTextPresenter(entryBox);
            Assert.NotNull(presenter);

            entryBox.Focus();
            Dispatcher.UIThread.RunJobs();

            // Simulate active Chinese Pinyin composition on an empty Text
            presenter!.PreeditText = "biaoqian";
            Dispatcher.UIThread.RunJobs();

            var backDuringPreedit = new KeyEventArgs
            {
                RoutedEvent = InputElement.KeyDownEvent,
                Key = Key.Back,
                Source = entryBox,
            };
            entryBox.RaiseEvent(backDuringPreedit);

            var enterDuringPreedit = new KeyEventArgs
            {
                RoutedEvent = InputElement.KeyDownEvent,
                Key = Key.Enter,
                Source = entryBox,
            };
            entryBox.RaiseEvent(enterDuringPreedit);

            var commaDuringPreedit = new KeyEventArgs
            {
                RoutedEvent = InputElement.KeyDownEvent,
                Key = Key.OemComma,
                Source = entryBox,
            };
            entryBox.RaiseEvent(commaDuringPreedit);

            Assert.Single(tagInput.Tags);
            Assert.Equal("Avalonia", tagInput.Tags[0]);
            Assert.False(backDuringPreedit.Handled);
            Assert.False(enterDuringPreedit.Handled);
            Assert.False(commaDuringPreedit.Handled);

            // Normal Backspace when text is non-empty should not delete tags
            entryBox.Text = "abc";
            var backWithText = new KeyEventArgs
            {
                RoutedEvent = InputElement.KeyDownEvent,
                Key = Key.Back,
                Source = entryBox,
            };
            entryBox.RaiseEvent(backWithText);
            Assert.Single(tagInput.Tags);

            // End composition: Backspace on empty input should now remove last tag
            entryBox.Text = string.Empty;
            presenter.PreeditText = null;
            Dispatcher.UIThread.RunJobs();

            var backAfterPreedit = new KeyEventArgs
            {
                RoutedEvent = InputElement.KeyDownEvent,
                Key = Key.Back,
                Source = entryBox,
            };
            entryBox.RaiseEvent(backAfterPreedit);

            Assert.Empty(tagInput.Tags);
            Assert.True(backAfterPreedit.Handled);

            // Normal commit after preedit ends
            entryBox.Text = "标签";
            var enterAfterPreedit = new KeyEventArgs
            {
                RoutedEvent = InputElement.KeyDownEvent,
                Key = Key.Enter,
                Source = entryBox,
            };
            entryBox.RaiseEvent(enterAfterPreedit);

            Assert.Single(tagInput.Tags);
            Assert.Equal("标签", tagInput.Tags[0]);
            Assert.True(enterAfterPreedit.Handled);
        }
        finally
        {
            window.Close();
            VelaMotionOptions.ReducedMotion = previousReducedMotion;
        }
    }

    [AvaloniaFact]
    public void VelaComboBox_DoesNotNavigateCommitOrClose_WhilePreeditActive()
    {
        var previousReducedMotion = VelaMotionOptions.ReducedMotion;
        VelaMotionOptions.ReducedMotion = true;
        var combo = new VelaComboBox
        {
            Width = 260,
            ItemsSource = new[] { "北京", "上海", "广州" },
        };
        var window = new Window { Width = 500, Height = 360, Content = combo };
        try
        {
            window.Show();
            window.UpdateLayout();

            var searchBox = combo.GetVisualDescendants().OfType<TextBox>().Single();
            var presenter = FindTextPresenter(searchBox);
            Assert.NotNull(presenter);

            searchBox.Focus();
            combo.IsDropDownOpen = true;
            Dispatcher.UIThread.RunJobs();
            window.UpdateLayout();

            presenter!.PreeditText = "beijing";
            Dispatcher.UIThread.RunJobs();

            var downKey = new KeyEventArgs { RoutedEvent = InputElement.KeyDownEvent, Key = Key.Down, Source = searchBox };
            var enterKey = new KeyEventArgs { RoutedEvent = InputElement.KeyDownEvent, Key = Key.Enter, Source = searchBox };
            var escKey = new KeyEventArgs { RoutedEvent = InputElement.KeyDownEvent, Key = Key.Escape, Source = searchBox };

            searchBox.RaiseEvent(downKey);
            searchBox.RaiseEvent(enterKey);
            searchBox.RaiseEvent(escKey);

            Assert.True(combo.IsDropDownOpen);
            Assert.Null(combo.SelectedItem);
            Assert.False(downKey.Handled);
            Assert.False(enterKey.Handled);
            Assert.False(escKey.Handled);

            // End preedit: Escape now closes the dropdown
            presenter.PreeditText = null;
            Dispatcher.UIThread.RunJobs();

            var escAfterPreedit = new KeyEventArgs { RoutedEvent = InputElement.KeyDownEvent, Key = Key.Escape, Source = searchBox };
            searchBox.RaiseEvent(escAfterPreedit);

            Assert.False(combo.IsDropDownOpen);
            Assert.True(escAfterPreedit.Handled);
        }
        finally
        {
            window.Close();
            VelaMotionOptions.ReducedMotion = previousReducedMotion;
        }
    }

    [AvaloniaFact]
    public void VelaCommandPalette_DoesNotExecuteOrCloseOnEscape_WhilePreeditActive()
    {
        var previousReducedMotion = VelaMotionOptions.ReducedMotion;
        VelaMotionOptions.ReducedMotion = true;
        var executed = false;
        var palette = new VelaCommandPalette
        {
            ClearSearchOnOpen = false,
            CloseOnEscape = true,
            Content = new TextBlock { Text = "Host" },
        };
        palette.Commands.Add(new VelaCommandItem
        {
            Title = "打开设置",
            Execute = () => executed = true,
        });

        var window = new Window { Width = 900, Height = 700, Content = palette };
        try
        {
            window.Show();
            window.UpdateLayout();

            palette.Open();
            Dispatcher.UIThread.RunJobs();
            window.UpdateLayout();

            var searchBox = palette.GetVisualDescendants().OfType<TextBox>().Single();
            var presenter = FindTextPresenter(searchBox);
            Assert.NotNull(presenter);

            searchBox.Focus();
            Dispatcher.UIThread.RunJobs();

            presenter!.PreeditText = "shezhi";
            Dispatcher.UIThread.RunJobs();

            // Tunnel Escape + Bubble Enter must yield while composing
            window.KeyPressQwerty(PhysicalKey.Escape, RawInputModifiers.None);
            window.KeyPressQwerty(PhysicalKey.Enter, RawInputModifiers.None);
            Dispatcher.UIThread.RunJobs();

            Assert.True(palette.IsPaletteOpen);
            Assert.False(executed);

            // End preedit: Escape should now close the palette
            presenter.PreeditText = null;
            Dispatcher.UIThread.RunJobs();

            window.KeyPressQwerty(PhysicalKey.Escape, RawInputModifiers.None);
            Dispatcher.UIThread.RunJobs();

            Assert.False(palette.IsPaletteOpen);
        }
        finally
        {
            window.Close();
            VelaMotionOptions.ReducedMotion = previousReducedMotion;
        }
    }

    [AvaloniaFact]
    public void VelaDockBar_ScrubInput_And_ColorPicker_YieldKeyDown_WhilePreeditActive()
    {
        var previousReducedMotion = VelaMotionOptions.ReducedMotion;
        VelaMotionOptions.ReducedMotion = true;

        var submittedCount = 0;
        var dockBar = new VelaDockBar
        {
            ShowSearch = true,
            SearchMode = VelaDockSearchMode.InlineExpand,
            IsSearchExpanded = true,
        };
        dockBar.Items.Add(new VelaDockItem { Header = "首页" });
        dockBar.SearchSubmitted += (_, _) => submittedCount++;

        var scrub = new VelaScrubInput
        {
            Width = 180,
            Minimum = 0,
            Maximum = 100,
            Step = 5,
            Value = 20,
        };

        var colorPicker = new VelaColorPicker
        {
            IsInline = true,
            SelectedColor = Color.FromRgb(47, 107, 255),
        };

        var panel = new StackPanel
        {
            Spacing = 12,
            Children = { dockBar, scrub, colorPicker },
        };
        var window = new Window { Width = 720, Height = 760, Content = panel };
        try
        {
            window.Show();
            Dispatcher.UIThread.RunJobs();
            window.UpdateLayout();

            // 1. VelaDockBar search box
            var dockSearchBox = dockBar.GetVisualDescendants().OfType<TextBox>().Single();
            var dockPresenter = FindTextPresenter(dockSearchBox);
            Assert.NotNull(dockPresenter);

            dockSearchBox.Focus();
            Dispatcher.UIThread.RunJobs();

            dockPresenter!.PreeditText = "gequ";
            Dispatcher.UIThread.RunJobs();

            var dockEsc = new KeyEventArgs { RoutedEvent = InputElement.KeyDownEvent, Key = Key.Escape, Source = dockSearchBox };
            var dockEnter = new KeyEventArgs { RoutedEvent = InputElement.KeyDownEvent, Key = Key.Enter, Source = dockSearchBox };
            dockSearchBox.RaiseEvent(dockEsc);
            dockSearchBox.RaiseEvent(dockEnter);

            Assert.True(dockBar.IsSearchExpanded);
            Assert.Equal(0, submittedCount);
            Assert.False(dockEsc.Handled);
            Assert.False(dockEnter.Handled);

            dockPresenter.PreeditText = null;
            var dockEscAfter = new KeyEventArgs { RoutedEvent = InputElement.KeyDownEvent, Key = Key.Escape, Source = dockSearchBox };
            dockSearchBox.RaiseEvent(dockEscAfter);
            Assert.False(dockBar.IsSearchExpanded);
            Assert.True(dockEscAfter.Handled);

            // 2. VelaScrubInput
            var scrubBox = scrub.GetVisualDescendants().OfType<TextBox>().Single();
            var scrubPresenter = FindTextPresenter(scrubBox);
            Assert.NotNull(scrubPresenter);

            scrubBox.Text = "999";
            scrubPresenter!.PreeditText = "er";
            Dispatcher.UIThread.RunJobs();

            // Key.Up during preedit must yield to TextBox/IME instead of stepping Value
            var scrubUp = new KeyEventArgs { RoutedEvent = InputElement.KeyDownEvent, Key = Key.Up, Source = scrubBox };
            scrubBox.RaiseEvent(scrubUp);
            Assert.Equal(20, scrub.Value);

            // Re-establish preedit (synthetic Key.Up without OS IME falls into TextBox caret move which resets PreeditText)
            scrubPresenter.PreeditText = "er";
            Dispatcher.UIThread.RunJobs();

            var scrubEnter = new KeyEventArgs { RoutedEvent = InputElement.KeyDownEvent, Key = Key.Enter, Source = scrubBox };
            scrubBox.RaiseEvent(scrubEnter);
            Assert.Equal(20, scrub.Value);
            Assert.False(scrubEnter.Handled);

            // After preedit ends, Up steps by Step and Enter commits parsed value
            scrubPresenter.PreeditText = null;
            var scrubUpAfter = new KeyEventArgs { RoutedEvent = InputElement.KeyDownEvent, Key = Key.Up, Source = scrubBox };
            scrubBox.RaiseEvent(scrubUpAfter);
            Assert.Equal(25, scrub.Value);
            Assert.True(scrubUpAfter.Handled);

            scrubBox.Text = "999";
            var scrubEnterAfter = new KeyEventArgs { RoutedEvent = InputElement.KeyDownEvent, Key = Key.Enter, Source = scrubBox };
            scrubBox.RaiseEvent(scrubEnterAfter);
            Assert.Equal(100, scrub.Value);
            Assert.True(scrubEnterAfter.Handled);

            // 3. VelaColorPicker inline value input
            var colorBox = colorPicker.GetVisualDescendants().OfType<TextBox>().Single();
            var colorPresenter = FindTextPresenter(colorBox);
            Assert.NotNull(colorPresenter);

            colorBox.Text = "not-a-color";
            colorPresenter!.PreeditText = "hong";
            Dispatcher.UIThread.RunJobs();

            var colorEnter = new KeyEventArgs { RoutedEvent = InputElement.KeyDownEvent, Key = Key.Enter, Source = colorBox };
            colorBox.RaiseEvent(colorEnter);

            Assert.False(colorEnter.Handled);
            Assert.Equal("not-a-color", colorBox.Text);

            colorPresenter.PreeditText = null;
            var colorEnterAfter = new KeyEventArgs { RoutedEvent = InputElement.KeyDownEvent, Key = Key.Enter, Source = colorBox };
            colorBox.RaiseEvent(colorEnterAfter);

            Assert.True(colorEnterAfter.Handled);
            Assert.Equal("#2F6BFF", colorBox.Text);
        }
        finally
        {
            window.Close();
            VelaMotionOptions.ReducedMotion = previousReducedMotion;
        }
    }

    [AvaloniaFact]
    public void VelaDialogHost_And_VelaDrawerHost_DoNotCloseOnEscape_WhileChildTextBoxPreeditActive()
    {
        var previousReducedMotion = VelaMotionOptions.ReducedMotion;
        VelaMotionOptions.ReducedMotion = true;
        try
        {
            // DialogHost
            var dialogHost = new VelaDialogHost { Content = new TextBlock { Text = "Base" } };
            var dialogWindow = new Window { Width = 640, Height = 480, Content = dialogHost };
            try
            {
                dialogWindow.Show();
                dialogWindow.UpdateLayout();

                var dialogInput = new TextBox { PlaceholderText = "输入名称" };
                _ = dialogHost.ShowAsync<bool>(dialogInput, new VelaDialogOptions { Title = "新建" });
                Dispatcher.UIThread.RunJobs();
                dialogWindow.UpdateLayout();

                Assert.True(dialogHost.IsDialogOpen);
                dialogInput.Focus();
                Dispatcher.UIThread.RunJobs();

                var dialogPresenter = FindTextPresenter(dialogInput);
                Assert.NotNull(dialogPresenter);
                dialogPresenter!.PreeditText = "xinjian";
                Dispatcher.UIThread.RunJobs();

                dialogWindow.KeyPressQwerty(PhysicalKey.Escape, RawInputModifiers.None);
                Dispatcher.UIThread.RunJobs();
                Assert.True(dialogHost.IsDialogOpen);

                dialogPresenter.PreeditText = null;
                Dispatcher.UIThread.RunJobs();

                dialogWindow.KeyPressQwerty(PhysicalKey.Escape, RawInputModifiers.None);
                Dispatcher.UIThread.RunJobs();
                Assert.False(dialogHost.IsDialogOpen);
            }
            finally
            {
                dialogWindow.Close();
            }

            // DrawerHost
            var drawerHost = new VelaDrawerHost { Content = new TextBlock { Text = "Base" } };
            var drawerWindow = new Window { Width = 640, Height = 480, Content = drawerHost };
            try
            {
                drawerWindow.Show();
                drawerWindow.UpdateLayout();

                var drawerInput = new TextBox { PlaceholderText = "搜索歌单" };
                _ = drawerHost.ShowAsync(drawerInput, new VelaDrawerOptions { Title = "抽屉" });
                Dispatcher.UIThread.RunJobs();
                drawerWindow.UpdateLayout();

                Assert.True(drawerHost.IsDrawerOpen);
                drawerInput.Focus();
                Dispatcher.UIThread.RunJobs();

                var drawerPresenter = FindTextPresenter(drawerInput);
                Assert.NotNull(drawerPresenter);
                drawerPresenter!.PreeditText = "gedan";
                Dispatcher.UIThread.RunJobs();

                drawerWindow.KeyPressQwerty(PhysicalKey.Escape, RawInputModifiers.None);
                Dispatcher.UIThread.RunJobs();
                Assert.True(drawerHost.IsDrawerOpen);

                drawerPresenter.PreeditText = null;
                Dispatcher.UIThread.RunJobs();

                drawerWindow.KeyPressQwerty(PhysicalKey.Escape, RawInputModifiers.None);
                Dispatcher.UIThread.RunJobs();
                Assert.False(drawerHost.IsDrawerOpen);
            }
            finally
            {
                drawerWindow.Close();
            }
        }
        finally
        {
            VelaMotionOptions.ReducedMotion = previousReducedMotion;
        }
    }

    private static TextBlock? FindWatermark(TextBox textBox) =>
        textBox.GetVisualDescendants()
            .OfType<TextBlock>()
            .FirstOrDefault(tb => tb.Name == "PART_Watermark" && ReferenceEquals(tb.TemplatedParent, textBox));

    private static TextPresenter? FindTextPresenter(TextBox textBox) =>
        textBox.GetVisualDescendants()
            .OfType<TextPresenter>()
            .FirstOrDefault(tp => ReferenceEquals(tp.TemplatedParent, textBox));
}
