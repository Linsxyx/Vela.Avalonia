using Vela.Avalonia.Tokens;

namespace Vela.Avalonia.Controls;

/// <summary>One resting height, measured from the content or relative to the host.</summary>
public readonly record struct VelaSheetDetent
{
    private readonly double _fraction;

    private VelaSheetDetent(double fraction) => _fraction = fraction;

    public static VelaSheetDetent Auto => default;

    public static VelaSheetDetent Fraction(double fraction)
    {
        if (!double.IsFinite(fraction) || fraction <= 0 || fraction > 1)
            throw new ArgumentOutOfRangeException(nameof(fraction), "A sheet fraction must be in (0, 1].");
        return new VelaSheetDetent(fraction);
    }

    internal double Resolve(double available, double measured)
        => _fraction == 0 ? Math.Min(measured, available) : available * _fraction;
}

/// <summary>Presentation and dismissal behavior for one modal sheet.</summary>
public sealed class VelaBottomSheetOptions
{
    public IReadOnlyList<VelaSheetDetent> Detents { get; init; } = [VelaSheetDetent.Auto];
    public int InitialDetentIndex { get; init; }
    public bool ShowDragHandle { get; init; } = true;
    public bool CloseOnBackdropClick { get; init; } = true;
    public bool IsDragDismissEnabled { get; init; } = true;
    public VelaSurfaceMaterial Material { get; init; } = VelaSurfaceMaterial.Solid;
}
