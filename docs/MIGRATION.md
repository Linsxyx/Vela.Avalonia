# Vela.Avalonia v0.1 → v0.2 Migration Guide

This guide documents all breaking architectural changes introduced in **Vela.Avalonia 0.2.0** as part of the v0.2 cleanup: moving demo controls out of the core package, consolidating base controls onto native Avalonia `ControlTheme`s, extracting reusable motion primitives, and splitting the library into five focused packages.

## 1. Package Split (5 Focused NuGet Packages)

| Package | Dependencies | Contents |
| --- | --- | --- |
| `Vela.Avalonia` | `Avalonia` (zero `Avalonia.Skia` dependency) | Design tokens, motion primitives (`VelaMotion`), native `ControlTheme`s, core composite controls (`VelaNavigationView`, `VelaCommandPalette`, `VelaDialogHost`, `VelaDrawerHost`, `VelaToastHost`, `VelaColorPicker`, `VelaWindow`, etc.) |
| `Vela.Avalonia.Data` | `Vela.Avalonia` | `VelaDataGrid`, `VelaTreeView`, `VelaTreeTable`, `VelaDragList`, data primitives (`<velaData:VelaDataTheme />`) |
| `Vela.Avalonia.Glass` | `Vela.Avalonia`, `Avalonia.Skia` | `VelaLiquidGlass`, `VelaGlassCard`, `VelaGlassMenu`, `VelaShaderBackground`, `VelaShaderEffect`, optical surface provider (`<velaGlass:VelaGlassTheme />`) |
| `Vela.Avalonia.Desktop` | `Vela.Avalonia`, `Avalonia.Skia` | `VelaTrayIcon`, Win32/macOS native tray interop, tray flyout |
| `Vela.Avalonia.Charts` | `Vela.Avalonia`, `Avalonia.Skia` | `VelaLineChart`, `VelaBarChart`, `VelaDonutChart`, `VelaSparkline`, `VelaGauge`, `VelaActivityHeatmap` |

### Theme Registration

`FluentTheme` is no longer required as a base layer, and runtime `[Flags] VelaThemeModules` has been removed in favor of explicit package themes:

```xml
<Application.Styles>
  <vela:VelaTheme Accent="Violet" />
  <!-- Optional packages -->
  <velaData:VelaDataTheme />
  <velaGlass:VelaGlassTheme />
</Application.Styles>
```

## 2. Demo Controls Moved to Gallery Showcase

The following showcase/demo controls were removed from the `Vela.Avalonia` NuGet package and moved into `samples/Vela.Avalonia.Gallery.Shared/Showcase` (`namespace Vela.Avalonia.Gallery.Showcase`):

- `VelaPaymentFlow` (and `VelaPaymentFlowTimeline`, `VelaPaymentFlowSnapshot`)
- `VelaMorphCollection` (and `VelaMorphLayoutEngine`, `VelaMorphArtwork`)
- `VelaConfirmMorph`
- `VelaHoldToConfirm`

> Note: `VelaMorphSlotPanel` remains in `Vela.Avalonia` as a general-purpose layout/motion primitive.

## 3. Native Avalonia `ControlTheme` Replacements

Redundant `Vela*` wrappers around built-in Avalonia controls have been replaced with native `ControlTheme`s, CSS-like `Classes`, and attached properties (`VelaAssist`, `VelaListAssist`, `VelaMotion`):

| Removed v0.1 Control | v0.2 Replacement |
| --- | --- |
| `<vela:VelaButton Variant="Primary" Size="Medium" IsLoading="..." />` | `<Button Classes="primary" vela:VelaAssist.IsLoading="..." />` (`Classes="primary\|secondary\|ghost\|danger sm\|md\|lg"`) |
| `<vela:VelaInput Label="..." Description="..." ErrorMessage="..." IsClearable="True" />` | `<TextBox vela:VelaAssist.Label="..." vela:VelaAssist.Description="..." vela:VelaAssist.ErrorMessage="..." vela:VelaAssist.IsClearable="True" />` |
| `<vela:VelaCheckBox Content="..." Description="..." />` | `<CheckBox Content="..." vela:VelaAssist.Description="..." />` |
| `<vela:VelaSwitch Content="..." IsChecked="True" />` | `<ToggleSwitch Content="..." IsChecked="True" />` |
| `<vela:VelaSelect Label="..." Description="..." Size="Medium" />` | `<ComboBox vela:VelaAssist.Label="..." vela:VelaAssist.Description="..." />` |
| `<vela:VelaListBox Variant="Card" Density="Compact" />` / `VelaListBoxItem` | `<ListBox vela:VelaListAssist.Variant="Card" vela:VelaListAssist.Density="Compact" />` / `ListBoxItem` |
| `<vela:VelaRadioCards />` / `VelaRadioCardItem` | `<ListBox Theme="{StaticResource VelaRadioCardsListBoxTheme}" />` / `ListBoxItem` |
| `<vela:VelaTabs Variant="Pill" />` / `VelaTabItem` | `<TabControl Classes="pill" />` / `TabItem` (combine with `VelaPageDeck` when KeepAlive/LRU page caching is needed) |

## 4. Reusable Motion Primitives & Surface Extensibility

- Spring behaviors extracted to `Vela.Avalonia.Motion`:
  - `VelaMotion.PressScaleEnabled`
  - `VelaMotion.RotateAngle`
  - `VelaMotion.SwitchThumbEnabled`
  - `SpringGlideTrack` / `SpringPresenceController`
- Optical glass surfaces decoupled via `IVelaSurfaceProvider` / `VelaSurfaceRegistry`. When `Vela.Avalonia.Glass` is not installed, requesting `VelaSurfaceMaterial.LiquidGlass` or `GlassCard` gracefully falls back to native `Frosted` or `Solid`.
