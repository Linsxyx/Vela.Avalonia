using System.Collections.ObjectModel;
using System.Collections.Specialized;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Controls.Metadata;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Styling;
using Vela.Avalonia.Motion;
using Vela.Avalonia.Primitives;

namespace Vela.Avalonia.Controls;

/// <summary>
/// Port of Arc UI's TagInput:
/// - Type text and press Enter or Comma to create removable pill tags
/// - Press Backspace on an empty input to remove the last tag
/// - Spring pop-in on newly created tags, duplicate prevention, optional MaxTags cap
/// </summary>
[PseudoClasses(":focused")]
[TemplatePart("PART_Shell", typeof(Border))]
[TemplatePart("PART_WrapHost", typeof(WrapPanel))]
public class VelaTagInput : TemplatedControl
{
    public static readonly StyledProperty<string?> LabelProperty =
        AvaloniaProperty.Register<VelaTagInput, string?>(nameof(Label));

    public static readonly StyledProperty<string?> DescriptionProperty =
        AvaloniaProperty.Register<VelaTagInput, string?>(nameof(Description));

    public static readonly StyledProperty<string?> PlaceholderTextProperty =
        AvaloniaProperty.Register<VelaTagInput, string?>(nameof(PlaceholderText), "Add tag and press Enter...");

    public static readonly StyledProperty<int> MaxTagsProperty =
        AvaloniaProperty.Register<VelaTagInput, int>(nameof(MaxTags), 20);

    public string? Label { get => GetValue(LabelProperty); set => SetValue(LabelProperty, value); }
    public string? Description { get => GetValue(DescriptionProperty); set => SetValue(DescriptionProperty, value); }
    public string? PlaceholderText { get => GetValue(PlaceholderTextProperty); set => SetValue(PlaceholderTextProperty, value); }
    public int MaxTags { get => GetValue(MaxTagsProperty); set => SetValue(MaxTagsProperty, Math.Max(1, value)); }

    public ObservableCollection<string> Tags { get; } = new();

    protected override Type StyleKeyOverride => typeof(VelaTagInput);

    private WrapPanel? _wrapHost;
    private TextBox? _entryBox;
    private Border? _shell;
    private bool _shellHandlersAttached;
    private readonly List<AnimatedTagPill> _pills = new();

    static VelaTagInput()
    {
        PlaceholderTextProperty.Changed.AddClassHandler<VelaTagInput>((c, _) => c.SyncEntryPlaceholder());
    }

    public VelaTagInput()
    {
        Tags.CollectionChanged += OnTagsCollectionChanged;
    }

    protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
    {
        base.OnApplyTemplate(e);

        DetachShellHandlers();
        DetachHostChildren();

        _wrapHost = e.NameScope.Find<WrapPanel>("PART_WrapHost");
        _shell = e.NameScope.Find<Border>("PART_Shell");

        AttachShellHandlers();

        EnsureEntryBox();
        MountHostChildren(animateLast: false);
    }

    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        AttachShellHandlers();
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnDetachedFromVisualTree(e);
        DetachShellHandlers();
    }

    private void AttachShellHandlers()
    {
        if (_shellHandlersAttached || _shell is null)
            return;

        _shell.PointerPressed += OnShellPointerPressed;
        _shellHandlersAttached = true;
    }

    private void DetachShellHandlers()
    {
        if (!_shellHandlersAttached || _shell is null)
        {
            _shellHandlersAttached = false;
            return;
        }

        _shell.PointerPressed -= OnShellPointerPressed;
        _shellHandlersAttached = false;
    }

    private void DetachHostChildren()
    {
        if (_wrapHost is not null)
            _wrapHost.Children.Clear();
        _pills.Clear();
    }

    private void EnsureEntryBox()
    {
        if (_entryBox is not null) return;
        _entryBox = new TextBox
        {
            MinWidth = 110,
            Height = 28,
            FontSize = 13.5,
            VerticalAlignment = VerticalAlignment.Center,
            PlaceholderText = PlaceholderText,
        };
        if (this.TryFindResource("VelaBareTextBoxTheme", ActualThemeVariant, out var res) && res is ControlTheme ct)
            _entryBox.Theme = ct;

        _entryBox.AddHandler(KeyDownEvent, OnEntryKeyDown, RoutingStrategies.Tunnel);
        _entryBox.GotFocus += (_, _) => PseudoClasses.Set(":focused", true);
        _entryBox.LostFocus += (_, _) =>
        {
            PseudoClasses.Set(":focused", false);
            TryCommitPendingText();
        };
    }

    private void OnShellPointerPressed(object? sender, PointerPressedEventArgs e)
    {
        _entryBox?.Focus();
    }

    private void OnEntryKeyDown(object? sender, KeyEventArgs e)
    {
        if (_entryBox is null) return;
        if (VelaImeHelper.IsComposing(_entryBox) || VelaImeHelper.IsComposing(e))
            return;

        if (e.Key is Key.Enter or Key.OemComma)
        {
            TryCommitPendingText();
            e.Handled = true;
        }
        else if (e.Key == Key.Back && string.IsNullOrEmpty(_entryBox.Text) && Tags.Count > 0)
        {
            Tags.RemoveAt(Tags.Count - 1);
            e.Handled = true;
        }
    }

    private void TryCommitPendingText()
    {
        if (_entryBox is null) return;
        var raw = _entryBox.Text?.Trim().TrimEnd(',');
        if (string.IsNullOrWhiteSpace(raw))
        {
            _entryBox.Text = string.Empty;
            return;
        }

        if (Tags.Count < MaxTags && !Tags.Contains(raw, StringComparer.OrdinalIgnoreCase))
            Tags.Add(raw);

        _entryBox.Text = string.Empty;
    }

    private void OnTagsCollectionChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        if (_wrapHost is null)
            return;

        EnsureEntryBox();
        EnsureEntryBoxMounted();

        switch (e.Action)
        {
            case NotifyCollectionChangedAction.Add when e.NewItems is not null:
            {
                var insertAt = e.NewStartingIndex >= 0 && e.NewStartingIndex <= _pills.Count
                    ? e.NewStartingIndex
                    : _pills.Count;

                var offset = 0;
                for (var i = 0; i < e.NewItems.Count; i++)
                {
                    if (e.NewItems[i] is not string tag)
                        continue;

                    var pill = CreatePill(tag, animateIn: true);
                    _pills.Insert(insertAt + offset, pill);
                    _wrapHost.Children.Insert(insertAt + offset, pill);
                    offset++;
                }

                break;
            }

            case NotifyCollectionChangedAction.Remove when e.OldItems is not null && e.OldStartingIndex >= 0:
            {
                for (var i = 0; i < e.OldItems.Count; i++)
                {
                    var idx = e.OldStartingIndex;
                    if (idx < 0 || idx >= _pills.Count)
                        break;

                    var pill = _pills[idx];
                    _pills.RemoveAt(idx);
                    _wrapHost.Children.Remove(pill);
                }

                break;
            }

            case NotifyCollectionChangedAction.Replace when e.NewItems is not null && e.OldStartingIndex >= 0:
            {
                for (var i = 0; i < e.NewItems.Count; i++)
                {
                    var idx = e.OldStartingIndex + i;
                    if (idx < 0 || idx >= _pills.Count || e.NewItems[i] is not string nextTag)
                        continue;

                    _pills[idx].UpdateTag(nextTag);
                }

                break;
            }

            case NotifyCollectionChangedAction.Move when e.OldStartingIndex >= 0 && e.NewStartingIndex >= 0 && e.OldItems is { Count: 1 }:
            {
                if (e.OldStartingIndex < _pills.Count && e.NewStartingIndex < _pills.Count)
                {
                    var pill = _pills[e.OldStartingIndex];
                    _pills.RemoveAt(e.OldStartingIndex);
                    _pills.Insert(e.NewStartingIndex, pill);

                    var currentHostIndex = _wrapHost.Children.IndexOf(pill);
                    if (currentHostIndex >= 0 && currentHostIndex != e.NewStartingIndex)
                        _wrapHost.Children.Move(currentHostIndex, e.NewStartingIndex);
                }

                break;
            }

            default:
            {
                ResetPillsPreservingEntryBox();
                break;
            }
        }

        SyncEntryPlaceholder();
    }

    private void MountHostChildren(bool animateLast)
    {
        if (_wrapHost is null)
            return;

        EnsureEntryBox();
        _wrapHost.Children.Clear();
        _pills.Clear();

        for (var i = 0; i < Tags.Count; i++)
        {
            var pill = CreatePill(Tags[i], animateIn: animateLast && i == Tags.Count - 1);
            _pills.Add(pill);
            _wrapHost.Children.Add(pill);
        }

        EnsureEntryBoxMounted();
        SyncEntryPlaceholder();
    }

    private void ResetPillsPreservingEntryBox()
    {
        if (_wrapHost is null)
            return;

        for (var i = 0; i < _pills.Count; i++)
            _wrapHost.Children.Remove(_pills[i]);
        _pills.Clear();

        for (var i = 0; i < Tags.Count; i++)
        {
            var pill = CreatePill(Tags[i], animateIn: false);
            _pills.Add(pill);
            _wrapHost.Children.Insert(i, pill);
        }

        EnsureEntryBoxMounted();
    }

    private void EnsureEntryBoxMounted()
    {
        if (_wrapHost is null || _entryBox is null)
            return;

        if (!ReferenceEquals(_entryBox.Parent, _wrapHost))
        {
            if (_entryBox.Parent is Panel oldPanel)
                oldPanel.Children.Remove(_entryBox);
            _wrapHost.Children.Add(_entryBox);
        }
    }

    private void SyncEntryPlaceholder()
    {
        if (_entryBox is not null)
            _entryBox.PlaceholderText = Tags.Count == 0 ? PlaceholderText : "Add more...";
    }

    private AnimatedTagPill CreatePill(string tag, bool animateIn) =>
        new(tag, RemovePill, animateIn);

    private void RemovePill(AnimatedTagPill pill)
    {
        var idx = _pills.IndexOf(pill);
        if (idx >= 0 && idx < Tags.Count)
            Tags.RemoveAt(idx);
        else
            Tags.Remove(pill.TagText);
    }

    private sealed class AnimatedTagPill : Border
    {
        private readonly SpringChannel _scale = new(0.86, VelaMotionTokens.Springs.Snappy);
        private readonly SpringChannel _opacity = new(0.0, VelaMotionTokens.Springs.Snappy);
        private readonly SpringRunner _runner;
        private readonly ScaleTransform _scaleTransform = new(1.0, 1.0);
        private readonly TextBlock _label;
        private readonly Button _closeBtn;
        private readonly bool _animateIn;
        private bool _hasEntered;

        public string TagText { get; private set; }

        public AnimatedTagPill(string text, Action<AnimatedTagPill> onRemove, bool animateIn)
        {
            TagText = text;
            _animateIn = animateIn;
            _runner = new SpringRunner(this, OnTick);

            Height = 28;
            CornerRadius = new CornerRadius(999);
            BorderThickness = new Thickness(1);
            Padding = new Thickness(10, 0, 4, 0);
            RenderTransformOrigin = RelativePoint.Center;
            RenderTransform = _scaleTransform;

            this[!BackgroundProperty] = VelaResourceBinding.Create("VelaSurfaceMutedBrush");
            this[!BorderBrushProperty] = VelaResourceBinding.Create("VelaBorderBrush");

            _closeBtn = new Button
            {
                Width = 20,
                Height = 20,
                CornerRadius = new CornerRadius(999),
                Focusable = false,
                Content = new PathIcon
                {
                    Width = 10,
                    Height = 10,
                    [!PathIcon.DataProperty] = VelaResourceBinding.Create("VelaIconClose"),
                    [!PathIcon.ForegroundProperty] = VelaResourceBinding.Create("VelaTextSecondaryBrush"),
                },
            };
            AutomationProperties.SetName(_closeBtn, $"Remove {text}");
            _closeBtn[!ThemeProperty] = VelaResourceBinding.Create("VelaIconButtonTheme");
            _closeBtn.Click += (_, _) => onRemove(this);

            _label = new TextBlock
            {
                Text = text,
                FontSize = 13,
                FontWeight = FontWeight.Medium,
                VerticalAlignment = VerticalAlignment.Center,
                [!TextBlock.ForegroundProperty] = VelaResourceBinding.Create("VelaForegroundBrush"),
            };

            Child = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                Spacing = 4,
                VerticalAlignment = VerticalAlignment.Center,
                Children = { _label, _closeBtn },
            };
        }

        public void UpdateTag(string text)
        {
            TagText = text;
            _label.Text = text;
            AutomationProperties.SetName(_closeBtn, $"Remove {text}");
        }

        protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
        {
            base.OnAttachedToVisualTree(e);
            if (_hasEntered || !_animateIn || VelaMotion.IsReducedMotionEffective(this))
            {
                _hasEntered = true;
                _scale.Jump(1.0);
                _opacity.Jump(1.0);
                ApplyVisuals();
                return;
            }

            _hasEntered = true;
            _scale.Jump(0.86);
            _opacity.Jump(0.0);
            ApplyVisuals();
            _scale.SetTarget(1.0, VelaMotionTokens.Springs.Snappy);
            _opacity.SetTarget(1.0, VelaMotionTokens.Springs.Snappy);
            _runner.Wake();
        }

        protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
        {
            base.OnDetachedFromVisualTree(e);
            _runner.Stop();
        }

        private bool OnTick(double dt)
        {
            var active = _scale.Step(dt) | _opacity.Step(dt);
            ApplyVisuals();
            return active;
        }

        private void ApplyVisuals()
        {
            var s = Math.Max(0.5, _scale.Value);
            _scaleTransform.ScaleX = s;
            _scaleTransform.ScaleY = s;
            Opacity = Math.Clamp(_opacity.Value, 0.0, 1.0);
        }
    }
}
