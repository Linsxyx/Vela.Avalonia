using Avalonia.Media;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Vela.Avalonia.Controls;
using Vela.Avalonia.Gallery.Localization;
using Vela.Avalonia.Gallery.Showcase;
using Vela.Avalonia.Tokens;

namespace Vela.Avalonia.Gallery.ViewModels;

public partial class ShowcaseViewModel : ViewModelBase
{
    public IReadOnlyList<VelaMorphItem> CollectionItems { get; } = CreateKilnAndLoomCollection();

    [ObservableProperty]
    public partial VelaCollectionLayoutMode CollectionLayoutMode { get; set; } = VelaCollectionLayoutMode.Grid;

    [ObservableProperty]
    public partial decimal PaymentAmount { get; set; } = 42.50m;

    [ObservableProperty]
    public partial decimal InitialBalance { get; set; } = 1284.10m;

    [ObservableProperty]
    public partial bool IsLooping { get; set; } = true;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(PlaybackSpeed))]
    public partial int SpeedIndex { get; set; } = 1;

    public double PlaybackSpeed => SpeedIndex switch
    {
        0 => 0.5,
        2 => 1.5,
        3 => 2.0,
        _ => 1.0,
    };

    [ObservableProperty]
    public partial int AmountPresetIndex { get; set; }

    // Glass Menu demo state
    [ObservableProperty]
    public partial bool IsFavorite { get; set; } = true;

    [ObservableProperty]
    public partial string GlassMenuStatus { get; set; } = "Added to favorites";

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(GlassTintLevel))]
    public partial int GlassTintIndex { get; set; } = 1;

    public VelaGlassTintLevel GlassTintLevel => GlassTintIndex switch
    {
        0 => VelaGlassTintLevel.None,
        2 => VelaGlassTintLevel.HighContrast,
        _ => VelaGlassTintLevel.Standard,
    };

    partial void OnAmountPresetIndexChanged(int value)
    {
        PaymentAmount = value switch
        {
            1 => 128.00m,
            2 => 1499.00m,
            _ => 42.50m,
        };
    }

    [RelayCommand]
    private void SelectAmountPreset(int index) => AmountPresetIndex = index;

    [RelayCommand]
    private void ToggleFavorite()
    {
        IsFavorite = !IsFavorite;
        GlassMenuStatus = IsFavorite
            ? Loc.Instance.Pick("Added to favorites", "已添加到收藏")
            : Loc.Instance.Pick("Removed from favorites", "已取消收藏");
    }

    [RelayCommand]
    private void RunGlassAction(string? action)
    {
        if (string.IsNullOrWhiteSpace(action))
            return;

        GlassMenuStatus = action;
    }

    private static IReadOnlyList<VelaMorphItem> CreateKilnAndLoomCollection() =>
    [
        new()
        {
            Title = "Travertine tray",
            Subtitle = "By Jasmine Brooks",
            DetailLine = "Jasmine Brooks · Honed travertine",
            MetaText = "$96",
            Category = "Object",
            AspectRatio = 1.0,
            Kind = VelaMorphArtworkKind.Typographic,
            Description = "Hand-carved from Italian vein-cut travertine with a soft honed finish and natural mineral pores.",
        },
        new()
        {
            Title = "Emma Collins",
            Subtitle = "Ceramicist",
            DetailLine = "Ceramicist · Portland",
            MetaText = "2 pieces",
            Category = "Maker",
            AspectRatio = 0.72,
            Kind = VelaMorphArtworkKind.MeshGradient,
            MeshPalette = [Color.FromRgb(126, 94, 232), Color.FromRgb(226, 114, 52), Color.FromRgb(108, 186, 128), Color.FromRgb(98, 170, 214)],
            Description = "Wood-fired stoneware and quiet tableware shaped in small seasonal batches in Portland, Oregon.",
        },
        new()
        {
            Title = "Opal table lamp",
            Subtitle = "By Daniel Kim",
            DetailLine = "Daniel Kim · Hand-blown glass",
            MetaText = "$248",
            Category = "Lighting",
            AspectRatio = 0.66,
            Kind = VelaMorphArtworkKind.EditorialScene,
            SceneKey = "OpalLamp",
            Description = "Mouth-blown milk glass dome resting on a monolithic matte cylinder for warm, diffused evening glow.",
        },
        new()
        {
            Title = "Sofia Ramirez",
            Subtitle = "Weaver",
            DetailLine = "Weaver · Oaxaca",
            MetaText = "2 pieces",
            Category = "Maker",
            AspectRatio = 0.68,
            Kind = VelaMorphArtworkKind.MeshGradient,
            MeshPalette = [Color.FromRgb(228, 188, 120), Color.FromRgb(56, 116, 236), Color.FromRgb(116, 152, 230), Color.FromRgb(236, 212, 118)],
            Description = "Pedal-loom textiles woven from raw undyed flax and mineral-washed natural fibers.",
        },
        new()
        {
            Title = "Stoneware mug pair",
            Subtitle = "By Emma Collins",
            DetailLine = "Emma Collins · Speckled stoneware",
            MetaText = "$58",
            Category = "Tableware",
            AspectRatio = 0.88,
            Kind = VelaMorphArtworkKind.Typographic,
            Description = "Wheel-thrown pair finished in toasted iron-speckled clay with satin bone interior glaze.",
        },
        new()
        {
            Title = "Ava Mitchell",
            Subtitle = "Glassblower",
            DetailLine = "Glassblower · Leeds",
            MetaText = "1 piece",
            Category = "Maker",
            AspectRatio = 0.84,
            Kind = VelaMorphArtworkKind.MeshGradient,
            MeshPalette = [Color.FromRgb(210, 236, 72), Color.FromRgb(248, 152, 86), Color.FromRgb(244, 194, 72), Color.FromRgb(180, 234, 88)],
            Description = "Thin-walled borosilicate vessels shaped off-hand without molds for crisp optical clarity.",
        },
        new()
        {
            Title = "Wool floor cushion",
            Subtitle = "By Olivia Bennett",
            DetailLine = "Olivia Bennett · Felted wool",
            MetaText = "$134",
            Category = "Textiles",
            AspectRatio = 0.96,
            Kind = VelaMorphArtworkKind.Typographic,
            Description = "Dense wet-felted highland wool floor cushion stitched with raw linen piping.",
        },
        new()
        {
            Title = "Oat linen throw",
            Subtitle = "By Sofia Ramirez",
            DetailLine = "Sofia Ramirez · Stonewashed linen",
            MetaText = "$186",
            Category = "Textiles",
            AspectRatio = 0.78,
            Kind = VelaMorphArtworkKind.EditorialScene,
            SceneKey = "LinenThrow",
            Description = "Generously proportioned heavyweight linen throw finished with hand-knotted selvedge fringe.",
        },
        new()
        {
            Title = "Marcus Johnson",
            Subtitle = "Woodworker",
            DetailLine = "Woodworker · Asheville",
            MetaText = "2 pieces",
            Category = "Maker",
            AspectRatio = 0.66,
            Kind = VelaMorphArtworkKind.MeshGradient,
            MeshPalette = [Color.FromRgb(76, 224, 156), Color.FromRgb(236, 108, 134), Color.FromRgb(232, 92, 186), Color.FromRgb(244, 118, 138)],
            Description = "Appalachian hardwood furniture and everyday utensils finished exclusively with cold-pressed linseed oil.",
        },
        new()
        {
            Title = "Oak serving board",
            Subtitle = "By Marcus Johnson",
            DetailLine = "Marcus Johnson · White oak, oiled",
            MetaText = "$72",
            Category = "Kitchen",
            AspectRatio = 1.06,
            Kind = VelaMorphArtworkKind.Typographic,
            Description = "Quarter-sawn white oak plank with chamfered underside grip and food-safe beeswax balm.",
        },
        new()
        {
            Title = "Jasmine Brooks",
            Subtitle = "Stonemason",
            DetailLine = "Stonemason · Glasgow",
            MetaText = "1 piece",
            Category = "Maker",
            AspectRatio = 0.80,
            Kind = VelaMorphArtworkKind.MeshGradient,
            MeshPalette = [Color.FromRgb(124, 222, 136), Color.FromRgb(226, 98, 228), Color.FromRgb(242, 116, 212), Color.FromRgb(160, 220, 174)],
            Description = "Architectural stone vessels carved from reclaimed quarry offcuts in Glasgow.",
        },
        new()
        {
            Title = "Oak lounge chair",
            Subtitle = "By Ryan Sullivan",
            DetailLine = "Ryan Sullivan · Woven seat and oak",
            MetaText = "$1,240",
            Category = "Furniture",
            AspectRatio = 0.72,
            Kind = VelaMorphArtworkKind.EditorialScene,
            SceneKey = "OakChair",
            Description = "Low-slung solid oak lounge frame paired with hand-laced Danish paper cord seating.",
        },
        new()
        {
            Title = "Ryan Sullivan",
            Subtitle = "Upholsterer",
            DetailLine = "Upholsterer · Copenhagen",
            MetaText = "1 piece",
            Category = "Maker",
            AspectRatio = 0.92,
            Kind = VelaMorphArtworkKind.MeshGradient,
            MeshPalette = [Color.FromRgb(64, 232, 206), Color.FromRgb(246, 98, 146), Color.FromRgb(236, 90, 176), Color.FromRgb(122, 216, 218)],
            Description = "Joinery-led seating combining Scandinavian cord weaving with tactile natural textiles.",
        },
        new()
        {
            Title = "Beeswax taper pair",
            Subtitle = "By Hannah Walsh",
            DetailLine = "Hannah Walsh · Pure beeswax",
            MetaText = "$24",
            Category = "Home",
            AspectRatio = 0.74,
            Kind = VelaMorphArtworkKind.Typographic,
            Description = "Hand-dipped unfiltered apiary beeswax tapers with subtle honey aroma and clean braided cotton wicks.",
        },
        new()
        {
            Title = "Daniel Kim",
            Subtitle = "Metalworker",
            DetailLine = "Metalworker · Milan",
            MetaText = "2 pieces",
            Category = "Maker",
            AspectRatio = 0.90,
            Kind = VelaMorphArtworkKind.MeshGradient,
            MeshPalette = [Color.FromRgb(218, 152, 118), Color.FromRgb(236, 108, 102), Color.FromRgb(68, 226, 216), Color.FromRgb(78, 214, 202)],
            Description = "Precision-milled brass hardware and lighting balancing industrial geometry with warm patina.",
        },
        new()
        {
            Title = "Linen napkin set",
            Subtitle = "By Sofia Ramirez",
            DetailLine = "Sofia Ramirez · Washed linen, set of 4",
            MetaText = "$42",
            Category = "Tableware",
            AspectRatio = 1.04,
            Kind = VelaMorphArtworkKind.Typographic,
            Description = "Four mitered-corner dining napkins pre-washed for effortless drape from day one.",
        },
        new()
        {
            Title = "Night carafe set",
            Subtitle = "By Ava Mitchell",
            DetailLine = "Ava Mitchell · Mouth-blown glass",
            MetaText = "$64",
            Category = "Glassware",
            AspectRatio = 1.25,
            Kind = VelaMorphArtworkKind.EditorialScene,
            SceneKey = "NightCarafe",
            Description = "Bedside water carafe with a nesting drinking tumbler that doubles as a dust cover.",
        },
        new()
        {
            Title = "Chloe Nguyen",
            Subtitle = "Photographer",
            DetailLine = "Photographer · Lisbon",
            MetaText = "1 piece",
            Category = "Maker",
            AspectRatio = 0.80,
            Kind = VelaMorphArtworkKind.MeshGradient,
            MeshPalette = [Color.FromRgb(126, 94, 232), Color.FromRgb(102, 236, 62), Color.FromRgb(152, 212, 92), Color.FromRgb(142, 198, 134)],
            Description = "Medium-format coastal studies printed in small signed editions on cotton rag paper.",
        },
        new()
        {
            Title = "Brass bookends",
            Subtitle = "By Daniel Kim",
            DetailLine = "Daniel Kim · Solid brass, pair",
            MetaText = "$110",
            Category = "Object",
            AspectRatio = 0.82,
            Kind = VelaMorphArtworkKind.Typographic,
            Description = "Unlacquered architectural brass blocks cut from solid bar stock that darken gracefully over time.",
        },
        new()
        {
            Title = "Hannah Walsh",
            Subtitle = "Chandler",
            DetailLine = "Chandler · Lagos",
            MetaText = "1 piece",
            Category = "Maker",
            AspectRatio = 0.94,
            Kind = VelaMorphArtworkKind.MeshGradient,
            MeshPalette = [Color.FromRgb(238, 108, 72), Color.FromRgb(94, 224, 118), Color.FromRgb(124, 206, 106), Color.FromRgb(220, 128, 92)],
            Description = "Small-batch botanical wax candles poured with natural mineral pigments.",
        },
        new()
        {
            Title = "Walnut stool",
            Subtitle = "By Marcus Johnson",
            DetailLine = "Marcus Johnson · Black walnut",
            MetaText = "$390",
            Category = "Furniture",
            AspectRatio = 0.76,
            Kind = VelaMorphArtworkKind.Typographic,
            Description = "Wedged mortise-and-tenon side stool sculpted from kiln-dried American black walnut.",
        },
        new()
        {
            Title = "Dusk at Berlenga",
            Subtitle = "By Chloe Nguyen",
            DetailLine = "Chloe Nguyen · Archival pigment print",
            MetaText = "$120",
            Category = "Edition",
            AspectRatio = 0.96,
            Kind = VelaMorphArtworkKind.EditorialScene,
            SceneKey = "DuskBerlenga",
            Description = "Signed archival pigment print capturing last Atlantic light across the Berlenga horizon.",
        },
        new()
        {
            Title = "Olivia Bennett",
            Subtitle = "Felter",
            DetailLine = "Felter · Mexico City",
            MetaText = "1 piece",
            Category = "Maker",
            AspectRatio = 0.72,
            Kind = VelaMorphArtworkKind.MeshGradient,
            MeshPalette = [Color.FromRgb(186, 174, 202), Color.FromRgb(162, 104, 246), Color.FromRgb(138, 96, 238), Color.FromRgb(176, 198, 146)],
            Description = "Sculptural wool seating and acoustic wall pieces felted by hand using natural spring water.",
        },
        new()
        {
            Title = "Ash glaze vase",
            Subtitle = "By Emma Collins",
            DetailLine = "Emma Collins · Wood-fired stoneware",
            MetaText = "$84",
            Category = "Ceramics",
            AspectRatio = 0.86,
            Kind = VelaMorphArtworkKind.Typographic,
            Description = "Narrow-necked bud vase coated in natural pine-ash glaze fired to cone 10.",
        },
    ];
}
