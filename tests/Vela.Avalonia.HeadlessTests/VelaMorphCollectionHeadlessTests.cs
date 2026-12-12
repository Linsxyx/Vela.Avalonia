using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Media;
using Avalonia.Threading;
using Vela.Avalonia.Controls;
using Vela.Avalonia.Gallery.Showcase;
using Vela.Avalonia.Motion;
using Xunit;

namespace Vela.Avalonia.HeadlessTests;

public class VelaMorphCollectionHeadlessTests
{
    private static VelaMorphItem[] CreateTestItems() =>
    [
        new() { Title = "Travertine tray", Subtitle = "By Jasmine Brooks", DetailLine = "Jasmine Brooks · Honed travertine", MetaText = "$96", Category = "Object", Kind = VelaMorphArtworkKind.Typographic, AspectRatio = 1.0 },
        new() { Title = "Emma Collins", Subtitle = "Ceramicist", DetailLine = "Ceramicist · Portland", MetaText = "2 pieces", Category = "Maker", Kind = VelaMorphArtworkKind.MeshGradient, AspectRatio = 0.72, MeshPalette = [Color.FromRgb(126, 94, 232), Color.FromRgb(226, 114, 52), Color.FromRgb(108, 186, 128), Color.FromRgb(98, 170, 214)] },
        new() { Title = "Opal table lamp", Subtitle = "By Daniel Kim", DetailLine = "Daniel Kim · Hand-blown glass", MetaText = "$248", Category = "Lighting", Kind = VelaMorphArtworkKind.EditorialScene, SceneKey = "OpalLamp", AspectRatio = 0.66 },
        new() { Title = "Sofia Ramirez", Subtitle = "Weaver", DetailLine = "Weaver · Oaxaca", MetaText = "2 pieces", Category = "Maker", Kind = VelaMorphArtworkKind.MeshGradient, AspectRatio = 0.68, MeshPalette = [Color.FromRgb(228, 188, 120), Color.FromRgb(56, 116, 236), Color.FromRgb(116, 152, 230), Color.FromRgb(236, 212, 118)] },
        new() { Title = "Stoneware mug pair", Subtitle = "By Emma Collins", DetailLine = "Emma Collins · Speckled stoneware", MetaText = "$58", Category = "Tableware", Kind = VelaMorphArtworkKind.Typographic, AspectRatio = 0.88 },
        new() { Title = "Ava Mitchell", Subtitle = "Glassblower", DetailLine = "Glassblower · Leeds", MetaText = "1 piece", Category = "Maker", Kind = VelaMorphArtworkKind.MeshGradient, AspectRatio = 0.84, MeshPalette = [Color.FromRgb(210, 236, 72), Color.FromRgb(248, 152, 86), Color.FromRgb(244, 194, 72), Color.FromRgb(180, 234, 88)] },
        new() { Title = "Wool floor cushion", Subtitle = "By Olivia Bennett", DetailLine = "Olivia Bennett · Felted wool", MetaText = "$134", Category = "Textiles", Kind = VelaMorphArtworkKind.Typographic, AspectRatio = 0.96 },
        new() { Title = "Oat linen throw", Subtitle = "By Sofia Ramirez", DetailLine = "Sofia Ramirez · Stonewashed linen", MetaText = "$186", Category = "Textiles", Kind = VelaMorphArtworkKind.EditorialScene, SceneKey = "LinenThrow", AspectRatio = 0.78 },
        new() { Title = "Marcus Johnson", Subtitle = "Woodworker", DetailLine = "Woodworker · Asheville", MetaText = "2 pieces", Category = "Maker", Kind = VelaMorphArtworkKind.MeshGradient, AspectRatio = 0.66, MeshPalette = [Color.FromRgb(76, 224, 156), Color.FromRgb(236, 108, 134), Color.FromRgb(232, 92, 186), Color.FromRgb(244, 118, 138)] },
        new() { Title = "Oak serving board", Subtitle = "By Marcus Johnson", DetailLine = "Marcus Johnson · White oak, oiled", MetaText = "$72", Category = "Kitchen", Kind = VelaMorphArtworkKind.Typographic, AspectRatio = 1.06 },
        new() { Title = "Jasmine Brooks", Subtitle = "Stonemason", DetailLine = "Stonemason · Glasgow", MetaText = "1 piece", Category = "Maker", Kind = VelaMorphArtworkKind.MeshGradient, AspectRatio = 0.80, MeshPalette = [Color.FromRgb(124, 222, 136), Color.FromRgb(226, 98, 228), Color.FromRgb(242, 116, 212), Color.FromRgb(160, 220, 174)] },
        new() { Title = "Oak lounge chair", Subtitle = "By Ryan Sullivan", DetailLine = "Ryan Sullivan · Woven seat and oak", MetaText = "$1,240", Category = "Furniture", Kind = VelaMorphArtworkKind.EditorialScene, SceneKey = "OakChair", AspectRatio = 0.72 },
        new() { Title = "Ryan Sullivan", Subtitle = "Upholsterer", DetailLine = "Upholsterer · Copenhagen", MetaText = "1 piece", Category = "Maker", Kind = VelaMorphArtworkKind.MeshGradient, AspectRatio = 0.92, MeshPalette = [Color.FromRgb(64, 232, 206), Color.FromRgb(246, 98, 146), Color.FromRgb(236, 90, 176), Color.FromRgb(122, 216, 218)] },
        new() { Title = "Beeswax taper pair", Subtitle = "By Hannah Walsh", DetailLine = "Hannah Walsh · Pure beeswax", MetaText = "$24", Category = "Home", Kind = VelaMorphArtworkKind.Typographic, AspectRatio = 0.74 },
        new() { Title = "Daniel Kim", Subtitle = "Metalworker", DetailLine = "Metalworker · Milan", MetaText = "2 pieces", Category = "Maker", Kind = VelaMorphArtworkKind.MeshGradient, AspectRatio = 0.90, MeshPalette = [Color.FromRgb(218, 152, 118), Color.FromRgb(236, 108, 102), Color.FromRgb(68, 226, 216), Color.FromRgb(78, 214, 202)] },
        new() { Title = "Linen napkin set", Subtitle = "By Sofia Ramirez", DetailLine = "Sofia Ramirez · Washed linen, set of 4", MetaText = "$42", Category = "Tableware", Kind = VelaMorphArtworkKind.Typographic, AspectRatio = 1.04 },
        new() { Title = "Night carafe set", Subtitle = "By Ava Mitchell", DetailLine = "Ava Mitchell · Mouth-blown glass", MetaText = "$64", Category = "Glassware", Kind = VelaMorphArtworkKind.EditorialScene, SceneKey = "NightCarafe", AspectRatio = 1.25 },
        new() { Title = "Chloe Nguyen", Subtitle = "Photographer", DetailLine = "Photographer · Lisbon", MetaText = "1 piece", Category = "Maker", Kind = VelaMorphArtworkKind.MeshGradient, AspectRatio = 0.80, MeshPalette = [Color.FromRgb(126, 94, 232), Color.FromRgb(102, 236, 62), Color.FromRgb(152, 212, 92), Color.FromRgb(142, 198, 134)] },
        new() { Title = "Brass bookends", Subtitle = "By Daniel Kim", DetailLine = "Daniel Kim · Solid brass, pair", MetaText = "$110", Category = "Object", Kind = VelaMorphArtworkKind.Typographic, AspectRatio = 0.82 },
        new() { Title = "Hannah Walsh", Subtitle = "Chandler", DetailLine = "Chandler · Lagos", MetaText = "1 piece", Category = "Maker", Kind = VelaMorphArtworkKind.MeshGradient, AspectRatio = 0.94, MeshPalette = [Color.FromRgb(238, 108, 72), Color.FromRgb(94, 224, 118), Color.FromRgb(124, 206, 106), Color.FromRgb(220, 128, 92)] },
        new() { Title = "Walnut stool", Subtitle = "By Marcus Johnson", DetailLine = "Marcus Johnson · Black walnut", MetaText = "$390", Category = "Furniture", Kind = VelaMorphArtworkKind.Typographic, AspectRatio = 0.76 },
        new() { Title = "Dusk at Berlenga", Subtitle = "By Chloe Nguyen", DetailLine = "Chloe Nguyen · Archival pigment print", MetaText = "$120", Category = "Edition", Kind = VelaMorphArtworkKind.EditorialScene, SceneKey = "DuskBerlenga", AspectRatio = 0.96 },
        new() { Title = "Olivia Bennett", Subtitle = "Felter", DetailLine = "Felter · Mexico City", MetaText = "1 piece", Category = "Maker", Kind = VelaMorphArtworkKind.MeshGradient, AspectRatio = 0.72, MeshPalette = [Color.FromRgb(186, 174, 202), Color.FromRgb(162, 104, 246), Color.FromRgb(138, 96, 238), Color.FromRgb(176, 198, 146)] },
        new() { Title = "Ash glaze vase", Subtitle = "By Emma Collins", DetailLine = "Emma Collins · Wood-fired stoneware", MetaText = "$84", Category = "Ceramics", Kind = VelaMorphArtworkKind.Typographic, AspectRatio = 0.86 },
    ];

