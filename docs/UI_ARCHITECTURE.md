# Vela.Avalonia UI Architecture and Control Discipline

Read this reference before creating or modifying controls, `ControlTheme`s, motion primitives, glass/Skia renderers, or headless UI tests.

## 1. Standalone Theme and Control Boundaries

- `VelaTheme` is standalone and must never require `FluentTheme` or `SimpleTheme`. Optional package themes (`VelaDataTheme`, `VelaGlassTheme`, `VelaMobileTheme`) layer cleanly on top of `VelaTheme`.
- Define each templated control's `ControlTheme` in its own `ResourceDictionary` keyed by `x:Key="{x:Type ...}"` and override `StyleKeyOverride` on the control class.
- Expose core control inputs via strongly typed `StyledProperty` or `DirectProperty` rather than relying on an ambiguous `DataContext`. Continue using `DataContext` naturally inside templates and `ItemsControl` scopes.
- Keep AXAML for templates, styling, and visual composition; use pure C# for layout panels, physics/motion runners, and custom Skia drawing.
- Declare `[PseudoClasses(...)]` on every control that toggles pseudo-classes, declare `[TemplatePart("PART_...", typeof(...))]` for all template parts looked up via `NameScope.Find`, and set `AutomationProperties.Name` on built-in icon-only buttons.
- **Template selector scoping**:
  - Inside a `ControlTheme`, `/template/` selectors match only elements whose `TemplatedParent` is that themed control.
  - For nested template buttons (e.g., `VelaAccordionItem`, `VelaMenuBarItem`), extract a dedicated `ControlTheme` instead of an inline `<Button.Template>` so reduced-motion selectors work cleanly without leaking styles into user content or inheriting default `Button` chrome.
  - For dynamically added C# children inside a template panel (`TemplatedParent == null`, e.g., `VelaTableHeaderCell` inside `PART_HeaderPanel`), attach styles on the host panel (`<StackPanel.Styles>`) and ensure custom `Border`/control subclasses set `StyleKeyOverride` when targeted by base type selectors.
- **Preserve caller bindings**: Never overwrite caller-owned child properties (`IsVisible`, `Opacity`, `Height`, `Transitions`) via `LocalValue` when temporary visual suppression or animation is needed. Use template-owned wrapper containers or `SetValue(..., BindingPriority.Animation)` with deterministic `Dispose()` restoration.

## 2. Visual-Tree Lifecycle, Symmetry, and Leak Prevention

- **Strict Attach / Detach Symmetry**: Any handler unsubscribed in `OnDetachedFromVisualTree` (template button `Click`, track pointer handlers, inner `ScrollViewer.ScrollChanged`, `INotifyCollectionChanged` listeners, global/static events) MUST be idempotently re-attached in `OnAttachedToVisualTree`. Controls detached and reattached via `TabControl`, `VelaPageDeck` caching, or reparenting do **not** re-run `OnApplyTemplate`.
- **Template Re-application Safety**: `OnApplyTemplate` must detach handlers from any previously cached template parts before binding new ones and must tolerate template re-application without throwing "already has a visual/logical parent" errors.
- **Zero-Leak Subscriptions**: Always unsubscribe static/global events (`VelaTheme.AccentChanged`, `VelaMotionOptions.ReducedMotionChanged`, `VelaAppLifecycle`, `TopLevel`/`Window` events) on detach, or use weak references (`ConditionalWeakTable` / `WeakReference`). Verify new controls and overlays with `HeadlessLeakVerifier.AssertCollected`.
- **Background and Ancestor Visibility Suspension**:
  - Infinite shimmer/indeterminate animations, `RequestAnimationFrame` loops, GPU backdrop blur caches (`IVelaBackdropCacheOwner` / `VelaBackdropCacheHelper`), and `CompositionCustomVisual` shaders must pause immediately when the app/window is suspended or hidden, when any visual ancestor sets `IsVisible = false`, or when scrolled out of the effective viewport.
  - Use `VelaTopLevelSuspension.Subscribe(...)` for app backgrounding / window hide / window minimize, and `VelaEffectiveVisibility.Subscribe(...)` for ancestor `IsVisible` tracking (pure public Avalonia API, NativeAOT-safe).

## 3. Motion and `ReducedMotion` Discipline

