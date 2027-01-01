using System.Reflection;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Controls.Metadata;
using Avalonia.Controls.Primitives;
using Avalonia.Headless.XUnit;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Vela.Avalonia.Controls;
using Vela.Avalonia.Data;
using Vela.Avalonia.Glass;
using Vela.Avalonia.Mobile;
using Vela.Avalonia.Primitives;
using Xunit;

namespace Vela.Avalonia.HeadlessTests;

public class VelaContractsAndAccessibilityHeadlessTests
{
    // ─── 1. [TemplatePart] Metadata Contracts ────────────────────────────

    [Fact]
    public void AllPublishedTemplatedControls_TemplatePartAttributes_AreValidAndComplete()
    {
        var assemblies = new[]
        {
            typeof(VelaAlert).Assembly,
            typeof(VelaDataGrid).Assembly,
            typeof(VelaGlassCard).Assembly,
            typeof(VelaBottomTabBar).Assembly,
        };

        var declaredCount = 0;
        foreach (var assembly in assemblies)
        {
            foreach (var type in assembly.GetExportedTypes())
            {
                var attrs = type.GetCustomAttributes<TemplatePartAttribute>(inherit: false).ToArray();
                foreach (var attr in attrs)
                {
                    declaredCount++;
                    Assert.StartsWith("PART_", attr.Name, StringComparison.Ordinal);
                    Assert.NotNull(attr.Type);
                    Assert.True(attr.Type!.IsPublic || attr.Type.IsNestedPublic,
                        $"{type.Name} declares [TemplatePart(\"{attr.Name}\", typeof({attr.Type.Name}))] using a non-public type.");
                }
            }
        }

        Assert.True(declaredCount >= 200, $"Expected >= 200 [TemplatePart] declarations across Vela packages, found {declaredCount}.");

        // Spot-check representative controls across packages
        AssertHasPart<VelaAlert>("PART_DismissButton", typeof(Button));
        AssertHasPart<VelaTagInput>("PART_WrapHost", typeof(WrapPanel));
        AssertHasPart<VelaTagInput>("PART_Shell", typeof(Border));
        AssertHasPart<VelaComboBox>("PART_ToggleButton", typeof(Button));
        AssertHasPart<VelaComboBox>("PART_ClearButton", typeof(Button));
        AssertHasPart<VelaDatePicker>("PART_ClearButton", typeof(Button));
        AssertHasPart<VelaWindow>("PART_CloseButton", typeof(Button));
        AssertHasPart<VelaDataGrid>("PART_List", typeof(ListBox));
        AssertHasPart<VelaGlassMenu>("PART_Shell", typeof(Border));
        AssertHasPart<VelaBottomTabBar>("PART_Indicator", typeof(Border));
    }

    // ─── 2. Built-in Icon-Only Button AutomationProperties.Name ──────────