    [AvaloniaFact]
    public void SwitchingAcrossAllSixModes_RendersAndUpdatesHintsCleanly()
    {
        var previousReducedMotion = VelaMotionOptions.ReducedMotion;
        VelaMotionOptions.ReducedMotion = true;

        try
        {
            var collection = new VelaMorphCollection
            {
                ItemsSource = CreateTestItems(),
                StageHeight = 560,
                Margin = new Thickness(24),
            };

            var window = new Window
            {
                Width = 1140,
                Height = 680,
                Background = new SolidColorBrush(Color.FromRgb(251, 251, 251)),
                Content = collection,
            };

            window.Show();
            Dispatcher.UIThread.RunJobs();

            foreach (var mode in Enum.GetValues<VelaCollectionLayoutMode>())
            {
                collection.LayoutMode = mode;
                Dispatcher.UIThread.RunJobs();

                Assert.Equal(mode, collection.LayoutMode);
                Assert.False(string.IsNullOrWhiteSpace(collection.EffectiveHintText));
            }

            collection.LayoutMode = VelaCollectionLayoutMode.Carousel;
            Dispatcher.UIThread.RunJobs();
            Assert.True(collection.ShowDeckNavigation);

            var beforeFocus = collection.FocusedIndex;
            collection.StepFocus(1);
            Dispatcher.UIThread.RunJobs();
            Assert.NotEqual(beforeFocus, collection.FocusedIndex);

            window.Close();
        }
        finally
        {
            VelaMotionOptions.ReducedMotion = previousReducedMotion;
        }
    }

    [AvaloniaFact]
    public void OpenAndClosePreview_UpdatesStateAndSelectedItem()
    {
        var previousReducedMotion = VelaMotionOptions.ReducedMotion;
        VelaMotionOptions.ReducedMotion = true;

        try
        {
            var items = CreateTestItems();
            var collection = new VelaMorphCollection
            {
                ItemsSource = items,
                StageHeight = 460,
            };

            var window = new Window
            {
                Width = 960,
                Height = 600,
                Content = collection,
            };

            window.Show();
            Dispatcher.UIThread.RunJobs();

            Assert.False(collection.IsPreviewOpen);

            collection.OpenPreview(1);
            Dispatcher.UIThread.RunJobs();

            Assert.True(collection.IsPreviewOpen);
            Assert.Same(items[1], collection.SelectedItem);

            collection.StepFocus(1);
            Dispatcher.UIThread.RunJobs();
            Assert.Same(items[2], collection.SelectedItem);

            collection.ClosePreview();
            Dispatcher.UIThread.RunJobs();
            Assert.False(collection.IsPreviewOpen);

            window.Close();
        }
        finally
        {
            VelaMotionOptions.ReducedMotion = previousReducedMotion;
        }
    }
}