- **Single Effective Check in C#**: Always check `VelaMotion.IsReducedMotionEffective(element)` instead of raw `VelaMotionOptions.ReducedMotion` in controls, helpers, and renderers so both global accessibility (`VelaMotionOptions.ReducedMotion = true`) and local subtree overrides (`motion:VelaMotion.IsReducedMotion="True"`) work consistently across all packages.
- **Style-Gated XAML Transitions Only**:
  - Never place `<Transitions>` inline on a template element (`LocalValue` priority cannot be cleared by style selectors).
  - Always gate transitions inside `<Style Selector="^[(motion|VelaMotion.IsReducedMotion)=False] ...">` (or `<Style Selector="...[ (motion|VelaMotion.IsReducedMotion)=False ]">` on host-panel styles), using `motion:VelaBrushTransition` for brush properties so `VelaMotionOptions.EnableBrushTransitions` composes cleanly with `IsReducedMotion`.
- **Decoration vs Business Value**: Animate visual transforms (`RenderTransform`, `Opacity`) and dedicated spring channels via `SpringRunner`; never animate discrete business values (`Slider.Value`, `SelectedIndex`) for visual polish, and ensure `SpringRunner` stops completely at rest.
- **Reduced-Motion Behavior**:
  - Eliminate spatial movement, scaling, rotation, overshoot, and layout-size interpolation; apply final visual state and completion/cleanup callbacks synchronously.
  - Freeze infinite decorative/ambient animations (shaders, shimmer pulses, showcase previews) on a calm, informative static frame (use `GalleryPreviewPlaybackController` / `IGalleryPreview` for gallery demos).
  - Keep functional indeterminate busy indicators (`VelaSpinnerRing`, `VelaProgress:indeterminate`) calm or visibly active only while attached and effectively visible.

## 4. Text Input, IME Preedit, and Validation

- **IME Preedit Watermark Rule**: Every `TextBox` template (including `VelaBareTextBoxTheme` and any custom input theme) MUST bind `PART_Watermark.IsVisible` via `MultiBinding(BoolConverters.And)` on both `PART_TextPresenter.PreeditText` and `TemplatedParent.Text` using `StringConverters.IsNullOrEmpty`, preventing uncommitted CJK composition text from overlapping placeholder text.
- **IME Keyboard Interception Guard**: Composite inputs hosting an inner `TextBox` (`VelaTagInput`, `VelaComboBox`, `VelaCommandPalette`, `VelaScrubInput`, `VelaColorPicker`, `VelaDockBar`) MUST check `VelaImeHelper.IsComposing(...)` before consuming `Enter`, `Backspace`, `Escape`, or delimiter keys.
- **Native Validation Compatibility**: Standard form input themes (`TextBox`, `ComboBox`, etc.) wrap the input chrome in `<DataValidationErrors Focusable="False">` and style `:error` consistently alongside `VelaAssist.ErrorMessage` / `.error`.

## 5. Layout, Stability, and Skia / Glass Rendering

- **Simplest Panel Rule**: Prefer `Panel` for stacked overlay slots and `DockPanel` for fixed chrome + fill child; reserve `Grid` for aligned rows or columns.
- **Stable Control Identity**: Avoid clearing and rebuilding entire child trees (`Children.Clear()`) on minor state or single-item changes when incremental updates or container pooling preserve focus, bindings, and animations cleanly.
- **Virtualization Hygiene**: Never attach per-row `BrushTransition` animations to virtualized list/grid row templates so container recycling stays jank-free.
- **Skia and Compositor Safety**:
  - Guard custom `ICustomDrawOperation` and `CompositionCustomVisualHandler` draws on `lease.CurrentOpacity > MinOpacity` and non-empty bounds.
  - Intersect snapshot regions with `canvas.DeviceClipBounds` to avoid sampling stale pixels outside partial dirty-rect updates.
  - Clamp blur/bevel radii on CPU software fallback (`lease.GrContext is null`).
  - Release native `SKPaint` / `SKShader` / `SKRuntimeEffectUniforms` resources deterministically on detach and suspension, and avoid `RenderClipIntersects(GetRenderBounds())` on Avalonia 12.2 `CompositionCustomVisualHandler` (where transformed clip coordinates are root-relative).
