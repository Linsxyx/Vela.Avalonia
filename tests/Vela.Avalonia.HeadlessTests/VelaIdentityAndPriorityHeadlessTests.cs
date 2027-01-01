using System.ComponentModel;
using System.Reflection;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Data;
using Avalonia.Diagnostics;
using Avalonia.Headless.XUnit;
using Avalonia.Layout;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Vela.Avalonia.Controls;
using Vela.Avalonia.Motion;
using Xunit;

namespace Vela.Avalonia.HeadlessTests;

public class VelaIdentityAndPriorityHeadlessTests
{
    private sealed class VisibilityVm : INotifyPropertyChanged
    {
        private bool _showFirst = true;
        private bool _showSecond;

        public bool ShowFirst
        {
            get => _showFirst;
            set
            {
                if (_showFirst == value) return;
                _showFirst = value;
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(ShowFirst)));
            }
        }

        public bool ShowSecond
        {
            get => _showSecond;
            set
            {
                if (_showSecond == value) return;
                _showSecond = value;
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(ShowSecond)));
            }
        }

        public event PropertyChangedEventHandler? PropertyChanged;
    }

    // ─── 1. VelaTagInput Stable Visual Identity ──────────────────────────

    [AvaloniaFact]
    public void VelaTagInput_IncrementalTagUpdates_PreservePillIdentityAndEntryBoxAttachment()
    {
        var prevReduced = VelaMotionOptions.ReducedMotion;
        VelaMotionOptions.ReducedMotion = true;
        try
        {
            var tagInput = new VelaTagInput();
            tagInput.Tags.Add("alpha");
            tagInput.Tags.Add("beta");
            tagInput.Tags.Add("gamma");

            var window = new Window { Width = 420, Height = 160, Content = tagInput };
            try
            {
                window.Show();
                Dispatcher.UIThread.RunJobs();
                window.UpdateLayout();

                var wrapHost = tagInput.GetVisualDescendants().OfType<WrapPanel>().First(p => p.Name == "PART_WrapHost");
                var entryBox = Assert.IsType<TextBox>(wrapHost.Children[^1]);
                var entryDetachCount = 0;
                entryBox.DetachedFromVisualTree += (_, _) => entryDetachCount++;

                entryBox.Focus();
                Dispatcher.UIThread.RunJobs();

                var alphaPill = wrapHost.Children[0];
                var betaPill = wrapHost.Children[1];
                var gammaPill = wrapHost.Children[2];

                // Add
                tagInput.Tags.Add("delta");
                Dispatcher.UIThread.RunJobs();
                Assert.Equal(5, wrapHost.Children.Count);
                Assert.Same(alphaPill, wrapHost.Children[0]);
                Assert.Same(betaPill, wrapHost.Children[1]);
                Assert.Same(gammaPill, wrapHost.Children[2]);
                Assert.Same(entryBox, wrapHost.Children[^1]);
                var deltaPill = wrapHost.Children[3];

                // Remove middle
                tagInput.Tags.RemoveAt(1);
                Dispatcher.UIThread.RunJobs();
                Assert.Equal(4, wrapHost.Children.Count);
                Assert.Same(alphaPill, wrapHost.Children[0]);
                Assert.Same(gammaPill, wrapHost.Children[1]);
                Assert.Same(deltaPill, wrapHost.Children[2]);
                Assert.Same(entryBox, wrapHost.Children[^1]);

                // Replace updates in place without rebuilding pill
                tagInput.Tags[1] = "gamma-updated";
                Dispatcher.UIThread.RunJobs();
                Assert.Same(gammaPill, wrapHost.Children[1]);
                Assert.Equal("gamma-updated", gammaPill.GetVisualDescendants().OfType<TextBlock>().First().Text);
                Assert.Equal("Remove gamma-updated", AutomationProperties.GetName(gammaPill.GetVisualDescendants().OfType<Button>().First()));

                // Move keeps the exact same pill instance and visual attachment
                var deltaDetachCount = 0;
                deltaPill.DetachedFromVisualTree += (_, _) => deltaDetachCount++;
                tagInput.Tags.Move(2, 0);
                Dispatcher.UIThread.RunJobs();
                Assert.Same(deltaPill, wrapHost.Children[0]);
                Assert.Same(alphaPill, wrapHost.Children[1]);
                Assert.Same(gammaPill, wrapHost.Children[2]);
                Assert.Same(entryBox, wrapHost.Children[^1]);
                Assert.Equal(0, deltaDetachCount);

                // Reset / Clear preserves mounted entry box without detaching it
                tagInput.Tags.Clear();
                Dispatcher.UIThread.RunJobs();
                Assert.Single(wrapHost.Children);
                Assert.Same(entryBox, wrapHost.Children[0]);
                Assert.Equal(0, entryDetachCount);
                Assert.True(entryBox.IsFocused);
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
    public void VelaTagInput_SurvivesDetachAndReattach_ShellHandlersStaySymmetric()
    {
        var tagInput = new VelaTagInput { PlaceholderText = "Initial..." };
        var host = new ContentControl { Content = tagInput };
        var window = new Window { Width = 420, Height = 160, Content = host };
        try
        {
            window.Show();
            Dispatcher.UIThread.RunJobs();
            window.UpdateLayout();

            Assert.True(GetPrivateField<bool>(tagInput, "_shellHandlersAttached"));

            host.Content = null;
            Dispatcher.UIThread.RunJobs();
            Assert.False(GetPrivateField<bool>(tagInput, "_shellHandlersAttached"));

            host.Content = tagInput;
            Dispatcher.UIThread.RunJobs();
            window.UpdateLayout();
            Assert.True(GetPrivateField<bool>(tagInput, "_shellHandlersAttached"));

            tagInput.PlaceholderText = "Updated...";
            Dispatcher.UIThread.RunJobs();
            var entryBox = GetPrivateField<TextBox?>(tagInput, "_entryBox");
            Assert.NotNull(entryBox);
            Assert.Equal("Updated...", entryBox!.PlaceholderText);
        }
        finally
        {
            window.Close();
        }
    }

    // ─── 2. VelaCollapsePanel Property-Priority Protection ───────────────

    [AvaloniaFact]
    public void VelaCollapsePanel_CollapseAndExpand_PreservesChildIsVisibleBindings()
    {
        var prevReduced = VelaMotionOptions.ReducedMotion;
        VelaMotionOptions.ReducedMotion = true;
        try
        {
            var vm = new VisibilityVm { ShowFirst = true, ShowSecond = false };
            var first = new TextBlock { Text = "First" };
            var second = new TextBlock { Text = "Second" };
            first.Bind(Visual.IsVisibleProperty, new Binding(nameof(VisibilityVm.ShowFirst)));
            second.Bind(Visual.IsVisibleProperty, new Binding(nameof(VisibilityVm.ShowSecond)));

            var panel = new VelaCollapsePanel
            {
                DataContext = vm,
                IsExpanded = true,
            };
            panel.Children.Add(first);
            panel.Children.Add(second);

            var window = new Window { Width = 360, Height = 200, Content = panel };
            try
            {
                window.Show();
                Dispatcher.UIThread.RunJobs();
                window.UpdateLayout();

                Assert.True(first.IsVisible);
                Assert.False(second.IsVisible);

                // Collapse overrides child visibility at Animation priority
                panel.IsExpanded = false;
                Dispatcher.UIThread.RunJobs();
                window.UpdateLayout();
                Assert.False(first.IsVisible);
                Assert.False(second.IsVisible);

                // Expand releases overrides and restores original bindings verbatim
                panel.IsExpanded = true;
                Dispatcher.UIThread.RunJobs();
                window.UpdateLayout();
                Assert.True(first.IsVisible);
                Assert.False(second.IsVisible);

                // Live binding updates still work after collapse/expand cycle
                vm.ShowFirst = false;
                vm.ShowSecond = true;
                Dispatcher.UIThread.RunJobs();
                Assert.False(first.IsVisible);
                Assert.True(second.IsVisible);

                // Removing a child while collapsed must release its override cleanly
                panel.IsExpanded = false;
                Dispatcher.UIThread.RunJobs();
                window.UpdateLayout();
                Assert.False(second.IsVisible);

                panel.Children.Remove(second);
                Dispatcher.UIThread.RunJobs();
                Assert.True(second.IsVisible);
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

    // ─── 3. VelaAlert Property-Priority Protection ───────────────────────

    [AvaloniaFact]
    public void VelaAlert_DismissAndRestore_PreservesCallerHeightOpacityAndVisibilityBinding()
    {
        var prevReduced = VelaMotionOptions.ReducedMotion;
        VelaMotionOptions.ReducedMotion = false;
        try
        {
            var vm = new VisibilityVm { ShowFirst = true };
            var alert = new VelaAlert
            {
                DataContext = vm,
                Title = "Heads up",
                Description = "Caller-owned layout properties should survive dismissal and restore.",
                IsDismissible = true,
                Height = 84,
                Opacity = 0.85,
                ClipToBounds = false,
            };
            alert.Bind(Visual.IsVisibleProperty, new Binding(nameof(VisibilityVm.ShowFirst)));

            var dismissedCount = 0;
            alert.Dismissed += (_, _) => dismissedCount++;

            var window = new Window { Width = 420, Height = 200, Content = alert };
            try
            {
                window.Show();
                Dispatcher.UIThread.RunJobs();
                window.UpdateLayout();

                Assert.Equal(84, alert.Height, 2);
                Assert.Equal(0.85, alert.Opacity, 2);
                Assert.True(alert.IsVisible);
                Assert.False(alert.ClipToBounds);

                // Trigger animated dismiss and drive ticks to completion
                alert.Dismiss();
                var duringClipDiag = alert.GetDiagnostic(Visual.ClipToBoundsProperty);
                Assert.True(alert.ClipToBounds);
                Assert.Equal(BindingPriority.Animation, duringClipDiag.Priority);

                var onTick = typeof(VelaAlert).GetMethod("OnTick", BindingFlags.Instance | BindingFlags.NonPublic);
                Assert.NotNull(onTick);

                var heightFlickeredToLocal = false;
                var inMidAnimation = false;
                void TrackHeight(object? _, AvaloniaPropertyChangedEventArgs args)
                {
                    if (inMidAnimation && args.Property == Layoutable.HeightProperty && args.NewValue is double h && Math.Abs(h - 84.0) < 0.001)
                        heightFlickeredToLocal = true;
                }
                alert.PropertyChanged += TrackHeight;
                try
                {
                    var active = true;
                    // First 10 ticks: definitely mid-animation (must shrink smoothly without flickering back to 84)
                    for (var step = 0; step < 10 && active; step++)
                    {
                        inMidAnimation = step > 1;
                        active = (bool)onTick!.Invoke(alert, new object[] { 1.0 / 60.0 })!;
                    }
                    inMidAnimation = false;
                    Assert.True(active);
                    Assert.False(heightFlickeredToLocal);
                    Assert.True(alert.Height < 83.0, $"Expected animated height < 83 after 10 ticks, got {alert.Height}");

                    // Drive remaining ticks to completion
                    for (var step = 10; step < 240 && active; step++)
                        active = (bool)onTick!.Invoke(alert, new object[] { 1.0 / 60.0 })!;

                    Assert.False(active);
                }
                finally
                {
                    inMidAnimation = false;
                    alert.PropertyChanged -= TrackHeight;
                }

                Assert.False(heightFlickeredToLocal);
                Assert.Equal(1, dismissedCount);
                Assert.False(alert.IsVisible);
                Assert.False(alert.IsHitTestVisible);
                // Height and ClipToBounds overrides were cleared on dismiss completion so caller local values are intact
                Assert.Equal(84, alert.Height, 2);
                Assert.False(alert.ClipToBounds);

                // Restore releases all animation-priority overrides without touching LocalValue or bindings
                alert.Restore();
                Dispatcher.UIThread.RunJobs();
                var afterClipDiag = alert.GetDiagnostic(Visual.ClipToBoundsProperty);
                Assert.Equal(84, alert.Height, 2);
                Assert.Equal(0.85, alert.Opacity, 2);
                Assert.True(alert.IsVisible);
                Assert.True(alert.IsHitTestVisible);
                Assert.False(alert.ClipToBounds);
                Assert.Equal(BindingPriority.LocalValue, afterClipDiag.Priority);

                // Caller's IsVisible binding is still live!
                vm.ShowFirst = false;
                Dispatcher.UIThread.RunJobs();
                Assert.False(alert.IsVisible);

                vm.ShowFirst = true;
                Dispatcher.UIThread.RunJobs();
                Assert.True(alert.IsVisible);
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

    private static T GetPrivateField<T>(object target, string fieldName)
    {
        var field = target.GetType().GetField(fieldName, BindingFlags.Instance | BindingFlags.NonPublic);
        Assert.NotNull(field);
        return (T)field!.GetValue(target)!;
    }
}
