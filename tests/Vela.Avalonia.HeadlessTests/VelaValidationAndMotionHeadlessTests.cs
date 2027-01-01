using System.Collections;
using System.ComponentModel;
using Avalonia;
using Avalonia.Animation;
using Avalonia.Controls;
using Avalonia.Data;
using Avalonia.Headless.XUnit;
using Avalonia.Interactivity;
using Avalonia.Media;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Vela.Avalonia.Controls;
using Vela.Avalonia.Gallery.Showcase;
using Vela.Avalonia.Gallery.ViewModels;
using Vela.Avalonia.Gallery.Views;
using Vela.Avalonia.HeadlessTests.Infrastructure;
using Vela.Avalonia.Motion;
using Vela.Avalonia.Primitives;
using Xunit;

namespace Vela.Avalonia.HeadlessTests;

public class VelaValidationAndMotionHeadlessTests
{
    private sealed class ValidatingSlugModel : INotifyPropertyChanged, INotifyDataErrorInfo
    {
        private string _slug = "valid-slug";
        private readonly Dictionary<string, List<string>> _errors = new();

        public string Slug
        {
            get => _slug;
            set
            {
                if (_slug == value) return;
                _slug = value;
                ValidateSlug();
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Slug)));
            }
        }

        public bool HasErrors => _errors.Count > 0;
        public event PropertyChangedEventHandler? PropertyChanged;
        public event EventHandler<DataErrorsChangedEventArgs>? ErrorsChanged;

        public IEnumerable GetErrors(string? propertyName) =>
            propertyName is not null && _errors.TryGetValue(propertyName, out var list)
                ? list
                : Array.Empty<string>();

        private void ValidateSlug()
        {
            if (string.IsNullOrWhiteSpace(_slug) || _slug.Contains('!'))
                _errors[nameof(Slug)] = ["Slug cannot contain '!' or be empty."];
            else
                _errors.Remove(nameof(Slug));

            ErrorsChanged?.Invoke(this, new DataErrorsChangedEventArgs(nameof(Slug)));
        }
    }

    // ─── P1-A: DataValidationErrors & :error ─────────────────────────────

    [AvaloniaFact]
    public void TextBox_SupportsNativeDataValidationErrors_AndCoexistsWithVelaAssist()
    {
        var prevBrush = VelaMotionOptions.EnableBrushTransitions;
        VelaMotionOptions.EnableBrushTransitions = false;
        var model = new ValidatingSlugModel();
        var textBox = new TextBox
        {
            Width = 280,
            DataContext = model,
        };
        VelaAssist.SetLabel(textBox, "Slug");
        VelaAssist.SetDescription(textBox, "Lowercase letters and hyphens only");
        textBox.Bind(TextBox.TextProperty, new Binding(nameof(ValidatingSlugModel.Slug))
        {
            Mode = BindingMode.TwoWay,
        });

        var window = new Window { Width = 420, Height = 240, Content = textBox };
        try
        {
            window.Show();
            Dispatcher.UIThread.RunJobs();
            window.UpdateLayout();

            Assert.True(window.TryFindResource("VelaDangerBrush", window.ActualThemeVariant, out var dangerObj));
            var dangerBrush = Assert.IsAssignableFrom<IBrush>(dangerObj);

            var border = textBox.GetVisualDescendants().OfType<Border>().First(b => b.Name == "PART_Border");
            var description = textBox.GetVisualDescendants().OfType<TextBlock>().First(t => t.Name == "PART_Description");
            var validationHost = textBox.GetVisualDescendants().OfType<DataValidationErrors>().Single();
            var errorPresenter = validationHost.GetVisualDescendants().OfType<ContentControl>().First(c => c.Name == "PART_InlineErrorPresenter");

            Assert.False(DataValidationErrors.GetHasErrors(textBox));
            Assert.False(errorPresenter.IsVisible);
            Assert.True(description.IsVisible);

            // Trigger INotifyDataErrorInfo validation failure
            textBox.Text = "bad-slug!!";
            Dispatcher.UIThread.RunJobs();
            window.UpdateLayout();

            Assert.True(DataValidationErrors.GetHasErrors(textBox));
            Assert.Contains(":error", textBox.Classes);
            Assert.True(errorPresenter.IsVisible);
            Assert.False(description.IsVisible);
            Assert.Equal(dangerBrush, border.BorderBrush);

            var renderedErrorText = errorPresenter.GetVisualDescendants()
                .OfType<TextBlock>()
                .Select(t => t.Text)
                .FirstOrDefault(t => !string.IsNullOrEmpty(t));
            Assert.Equal("Slug cannot contain '!' or be empty.", renderedErrorText);

            // Fix value: native validation error clears and description returns
            textBox.Text = "clean-slug";
            Dispatcher.UIThread.RunJobs();
            window.UpdateLayout();

            Assert.False(DataValidationErrors.GetHasErrors(textBox));
            Assert.False(errorPresenter.IsVisible);
            Assert.True(description.IsVisible);

            // Manual VelaAssist.ErrorMessage continues working independently
            VelaAssist.SetErrorMessage(textBox, "Manual error");
            Dispatcher.UIThread.RunJobs();
            window.UpdateLayout();

            Assert.Contains("error", textBox.Classes);
            Assert.False(description.IsVisible);
            Assert.Equal(dangerBrush, border.BorderBrush);
        }
        finally
        {
            window.Close();
            VelaMotionOptions.EnableBrushTransitions = prevBrush;
        }
    }

    [AvaloniaFact]
    public void ComboBox_SupportsNativeDataValidationErrors()
    {
        var prevBrush = VelaMotionOptions.EnableBrushTransitions;
        VelaMotionOptions.EnableBrushTransitions = false;
        var combo = new ComboBox
        {
            Width = 240,
            ItemsSource = new[] { "US", "EU", "AP" },
        };
        VelaAssist.SetDescription(combo, "Choose deployment region");

        var window = new Window { Width = 400, Height = 240, Content = combo };
        try
        {
            window.Show();
            Dispatcher.UIThread.RunJobs();
            window.UpdateLayout();

            Assert.True(window.TryFindResource("VelaDangerBrush", window.ActualThemeVariant, out var dangerObj));
            var dangerBrush = Assert.IsAssignableFrom<IBrush>(dangerObj);

            var bg = combo.GetVisualDescendants().OfType<Border>().First(b => b.Name == "Background");
            var description = combo.GetVisualDescendants().OfType<TextBlock>().First(t => t.Name == "PART_Description");
            var validationHost = combo.GetVisualDescendants().OfType<DataValidationErrors>().Single();
            var errorPresenter = validationHost.GetVisualDescendants().OfType<ContentControl>().First(c => c.Name == "PART_InlineErrorPresenter");

            Assert.False(errorPresenter.IsVisible);
            Assert.True(description.IsVisible);

            DataValidationErrors.SetError(combo, new InvalidOperationException("Region is required"));
            Dispatcher.UIThread.RunJobs();
            window.UpdateLayout();

            Assert.True(DataValidationErrors.GetHasErrors(combo));
            Assert.True(errorPresenter.IsVisible);
            Assert.False(description.IsVisible);
            Assert.Equal(dangerBrush, bg.BorderBrush);

            DataValidationErrors.ClearErrors(combo);
            Dispatcher.UIThread.RunJobs();
            window.UpdateLayout();

            Assert.False(errorPresenter.IsVisible);
            Assert.True(description.IsVisible);
        }
        finally
        {
            window.Close();
            VelaMotionOptions.EnableBrushTransitions = prevBrush;
        }
    }

    // ─── P1-B: Inheritable VelaMotion.IsReducedMotion & Style Gating ─────

    [AvaloniaFact]
    public void VelaMotion_IsReducedMotion_PropagatesGloballyAndSupportsSubtreeScoping()
    {
        var prevReduced = VelaMotionOptions.ReducedMotion;
        var prevBrush = VelaMotionOptions.EnableBrushTransitions;
        try
        {
            VelaMotionOptions.ReducedMotion = false;
            VelaMotionOptions.EnableBrushTransitions = true;

            var normalCheck = new CheckBox { Content = "Normal" };
            var normalButton = new Button { Content = "NormalBtn" };
            var normalSkeleton = new VelaSkeleton { Width = 80, Height = 16, IsLoading = true };
            var normalList = new ListBox
            {
                ItemsSource = new[] { "A", "B" },
                SelectedIndex = 0,
            };

            var reducedCheck = new CheckBox { Content = "Reduced" };
            var reducedButton = new Button { Content = "ReducedBtn" };
            var reducedSkeleton = new VelaSkeleton { Width = 80, Height = 16, IsLoading = true };
            var reducedMark = new VelaCheckMark { Width = 18, Height = 18, Stroke = Brushes.White };
            var reducedRotateHost = new Border { Width = 16, Height = 16 };

            var reducedScope = new StackPanel
            {
                Children = { reducedCheck, reducedButton, reducedSkeleton, reducedMark, reducedRotateHost },
            };
            VelaMotion.SetIsReducedMotion(reducedScope, true);

            var root = new StackPanel
            {
                Children = { normalCheck, normalButton, normalSkeleton, normalList, reducedScope },
            };

            var window = new Window { Width = 500, Height = 460, Content = root };
            try
            {
                window.Show();
                Dispatcher.UIThread.RunJobs();
                window.UpdateLayout();

                // Subtree inheritance: reducedScope children inherit True, siblings stay False
                Assert.False(VelaMotion.GetIsReducedMotion(normalCheck));
                Assert.True(VelaMotion.GetIsReducedMotion(reducedCheck));
                Assert.False(VelaMotion.IsReducedMotionEffective(normalButton));
                Assert.True(VelaMotion.IsReducedMotionEffective(reducedButton));

                // XAML transition gating: CheckBox PART_Fill
                var normalFill = normalCheck.GetVisualDescendants().OfType<Border>().First(b => b.Name == "PART_Fill");
                var reducedFill = reducedCheck.GetVisualDescendants().OfType<Border>().First(b => b.Name == "PART_Fill");
                Assert.NotNull(normalFill.Transitions);
                Assert.NotEmpty(normalFill.Transitions!);
                Assert.Null(reducedFill.Transitions);

                // XAML transition gating: Button PART_Border & PART_LabelSlot
                var normalBtnBorder = normalButton.GetVisualDescendants().OfType<Border>().First(b => b.Name == "PART_Border");
                var reducedBtnBorder = reducedButton.GetVisualDescendants().OfType<Border>().First(b => b.Name == "PART_Border");
                Assert.NotNull(normalBtnBorder.Transitions);
                Assert.Null(reducedBtnBorder.Transitions);

                // VelaSkeleton subtree reduced pseudo-class
                Assert.DoesNotContain(":reduced", normalSkeleton.Classes);
                Assert.Contains(":reduced", reducedSkeleton.Classes);

                // C# primitives honor subtree IsReducedMotion
                VelaMotion.SetRotateAngle(reducedRotateHost, 180.0);
                var rotate = Assert.IsType<RotateTransform>(reducedRotateHost.RenderTransform);
                Assert.Equal(180.0, rotate.Angle, 3);

                reducedMark.State = true;
                Assert.Equal(1.0, reducedMark.DrawProgress, 3);

                // Global toggle cascades through VelaTheme to normal siblings live
                VelaMotionOptions.ReducedMotion = true;
                Dispatcher.UIThread.RunJobs();
                window.UpdateLayout();

                Assert.True(VelaMotion.GetIsReducedMotion(normalCheck));
                Assert.Null(normalFill.Transitions);
                Assert.Null(normalBtnBorder.Transitions);
                Assert.Contains(":reduced", normalSkeleton.Classes);

                var listItem = normalList.ContainerFromIndex(0) as ListBoxItem;
                Assert.NotNull(listItem);
                var selBar = listItem!.GetVisualDescendants().OfType<Border>().First(b => b.Name == "PART_SelectionBar");
                Assert.Null(selBar.Transitions);

                // Composing EnableBrushTransitions=false + ReducedMotion toggles leaves zero stale transitions
                VelaMotionOptions.ReducedMotion = false;
                Dispatcher.UIThread.RunJobs();
                window.UpdateLayout();

                Assert.NotNull(normalBtnBorder.Transitions);
                Assert.NotEmpty(normalBtnBorder.Transitions!.OfType<VelaBrushTransition>());

                VelaMotionOptions.EnableBrushTransitions = false;
                Dispatcher.UIThread.RunJobs();
                Assert.NotNull(normalBtnBorder.Transitions);
                Assert.Empty(normalBtnBorder.Transitions!.OfType<VelaBrushTransition>());
                Assert.NotEmpty(normalBtnBorder.Transitions!.OfType<DoubleTransition>());

                // Enabling ReducedMotion while EnableBrushTransitions=false must still clear DoubleTransition
                VelaMotionOptions.ReducedMotion = true;
                Dispatcher.UIThread.RunJobs();
                window.UpdateLayout();
                Assert.Null(normalBtnBorder.Transitions);

                // Turning both back on restores all transitions
                VelaMotionOptions.ReducedMotion = false;
                VelaMotionOptions.EnableBrushTransitions = true;
                Dispatcher.UIThread.RunJobs();
                window.UpdateLayout();

                Assert.NotNull(normalBtnBorder.Transitions);
                Assert.NotEmpty(normalBtnBorder.Transitions!.OfType<VelaBrushTransition>());
                Assert.NotEmpty(normalBtnBorder.Transitions!.OfType<DoubleTransition>());
            }
            finally
            {
                window.Close();
            }
        }
        finally
        {
            VelaMotionOptions.ReducedMotion = prevReduced;
            VelaMotionOptions.EnableBrushTransitions = prevBrush;
        }
    }

    [AvaloniaFact]
    public void SpringRunner_SnapsImmediatelyInsideReducedMotionSubtree()
    {
        var prevReduced = VelaMotionOptions.ReducedMotion;
        try
        {
            VelaMotionOptions.ReducedMotion = false;

            var host = new Border();
            VelaMotion.SetIsReducedMotion(host, true);
            var window = new Window { Width = 200, Height = 120, Content = host };
            try
            {
                window.Show();
                window.UpdateLayout();

                var channel = new SpringChannel(0.0, VelaMotionTokens.Springs.Smooth);
                var tickCount = 0;
                var runner = new SpringRunner(host, dt =>
                {
                    tickCount++;
                    return channel.Step(dt);
                });

                channel.SetTarget(100.0);
                Assert.True(channel.IsAnimating);

                runner.Wake();

                Assert.Equal(1, tickCount);
                Assert.Equal(100.0, channel.Value, 3);
                Assert.False(channel.IsAnimating);
                Assert.False(runner.IsRunning);
            }
            finally
            {
                window.Close();
            }
        }
        finally
        {
            VelaMotionOptions.ReducedMotion = prevReduced;
        }
    }

    [AvaloniaFact]
    public void VelaTheme_WeakReducedMotionSubscription_DoesNotLeakThemeInstance()
    {
        HeadlessLeakVerifier.AssertCollected(() => new VelaTheme(), nameof(VelaTheme));
    }

    // ─── P2: Gallery Preview Playback Controller & Lifecycle ─────────────

    [AvaloniaFact]
    public void VelaPaymentFlow_LiveReducedMotionToggle_SnapsToStaticFrameAndResumesAutoPlay()
    {
        var prevReduced = VelaMotionOptions.ReducedMotion;
        try
        {
            VelaMotionOptions.ReducedMotion = true;

            var flow = new VelaPaymentFlow
            {
                Amount = 42.50m,
                InitialBalance = 1284.10m,
                AutoPlay = true,
            };
            var window = new Window { Width = 780, Height = 360, Content = flow };
            try
            {
                window.Show();
                Dispatcher.UIThread.RunJobs();
                window.UpdateLayout();

                // Under ReducedMotion, attaches cleanly on the iconic SettlementClearing frame without playing
                Assert.False(flow.IsPlaying);
                Assert.Equal(VelaPaymentFlowStage.SettlementClearing, flow.CurrentStage);

                // Disabling ReducedMotion live automatically resumes AutoPlay
                VelaMotionOptions.ReducedMotion = false;
                Dispatcher.UIThread.RunJobs();
                Assert.True(flow.IsPlaying);

                // Re-enabling ReducedMotion live pauses and snaps back to static clearing frame
                VelaMotionOptions.ReducedMotion = true;
                Dispatcher.UIThread.RunJobs();
                Assert.False(flow.IsPlaying);
                Assert.Equal(VelaPaymentFlowStage.SettlementClearing, flow.CurrentStage);

                // Explicit user Pause + StepStage is preserved across ReducedMotion OFF->ON->OFF
                VelaMotionOptions.ReducedMotion = false;
                Dispatcher.UIThread.RunJobs();
                Assert.True(flow.IsPlaying);

                flow.StepStage(1);
                var steppedStage = flow.CurrentStage;
                Assert.False(flow.IsPlaying);

                VelaMotionOptions.ReducedMotion = true;
                Dispatcher.UIThread.RunJobs();
                Assert.Equal(steppedStage, flow.CurrentStage);
                Assert.False(flow.IsPlaying);

                VelaMotionOptions.ReducedMotion = false;
                Dispatcher.UIThread.RunJobs();
                Assert.False(flow.IsPlaying);
                Assert.Equal(steppedStage, flow.CurrentStage);
            }
            finally
            {
                window.Close();
            }
        }
        finally
        {
            VelaMotionOptions.ReducedMotion = prevReduced;
        }
    }

    [AvaloniaFact]
    public void VelaConfirmMorph_SurvivesDetachAndReattach_WithoutLosingButtonHandlers()
    {
        var prevReduced = VelaMotionOptions.ReducedMotion;
        VelaMotionOptions.ReducedMotion = true;
        try
        {
            var morph = new VelaConfirmMorph();
            var host = new ContentControl { Content = morph };
            var window = new Window { Width = 400, Height = 160, Content = host };
            try
            {
                window.Show();
                Dispatcher.UIThread.RunJobs();
                window.UpdateLayout();

                // Detach and reattach (simulating VelaPageDeck LRU / KeepAlive page switch)
                host.Content = null;
                Dispatcher.UIThread.RunJobs();
                host.Content = morph;
                Dispatcher.UIThread.RunJobs();
                window.UpdateLayout();

                var idleButton = morph.GetVisualDescendants().OfType<Button>().First(b => b.Name == "PART_IdleButton");
                var cancelButton = morph.GetVisualDescendants().OfType<Button>().First(b => b.Name == "PART_CancelButton");

                idleButton.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                Assert.Equal(VelaConfirmMorphState.Confirming, morph.State);

                cancelButton.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                Assert.Equal(VelaConfirmMorphState.Idle, morph.State);
            }
            finally
            {
                window.Close();
            }
        }
        finally
        {
            VelaMotionOptions.ReducedMotion = prevReduced;
        }
    }

    [AvaloniaFact]
    public void ShowcasePage_And_VelaPaymentFlow_DoNotLeakAfterDetach()
    {
        HeadlessLeakVerifier.AssertCollected(() => new ShowcasePage { DataContext = new ShowcaseViewModel() }, nameof(ShowcasePage));
    }
}
