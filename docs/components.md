# Component catalog · 组件目录

[English overview](../README.md) · [中文说明](../README.zh-CN.md) · [Interactive gallery](https://linsxyx.github.io/Vela.Avalonia/)

The catalog follows the current source tree. The gallery links open working XAML examples; their adjacent `.axaml.cs` files and [view models](../samples/Vela.Avalonia.Gallery.Shared/ViewModels) contain the associated behavior.

本目录以当前源码为准。示例链接指向 Gallery 的 XAML，交互逻辑位于同名 `.axaml.cs` 文件和对应的 ViewModel 中。

## Window and navigation · 窗口与导航

| Components | Purpose / 用途 | Example |
| --- | --- | --- |
| `VelaWindow`, `VelaTrayIcon` | Optional window chrome and system-tray integration / 可选窗口外壳与托盘集成 | [Window](../samples/Vela.Avalonia.Gallery.Shared/MainWindow.axaml), [tray](../samples/Vela.Avalonia.Gallery.Shared/Views/SystemTrayPage.axaml) |
| `VelaNavigationView`, `VelaNavItem`, `VelaNavSectionHeader` | Hierarchical application navigation / 层级应用导航 | [MainView](../samples/Vela.Avalonia.Gallery.Shared/MainView.axaml) |
| `VelaPageDeck`, `IVelaNavigationAware` | Page caching and activation callbacks / 页面缓存与激活回调 | [Page factory](../samples/Vela.Avalonia.Gallery.Shared/MainView.axaml.cs), [lifecycle](../samples/Vela.Avalonia.Gallery.Shared/Views/HeavyStressPage.cs) |
| `VelaTabs`, `VelaTabItem`, `VelaBreadcrumb`, `VelaPagination`, `VelaStepper` | Tabs, location, paging, and progress through steps / 标签、路径、分页与步骤 | [Layout](../samples/Vela.Avalonia.Gallery.Shared/Views/LayoutPage.axaml) |
| `VelaDockBar`, `VelaDockItem`, `VelaFloatingBar` | Compact navigation and floating actions / 紧凑导航与浮动操作栏 | [Layout](../samples/Vela.Avalonia.Gallery.Shared/Views/LayoutPage.axaml) |
| `VelaCommandPalette` | Searchable commands with an optional global shortcut / 可搜索命令与可选全局快捷键 | [Host](../samples/Vela.Avalonia.Gallery.Shared/MainView.axaml), [commands](../samples/Vela.Avalonia.Gallery.Shared/ViewModels/MainViewModel.cs) |

`VelaPageDeck` supports `KeepAlive`, `Lru`, and `None`. Use `IVelaNavigationAware` on a page or its view model to pause page-owned work when navigating away. A cached page remains alive until evicted or cleared.

## Actions and forms · 操作与表单

| Components | Purpose / 用途 | Example |
| --- | --- | --- |
| `VelaButton`, `VelaCopyButton`, `VelaSplitButton` | Primary actions, clipboard feedback, and grouped commands / 操作、复制反馈与组合命令 | [Actions](../samples/Vela.Avalonia.Gallery.Shared/Views/ActionsPage.axaml) |
| `VelaConfirmMorph`, `VelaHoldToConfirm` | Inline confirmation and hold-to-confirm / 行内确认与长按确认 | [Actions](../samples/Vela.Avalonia.Gallery.Shared/Views/ActionsPage.axaml) |
| `VelaSwitch`, `VelaCheckBox`, `VelaSegmentedControl` | Boolean and segmented selection / 开关、勾选与分段选择 | [Inputs](../samples/Vela.Avalonia.Gallery.Shared/Views/InputsPage.axaml) |
| `VelaInput`, `VelaScrubInput`, `VelaTagInput` | Text, numeric scrubbing, and tags / 文本、拖动调值与标签 | [Inputs](../samples/Vela.Avalonia.Gallery.Shared/Views/InputsPage.axaml) |
| `VelaElasticSlider`, `VelaRulerSlider` | Continuous and ruler-style value selection / 弹性滑动与标尺选择 | [Inputs](../samples/Vela.Avalonia.Gallery.Shared/Views/InputsPage.axaml) |
| `VelaSelect`, `VelaComboBox`, `VelaDropdownButton`, `VelaMenuItem`, `VelaPopover` | Selection, menus, and contextual content / 选择、菜单与浮层内容 | [Pickers](../samples/Vela.Avalonia.Gallery.Shared/Views/PickersPage.axaml) |
| `VelaRadioCards`, `VelaRadioCardItem`, `VelaCalendar`, `VelaDatePicker`, `VelaColorPicker` | Card, date, and color selection / 卡片、日期与颜色选择 | [Pickers](../samples/Vela.Avalonia.Gallery.Shared/Views/PickersPage.axaml) |

## Data views · 数据视图

| Components | Purpose / 用途 | Example |
| --- | --- | --- |
| `VelaListBox`, `VelaListBoxItem` | Styled list selection / 列表选择 | [Data views](../samples/Vela.Avalonia.Gallery.Shared/Views/DataViewsPage.axaml) |
| `VelaDataGrid` | Tabular data, sortable columns, and column resizing / 表格、列排序与列宽调整 | [Data views](../samples/Vela.Avalonia.Gallery.Shared/Views/DataViewsPage.axaml) |
| `VelaTreeView`, `VelaTreeNode` | Hierarchies, filtering, and cascading checkboxes / 层级、筛选与级联勾选 | [Data views](../samples/Vela.Avalonia.Gallery.Shared/Views/DataViewsPage.axaml) |
| `VelaTreeTable` | Hierarchical rows with multiple columns / 多列表格中的层级行 | [Data views](../samples/Vela.Avalonia.Gallery.Shared/Views/DataViewsPage.axaml) |

See [DataViewsViewModel](../samples/Vela.Avalonia.Gallery.Shared/ViewModels/DataViewsViewModel.cs) for sample data and configuration. Published package versions can lag behind the catalog.

## Layout, surfaces, and feedback · 布局、材质与反馈

| Components | Purpose / 用途 | Example |
| --- | --- | --- |
| `VelaSettingsGroup`, `VelaSettingsRow`, `VelaResizablePanels`, `VelaResizablePane` | Settings and adjustable layouts / 设置项与可调整布局 | [Layout](../samples/Vela.Avalonia.Gallery.Shared/Views/LayoutPage.axaml) |
| `VelaAccordion`, `VelaAccordionItem`, `VelaCollapsePanel` | Expandable sections / 可展开区域 | [Layout](../samples/Vela.Avalonia.Gallery.Shared/Views/LayoutPage.axaml) |
| `VelaDialogHost`, `VelaDrawerHost`, `VelaToastHost` | Dialogs, drawers, and notifications / 对话框、抽屉与通知 | [Feedback](../samples/Vela.Avalonia.Gallery.Shared/Views/FeedbackPage.axaml), [host calls](../samples/Vela.Avalonia.Gallery.Shared/Services/GalleryShellService.cs) |
| `VelaBusyOverlay`, `VelaSpinnerRing`, `VelaProgress`, `VelaSkeleton`, `VelaAlert` | Busy, progress, loading, and status feedback / 忙碌、进度、加载与状态反馈 | [Feedback](../samples/Vela.Avalonia.Gallery.Shared/Views/FeedbackPage.axaml) |
| `VelaAvatar`, `VelaAvatarGroup`, `VelaBadge`, `VelaEmptyState`, `VelaAnimatedCounter`, `VelaMetricCard` | Identity and compact data presentation / 身份与轻量数据展示 | [Data display](../samples/Vela.Avalonia.Gallery.Shared/Views/DataDisplayPage.axaml) |
| `VelaGlassCard`, `VelaLiquidGlass`, `VelaShaderBackground` | Glass surfaces and animated backgrounds / 玻璃材质与动态背景 | [Shaders & glass](../samples/Vela.Avalonia.Gallery.Shared/Views/ShadersPage.axaml) |
| `VelaPopupSurface`, `VelaMorphSlotPanel` | Reusable popup and animated-layout primitives / 浮层与动效布局基础组件 | [Source](../src/Vela.Avalonia/Controls) |

Vela also supplies themes for standard Avalonia `ContextMenu`, `MenuItem`, `ScrollBar`, and `ToolTip` controls.

## Mobile · 移动端

Add `Vela.Avalonia.Mobile` and register `VelaMobileTheme` after `VelaTheme`. The [mobile gallery](../samples/Vela.Avalonia.Gallery.Shared/Views/MobilePage.axaml) uses inherited `VelaSafeArea.SimulatedInsets` for desktop previews. Leave it unset on devices to use platform insets.

引用 `Vela.Avalonia.Mobile`，在 `VelaTheme` 后注册 `VelaMobileTheme`。[移动端示例](../samples/Vela.Avalonia.Gallery.Shared/Views/MobilePage.axaml) 使用可继承的 `VelaSafeArea.SimulatedInsets` 在桌面模拟安全区。真机上不设置该属性即可使用系统提供的边距。

| Components | Purpose / 用途 |
| --- | --- |
| `VelaSafeArea`, `VelaBottomTabBar`, `VelaBottomTabItem` | System insets, keyboard avoidance, and bottom tabs / 安全区、键盘避让与底部标签 |
| `VelaNavigationStack`, `VelaNavigationBar` | Page history and interactive swipe back / 页面栈与侧滑返回 |
| `VelaBottomSheetHost`, `VelaActionSheet`, `VelaExpandableSheet` | Modal actions and a persistent mini player / 模态操作与常驻迷你播放器 |
| `VelaPullToRefresh`, `VelaSwipeActionItem` | Pull to refresh and reveal row actions / 下拉刷新与侧滑操作 |

### Floating tabs and mini player · 浮动标签与迷你播放器

Set `vela:VelaMobileChrome.TrackScroll="True"` on a `ScrollViewer` or `ListBox` named `Queue`. With `xmlns:vela="using:Vela.Avalonia.Controls"`, the following bindings keep the header, dock and player in sync.

在名为 `Queue` 的 `ScrollViewer` 或 `ListBox` 上设置 `vela:VelaMobileChrome.TrackScroll="True"`。使用 `xmlns:vela="using:Vela.Avalonia.Controls"`，通过以下绑定联动标题、标签栏与播放器。

| Control | Configuration / 配置 |
| --- | --- |
| `VelaNavigationBar` | `DisplayMode="LargeTitle" UseGlassChrome="True" ScrollOffset="{Binding #Queue.(vela:VelaMobileChrome.ScrollOffset)}"` |
| `VelaBottomTabBar` | `x:Name="Tabs" Variant="Floating" SurfaceMaterial="LiquidGlass" IsMinimized="{Binding #Queue.(vela:VelaMobileChrome.IsMinimized), Mode=TwoWay}" HideProgress="{Binding #Player.ExpansionProgress}"` |
| `VelaExpandableSheet` | `x:Name="Player" IsFloatingCollapsed="True" CollapsedHeight="56" BottomOffset="84" MinimizeProgress="{Binding #Tabs.MinimizeProgress}" BackdropTarget="{Binding #Navigation}"` |

To hide the tabs on detail pages, bind `HideProgress="{Binding #Navigation.DetailProgress}"` to the navigation stack. Progress runs from 0 at the root to 1 on detail pages and follows the finger during swipe back. If the player also hides the tabs, use the larger of `DetailProgress` and `ExpansionProgress`.

若要在详情页隐藏标签栏，可设置 `HideProgress="{Binding #Navigation.DetailProgress}"`。该值在根页为 0，在详情页为 1，侧滑返回时随手指位置变化。若展开播放器也需要隐藏标签栏，取 `DetailProgress` 和 `ExpansionProgress` 中较大的值。

On Android, iOS and desktop, Liquid Glass keeps full optical refraction active by default at rest and at any scroll speed. The bezel uses the same effect throughout, so it doesn’t flicker when scrolling starts or stops. To opt in to temporary suspension for one window, set `Vela.Avalonia.Primitives.VelaGlassInteractionState.For(topLevel).SuspendRefractionOnScroll = true`. Only then does tracked scrolling pause refraction and start a timer to restore it after 140 ms of inactivity.

在 Android、iOS 和桌面端，液态玻璃默认在静止、慢速和快速滚动时都保持完整的光学折射，滚动开始或停止时不会因切换效果而闪烁。只有显式设置 `Vela.Avalonia.Primitives.VelaGlassInteractionState.For(topLevel).SuspendRefractionOnScroll = true` 后，该窗口才会在跟踪到滚动时暂停折射，并在停止滚动 140 毫秒后恢复。

By default, a large title slides and fades while the header keeps its expanded height. Place the bar named `Header` over the scroll viewer in the same grid cell with `ZIndex="1"`. Start the scrolling content with `<Border Height="{Binding #Header.Bounds.Height}" />` to reserve space including the top inset. For a separate auto-sized row that needs to shrink, set `CollapseLayoutHeight="True"`.

大标题默认通过平移和渐隐收起，导航栏保持展开时的布局高度。将名为 `Header` 的导航栏与滚动视图放在同一网格单元中，设置 `ZIndex="1"`。在滚动内容顶部添加 `<Border Height="{Binding #Header.Bounds.Height}" />`，为导航栏和顶部安全区留出空间。若导航栏独占需要随标题收起的自适应行，设置 `CollapseLayoutHeight="True"`。

Place the player over a sibling named `Navigation`. Add the bottom safe inset to both player offsets if the tabs apply it. Reserve `MinimizedTrailingOffset="76"` for a trailing orb, or use `12` for a trailing gap. Mark each resting cover with `vela:VelaExpandableSheet.IsSharedAnchor="True"` and supply a separate stretchable copy as `SharedElementContent`. The player measures both covers and draws the copy only while moving between them. Liquid Glass uses the optional Glass provider and falls back to tinted frosted chrome.

播放器与背景容器 `Navigation` 同级，置于其上方。若标签栏应用底部安全区，播放器的 `BottomOffset` 和 `MinimizedBottomOffset` 也应加上该安全区高度。右侧有独立圆形按钮时设置 `MinimizedTrailingOffset="76"`，仅留边距时可设为 `12`。用 `vela:VelaExpandableSheet.IsSharedAnchor="True"` 标记两端的封面，再用独立、可缩放的副本设置 `SharedElementContent`。过渡时播放器按两端实测位置绘制副本。未注册 Glass 提供程序时，液态玻璃会回退到带底色的磨砂效果。

## Charts · 图表

Install **[`Vela.Avalonia.Charts`](https://www.nuget.org/packages/Vela.Avalonia.Charts)** for `VelaLineChart`, `VelaBarChart`, `VelaDonutChart`, `VelaSparkline`, `VelaGauge`, and `VelaActivityHeatmap`.

The charts use the core theme and motion system. Start with the [chart gallery](../samples/Vela.Avalonia.Gallery.Shared/Views/ChartsPage.axaml) and its [view model](../samples/Vela.Avalonia.Gallery.Shared/ViewModels/ChartsViewModel.cs) for data-shape and binding examples.