    [AvaloniaFact]
    public void BuiltInTemplatedIconButtons_ExposeAutomationNames()
    {
        var textBox = new TextBox { Text = "hello" };
        VelaAssist.SetIsClearable(textBox, true);

        var alert = new VelaAlert { Title = "Info", IsDismissible = true };
        var combo = new VelaComboBox { ItemsSource = new[] { "A", "B" } };
        var datePicker = new VelaDatePicker();
        var calendar = new VelaCalendar();
        var copyButton = new VelaCopyButton { CopyText = "abc", IconOnly = true };
        var pagination = new VelaPagination { TotalPages = 5, CurrentPage = 2 };
        var splitButton = new VelaSplitButton { Content = "Run" };
        var navView = new VelaNavigationView { ShowTopBar = true };
        var dockBar = new VelaDockBar { ShowSearch = true };

        var stack = new StackPanel
        {
            Children =
            {
                textBox,
                alert,
                combo,
                datePicker,
                calendar,
                copyButton,
                pagination,
                splitButton,
                navView,
                dockBar,
            },
        };

        var window = new Window { Width = 800, Height = 900, Content = stack };
        try
        {
            window.Show();
            Dispatcher.UIThread.RunJobs();
            window.UpdateLayout();

            AssertPartAutomationName(textBox, "PART_ClearButton", "Clear text");
            AssertPartAutomationName(alert, "PART_DismissButton", "Dismiss alert");
            AssertPartAutomationName(combo, "PART_ToggleButton", "Toggle dropdown");
            AssertPartAutomationName(combo, "PART_ClearButton", "Clear selection");
            AssertPartAutomationName(datePicker, "PART_ClearButton", "Clear date");
            AssertPartAutomationName(calendar, "PART_PrevButton", "Previous month");
            AssertPartAutomationName(calendar, "PART_NextButton", "Next month");
            AssertPartAutomationName(copyButton, "PART_Button", "Copy");
            AssertPartAutomationName(pagination, "PART_Prev", "Previous page");
            AssertPartAutomationName(pagination, "PART_Next", "Next page");
            AssertPartAutomationName(splitButton, "PART_MenuTrigger", "More actions");
            AssertPartAutomationName(navView, "PART_PaneToggle", "Toggle sidebar");
            AssertPartAutomationName(navView, "PART_TopBarToggle", "Toggle sidebar");
            AssertPartAutomationName(dockBar, "PART_SearchClose", "Close search");
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void VelaWindowCaptionButtons_ExposeAutomationNames()
    {
        var window = new VelaWindow
        {
            Width = 640,
            Height = 400,
            CanPin = true,
            CanFullScreen = true,
        };
        try
        {
            window.Show();
            Dispatcher.UIThread.RunJobs();
            window.UpdateLayout();

            AssertPartAutomationName(window, "PART_PinButton", "Keep on top");
            AssertPartAutomationName(window, "PART_FullScreenButton", "Toggle full screen");
            AssertPartAutomationName(window, "PART_MinimizeButton", "Minimize");
            AssertPartAutomationName(window, "PART_MaximizeButton", "Maximize");
            AssertPartAutomationName(window, "PART_CloseButton", "Close");
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void OverlayHostsAndCommandPalette_CloseAndClearButtons_ExposeAutomationNames()
    {
        var dialogHost = new VelaDialogHost();
        var drawerHost = new VelaDrawerHost();
        var toastHost = new VelaToastHost();
        var palette = new VelaCommandPalette();

        var root = new Grid
        {
            Children = { dialogHost, drawerHost, toastHost, palette },
        };
        var window = new Window { Width = 800, Height = 600, Content = root };
        try
        {
            window.Show();
            Dispatcher.UIThread.RunJobs();
            window.UpdateLayout();

            var dialogTask = dialogHost.ShowAsync<bool>(
                new TextBlock { Text = "Body" },
                new VelaDialogOptions
                {
                    Title = "Dialog",
                    ShowCloseButton = true,
                });
            var drawerTask = drawerHost.ShowAsync(
                new TextBlock { Text = "Drawer content" },
                new VelaDrawerOptions
                {
                    Title = "Drawer",
                });
            toastHost.Show(new VelaToastOptions
            {
                Title = "Saved",
                Duration = TimeSpan.Zero,
            });
            palette.Open();

            Dispatcher.UIThread.RunJobs();
            window.UpdateLayout();

            Assert.Contains(dialogHost.GetVisualDescendants().OfType<Button>(),
                b => AutomationProperties.GetName(b) == "Close dialog");
            Assert.Contains(drawerHost.GetVisualDescendants().OfType<Button>(),
                b => AutomationProperties.GetName(b) == "Close drawer");
            Assert.Contains(toastHost.GetVisualDescendants().OfType<Button>(),
                b => AutomationProperties.GetName(b) == "Dismiss notification");
            Assert.Contains(palette.GetVisualDescendants().OfType<Button>(),
                b => AutomationProperties.GetName(b) == "Clear search");

            dialogHost.Close(false);
            drawerHost.Close();
            palette.Close();
            Dispatcher.UIThread.RunJobs();
            Assert.NotNull(dialogTask);
            Assert.NotNull(drawerTask);
        }
        finally
        {
            window.Close();
        }
    }

    private static void AssertHasPart<TControl>(string partName, Type expectedType)
    {
        var attrs = typeof(TControl).GetCustomAttributes<TemplatePartAttribute>(inherit: false);
        Assert.Contains(attrs, a => a.Name == partName && a.Type == expectedType);
    }

    private static void AssertPartAutomationName(Control control, string partName, string expectedName)
    {
        var btn = control.GetVisualDescendants().OfType<Button>().FirstOrDefault(b => b.Name == partName);
        Assert.NotNull(btn);
        Assert.Equal(expectedName, AutomationProperties.GetName(btn!));
    }
}
