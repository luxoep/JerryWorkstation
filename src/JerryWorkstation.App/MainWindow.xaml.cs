using System.Numerics;
using System.Reflection;
using Microsoft.UI.Composition;
using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Hosting;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using Windows.System;
using Windows.Graphics;
using JerryWorkstation.App.Controls;
using JerryWorkstation.App.Services;
using JerryWorkstation.Core;
using JerryWorkstation.Storage;
using JerryWorkstation.App.Pages;
using static JerryWorkstation.App.Pages.Ui;

namespace JerryWorkstation.App;

public sealed partial class MainWindow : Window
{
    private readonly ProjectStore _store = new(Path.Combine(Preferences.Home, "projects.sqlite3"));
    private Preferences _settings = new();
    private ProjectPlan _plan = Studio.New();
    private bool _dirty, _busy, _closing, _ready, _stored;
    private readonly Dictionary<Section, StudioPage> _pages = new();
    private readonly List<(Button Button, FontIcon Icon, TextBlock Text)> _tabs = [];
    private GlobalCartPane _globalCart;
    private Section _section;
    private Section? _lastActiveTab, _exitingSection;
    private DesktopAcrylicBackdrop? _backdrop;
    // One brush per dock. Never share a live backdrop between cached pages.
    private AcrylicBrush? _dockAcrylic;
    private string? _lastProjectTitle, _lastCartText, _lastFooterText;
    private int _hoveredTab = -1, _hoverGen, _navGen, _cartAnimGen, _presentGen;
    private Microsoft.UI.Xaml.Media.Animation.Storyboard? _cartStoryboard;
    private double _cartTargetWidth = 278;
    private bool _hoverPillVisible, _indicatorLifted;
    private bool _cartOpen = true, _autoCollapsedNarrow;
    private bool _active = true;
    private readonly bool _isBenchmark = Environment.GetCommandLineArgs().Contains("--benchmark");
    private TrayIconService? _tray;
    private PresentationOverlay? _presentation;
    internal static string AppVersion { get; } = ResolveAppVersion();
    internal bool IsPresenting => PresentationHost.Visibility == Visibility.Visible;
    private BrandState CurrentBrandState => IsPresenting ? BrandState.Presenting : (_dirty || !_stored ? BrandState.Dirty : BrandState.Ready);
    internal bool Glass => _settings.Glass && Visuals.System.AdvancedEffectsEnabled;
    internal bool AnimateHome => _active && Animate && _section == Section.Home && !IsPresenting;
    internal WorkspaceDesign Design => _plan.Design!;
    internal ProjectPlan Plan => _plan;

    private static string ResolveAppVersion()
    {
        var asm = typeof(MainWindow).Assembly;
        var info = asm.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion;
        if (!string.IsNullOrWhiteSpace(info))
        {
            int plus = info.IndexOf('+');
            var clean = (plus >= 0 ? info[..plus] : info).Trim();
            if (clean.Length > 0) return clean;
        }
        return asm.GetName().Version?.ToString(3) ?? "2.1.0";
    }

    public MainWindow()
    {
        InitializeComponent();
        VersionBadge.Text = "v" + AppVersion;
        ExtendsContentIntoTitleBar = true;
        SetTitleBar(DragArea);
        AppWindow.TitleBar.ButtonForegroundColor = Microsoft.UI.Colors.Black;
        AppWindow.TitleBar.ButtonBackgroundColor = AppWindow.TitleBar.ButtonInactiveBackgroundColor = Microsoft.UI.Colors.Transparent;
        var hwnd = WinRT.Interop.WindowNative.GetWindowHandle(this);
        var iconPath = Path.Combine(AppContext.BaseDirectory, "Assets", "Icons", "Brand.ico");
        AppWindow.SetIcon(iconPath);
        TrayIconService.ApplyWindowIcons(hwnd, iconPath);
        if (!_isBenchmark)
        {
            _tray = new TrayIconService(
                hwnd,
                RestoreFromTray,
                () => DispatcherQueue.TryEnqueue(OpenPresentation),
                () => DispatcherQueue.TryEnqueue(SyncShortcutsFromShell),
                () => DispatcherQueue.TryEnqueue(() => Close()));
        }
        Closed += (_, _) =>
        {
            _draftTimer?.Stop();
            _tray?.Dispose();
            _tray = null;
        };
        var area = DisplayArea.GetFromWindowId(AppWindow.Id, DisplayAreaFallback.Primary).WorkArea;
        var scale = GetDpiForWindow(hwnd) / 96d;
        int width = Math.Min((int)(1480 * scale), area.Width - 20);
        int height = Math.Min((int)(940 * scale), area.Height - 20);
        if (AppWindow.Presenter is OverlappedPresenter presenter)
        {
            presenter.PreferredMinimumWidth = Math.Min(width, (int)(1020 * scale));
            presenter.PreferredMinimumHeight = Math.Min(height, (int)(665 * scale));
        }
        AppWindow.MoveAndResize(new RectInt32(area.X + (area.Width - width) / 2,
            area.Y + (area.Height - height) / 2, width, height));
        AppWindow.Closing += WindowClosing;
        Activated += (_, e) =>
        {
            _active = e.WindowActivationState != WindowActivationState.Deactivated;
            SyncBrandVisuals();
            if (_section == Section.Home && _pages.TryGetValue(_section, out var current))
                ((HomePage)current).SetMotion();
        };
        BuildDock();
        TranslateShell();
        _globalCart = new GlobalCartPane(this);
        _globalCart.HorizontalAlignment = HorizontalAlignment.Left;
        GlobalCartHost.Children.Add(_globalCart);
        GlobalCartHost.SizeChanged += (_, e) =>
            GlobalCartHost.Clip = new RectangleGeometry { Rect = new Windows.Foundation.Rect(0, 0, Math.Max(0, e.NewSize.Width), Math.Max(0, e.NewSize.Height)) };
        ApplyCartVisibility();
        Workspace.SizeChanged += (_, e) =>
            Workspace.Clip = new RectangleGeometry { Rect = new Windows.Foundation.Rect(0, 0, e.NewSize.Width, e.NewSize.Height) };
        RightDockRail.SizeChanged += (_, _) => SyncDockBalance();
        // Hit testing alone does not block a focused canvas from handling keyboard edits.
        Editor.PreviewKeyDown += (_, e) => { if (_busy || IsPresenting) e.Handled = true; };
        Root.SizeChanged += LayoutChanged;
        Shortcut(VirtualKey.S, SaveClick);
        Shortcut(VirtualKey.N, NewClick);
        Shortcut(VirtualKey.O, OpenClick);
        Shortcut(VirtualKey.E, ExportClick);
        var presentAccelerator = new KeyboardAccelerator { Key = VirtualKey.F5, Modifiers = VirtualKeyModifiers.None };
        presentAccelerator.Invoked += (_, e) =>
        {
            if (_busy || !_ready || IsPresenting) return;
            e.Handled = true;
            OpenPresentation();
        };
        Root.KeyboardAccelerators.Add(presentAccelerator);
        Root.KeyDown += (_, e) =>
        {
            if (e.Key == VirtualKey.Escape && IsPresenting)
            {
                e.Handled = true;
                ClosePresentation();
            }
        };
    }

    private void PresentClick(object sender, RoutedEventArgs e) => OpenPresentation();

    internal async void OpenPresentation() => await RunCommand(async () =>
    {
        if (await PickDeliveryAsync(true) is { } snapshot) ShowPresentation(snapshot);
    });

    private void ShowPresentation(ProjectPlan snapshot)
    {
        ++_presentGen;
        if (_pages.TryGetValue(_section, out var current)) current.Deactivate();
        _presentation ??= new PresentationOverlay(this);
        if (PresentationHost.Children.Count == 0) PresentationHost.Children.Add(_presentation);
        Editor.Visibility = Visibility.Collapsed;
        PresentationHost.Visibility = Visibility.Visible;
        PresentationHost.IsHitTestVisible = true;
        try { _presentation.Open(snapshot); }
        catch
        {
            _presentation.Close();
            PresentationHost.Visibility = Visibility.Collapsed;
            Editor.Visibility = Visibility.Visible;
            throw;
        }
        Visuals.ZoomReveal(PresentationHost, 0.96f, 0f, 0f, 310);
        SyncBrandVisuals();
    }

    internal void ClosePresentation()
    {
        if (!IsPresenting || !PresentationHost.IsHitTestVisible) return;
        int gen = ++_presentGen;
        PresentationHost.IsHitTestVisible = false;
        Visuals.ZoomHide(PresentationHost, 0.965f, 0f, 0f, 220, () =>
        {
            if (gen != _presentGen) return;
            _presentation?.Close();
            PresentationHost.Visibility = Visibility.Collapsed;
            PresentationHost.IsHitTestVisible = true;
            Editor.Visibility = Visibility.Visible;
            PresentButton.Focus(FocusState.Programmatic);
            SyncBrandVisuals();
            if (_section == Section.Home && _pages.TryGetValue(_section, out var current))
                ((HomePage)current).SetMotion();
        });
    }

    private void SyncBrandVisuals()
    {
        var state = CurrentBrandState;
        var motion = _active && Animate;
        TitleBrand.SetState(state, motion);
        StatusBrand.SetState(state, motion);
        _tray?.Update(_plan.Name, state, motion);
    }

    internal void RestoreFromTray() => DispatcherQueue.TryEnqueue(() =>
    {
        if (AppWindow.Presenter is OverlappedPresenter presenter && presenter.State == OverlappedPresenterState.Minimized)
            presenter.Restore();
        Activate();
    });

    [System.Runtime.InteropServices.DllImport("user32.dll")]
    private static extern uint GetDpiForWindow(IntPtr hwnd);

    private void Shortcut(VirtualKey key, RoutedEventHandler handler)
    {
        var accelerator = new KeyboardAccelerator { Key = key, Modifiers = VirtualKeyModifiers.Control };
        accelerator.Invoked += (_, e) =>
        {
            e.Handled = true;
            if (!_busy && _ready && !IsPresenting) handler(Root, new RoutedEventArgs());
        };
        Root.KeyboardAccelerators.Add(accelerator);
    }

    private static (string Title, string Glyph)[] Tabs() => [
        (Loc.Pick("首页", "Home"), "\uE80F"), (Loc.Pick("技术选型", "Catalog"), "\uE71D"),
        (Loc.Pick("架构画布", "Canvas"), "\uE71B"), (Loc.Pick("方案对比", "Compare"), "\uE8AB"),
        (Loc.Pick("部署拓扑", "Topology"), "\uE753") ];

    private void BuildDock()
    {
        foreach (var (title, glyph) in Tabs())
        {
            int index = _tabs.Count;
            Nav.ColumnDefinitions.Add(new ColumnDefinition());
            var text = Single(title, 13, White, true);
            var icon = Symbol(glyph, 14);
            var button = new Button
            {
                Style = (Style)Root.Resources["DockTab"],
                Content = Row(5, icon, text)
            };
            AutomationProperties.SetName(button, title);
            button.Click += (_, _) => Go((Section)index);
            button.PointerEntered += (_, _) =>
            {
                ++_hoverGen;
                if (_hoveredTab == index) return;
                _hoveredTab = index;
                SyncTabForegrounds();
                UpdateHoverIndicator();
            };
            button.PointerExited += (_, _) =>
            {
                if (_hoveredTab != index) return;
                int gen = _hoverGen;
                DispatcherQueue.TryEnqueue(() =>
                {
                    if (gen == _hoverGen && _hoveredTab == index) ClearDockHover();
                });
            };
            Grid.SetColumn(button, index);
            Nav.Children.Add(button);
            _tabs.Add((button, icon, text));
        }
        Visuals.AnimateOpacity(HoverIndicator, 0f, animate: false);
        Nav.PointerExited += (_, _) =>
        {
            ++_hoverGen;
            ClearDockHover();
        };
        Nav.SizeChanged += (_, _) =>
        {
            UpdateIndicator(_section, false);
            UpdateHoverIndicator(animate: false);
        };
    }

    private void ClearDockHover()
    {
        if (_hoveredTab < 0 && !_hoverPillVisible && !_indicatorLifted) return;
        _hoveredTab = -1;
        SyncTabForegrounds();
        UpdateHoverIndicator();
    }

    private void SyncTabForegrounds()
    {
        for (int i = 0; i < _tabs.Count; i++)
        {
            var tab = _tabs[i];
            bool active = i == (int)_section;
            bool hovered = !active && i == _hoveredTab;
            uint color = active ? 0xff075cc5u : hovered ? 0xff1e3d6bu : 0xff50617eu;
            tab.Icon.Foreground = tab.Text.Foreground = Visuals.Brush(color);
        }
    }

    private void SyncDockBalance()
    {
        double balanceWidth = Root.ActualWidth >= 1060 ? RightDockRail.ActualWidth : 0;
        if (Math.Abs(LeftDockRail.MinWidth - balanceWidth) > 0.5)
            LeftDockRail.MinWidth = balanceWidth;
    }

    private void UpdateIndicator(Section section, bool animate)
    {
        if (_tabs.Count == 0) return;
        double slotWidth = Nav.ActualWidth / _tabs.Count;
        if (slotWidth <= 1) return;
        Indicator.Width = slotWidth;
        float targetX = (float)((int)section * slotWidth);
        Visuals.GlideTo(Indicator, targetX, 0f, 300, animate);
        UpdateHoverIndicator(animate);
    }

    private void UpdateHoverIndicator(bool animate = true)
    {
        if (_tabs.Count == 0) return;
        double slotWidth = Nav.ActualWidth / _tabs.Count;
        if (slotWidth <= 1) return;
        float centerX = (float)(slotWidth / 2);
        float centerY = (float)(Nav.ActualHeight / 2);
        bool useMotion = animate && Animate;

        if (_hoveredTab < 0 || _hoveredTab == (int)_section)
        {
            if (_hoverPillVisible || !animate)
            {
                Visuals.AnimateOpacity(HoverIndicator, 0f, 160, useMotion);
                _hoverPillVisible = false;
            }
            bool wantLift = _hoveredTab == (int)_section;
            if (wantLift != _indicatorLifted || !animate)
            {
                _indicatorLifted = wantLift;
                Visuals.AnimateScale(Indicator, wantLift ? 1.016f : 1f, centerX, centerY, 200, useMotion);
            }
            return;
        }

        if (_indicatorLifted)
        {
            _indicatorLifted = false;
            Visuals.AnimateScale(Indicator, 1f, centerX, centerY, 200, useMotion);
        }

        HoverIndicator.Width = slotWidth;
        float targetX = (float)(_hoveredTab * slotWidth);
        if (!_hoverPillVisible)
        {
            Visuals.GlideTo(HoverIndicator, targetX, 0f, animate: false);
            Visuals.AnimateOpacity(HoverIndicator, 1f, 160, useMotion);
            _hoverPillVisible = true;
        }
        else
        {
            Visuals.GlideTo(HoverIndicator, targetX, 0f, 230, useMotion);
            Visuals.AnimateOpacity(HoverIndicator, 1f, 140, useMotion);
        }
    }

    private void LayoutChanged(object sender, SizeChangedEventArgs e)
    {
        double w = e.NewSize.Width;
        bool narrow = w < 1210;
        bool compactDock = w < 1040;
        DockRow.Margin = new Thickness(narrow ? 14 : 18, 0, narrow ? 14 : 18, 0);
        ExportText.Text = narrow ? Loc.Pick("导出", "Export") : Loc.Pick("导出 Markdown", "Export Markdown");
        ProjectTitle.MaxWidth = narrow ? 120 : 200;
        foreach (var tab in _tabs) tab.Icon.Visibility = compactDock ? Visibility.Collapsed : Visibility.Visible;
        _globalCart.SetCompact(narrow);
        _cartTargetWidth = narrow ? 256 : 278;
        if (_cartOpen && _cartStoryboard is null)
            GlobalCartHost.Width = _cartTargetWidth;

        bool prevOpen = _cartOpen;
        if (w < 980)
        {
            if (_cartOpen)
            {
                _cartOpen = false;
                _autoCollapsedNarrow = true;
            }
        }
        else if (_autoCollapsedNarrow)
        {
            _cartOpen = true;
            _autoCollapsedNarrow = false;
        }

        SyncDockBalance();
        if (prevOpen != _cartOpen)
            ApplyCartVisibility(animate: _ready);
        else
            UpdateWorkspaceMargins();
    }

    private void CartToggleClick(object sender, RoutedEventArgs e) => SetGlobalCartOpen(!_cartOpen, userAction: true);

    internal void FocusGlobalCart()
    {
        if (!_cartOpen)
        {
            SetGlobalCartOpen(true, userAction: true);
            return;
        }
        if (_ready && Visuals.Enabled)
        {
            var visual = ElementCompositionPreview.GetElementVisual(_globalCart);
            var compositor = visual.Compositor;
            if (_globalCart.ActualWidth > 1 && _globalCart.ActualHeight > 1)
                visual.CenterPoint = new Vector3((float)(_globalCart.ActualWidth / 2), (float)(_globalCart.ActualHeight / 2), 0f);
            var scale = compositor.CreateVector3KeyFrameAnimation();
            scale.InsertKeyFrame(0f, new Vector3(0.985f, 0.985f, 1f));
            scale.InsertKeyFrame(1f, Vector3.One, Visuals.EaseOut(compositor));
            scale.Duration = TimeSpan.FromMilliseconds(220);
            visual.StartAnimation("Scale", scale);
        }
    }

    internal void SetGlobalCartOpen(bool open, bool userAction = true)
    {
        if (userAction) _autoCollapsedNarrow = false;
        if (_cartOpen == open) return;
        _cartOpen = open;
        ApplyCartVisibility(animate: _ready);
    }

    private void UpdateWorkspaceMargins()
    {
        bool narrow = Root.ActualWidth > 0 && Root.ActualWidth < 1210;
        double sideMargin = narrow ? 14 : 18;
        Workspace.Margin = new Thickness(sideMargin, 6, _cartOpen ? 12 : sideMargin, 4);
        GlobalCartHost.Margin = new Thickness(0, 6, sideMargin, 4);
    }

    private void ApplyCartVisibility(bool animate = false)
    {
        CartToggle.Background = Visuals.Brush(_cartOpen ? 0x1e096adeu : 0xccffffffu);
        CartToggle.BorderBrush = Visuals.Brush(_cartOpen ? 0x66096adeu : 0x22163868u);
        var tint = Visuals.Brush(_cartOpen ? 0xff096adeu : White);
        CartToggleIcon.Foreground = tint;
        CartToggleText.Foreground = tint;
        AutomationProperties.SetItemStatus(CartToggle, _cartOpen ? Loc.Pick("已展开", "Expanded") : Loc.Pick("已收起", "Collapsed"));

        if (!animate || !Visuals.Enabled)
        {
            ++_cartAnimGen;
            _cartStoryboard?.Stop();
            _cartStoryboard = null;
            GlobalCartHost.Width = _cartOpen ? _cartTargetWidth : 0;
            GlobalCartHost.Visibility = _cartOpen ? Visibility.Visible : Visibility.Collapsed;
            GlobalCartHost.IsHitTestVisible = _cartOpen;
            UpdateWorkspaceMargins();
            if (_cartOpen)
            {
                Visuals.AnimateOpacity(_globalCart, 1f, animate: false);
                Visuals.AnimateTransform(_globalCart, 0f, 0f, 1f, 0f, 0f, animate: false);
            }
            return;
        }

        int gen = ++_cartAnimGen;
        double startWidth = GlobalCartHost.Visibility == Visibility.Visible
            ? GlobalCartHost.ActualWidth
            : 0;
        _cartStoryboard?.Stop();
        _cartStoryboard = null;

        if (_cartOpen)
        {
            GlobalCartHost.Width = startWidth;
            GlobalCartHost.Visibility = Visibility.Visible;
            GlobalCartHost.IsHitTestVisible = true;
            UpdateWorkspaceMargins();

            var widthAnim = new Microsoft.UI.Xaml.Media.Animation.DoubleAnimation
            {
                From = startWidth,
                To = _cartTargetWidth,
                Duration = new Duration(TimeSpan.FromMilliseconds(280)),
                EnableDependentAnimation = true,
                EasingFunction = new Microsoft.UI.Xaml.Media.Animation.CubicEase { EasingMode = Microsoft.UI.Xaml.Media.Animation.EasingMode.EaseOut }
            };
            var sb = new Microsoft.UI.Xaml.Media.Animation.Storyboard();
            Microsoft.UI.Xaml.Media.Animation.Storyboard.SetTarget(widthAnim, GlobalCartHost);
            Microsoft.UI.Xaml.Media.Animation.Storyboard.SetTargetProperty(widthAnim, "Width");
            sb.Children.Add(widthAnim);
            sb.Completed += (_, _) =>
            {
                if (gen != _cartAnimGen) return;
                _cartStoryboard = null;
                GlobalCartHost.Width = _cartTargetWidth;
            };
            _cartStoryboard = sb;
            sb.Begin();

            Visuals.ZoomReveal(_globalCart, 0.985f, 26f, 0f, 300);
        }
        else
        {
            GlobalCartHost.IsHitTestVisible = false;
            var widthAnim = new Microsoft.UI.Xaml.Media.Animation.DoubleAnimation
            {
                From = startWidth,
                To = 0,
                Duration = new Duration(TimeSpan.FromMilliseconds(230)),
                EnableDependentAnimation = true,
                EasingFunction = new Microsoft.UI.Xaml.Media.Animation.CubicEase { EasingMode = Microsoft.UI.Xaml.Media.Animation.EasingMode.EaseInOut }
            };
            var sb = new Microsoft.UI.Xaml.Media.Animation.Storyboard();
            Microsoft.UI.Xaml.Media.Animation.Storyboard.SetTarget(widthAnim, GlobalCartHost);
            Microsoft.UI.Xaml.Media.Animation.Storyboard.SetTargetProperty(widthAnim, "Width");
            sb.Children.Add(widthAnim);
            sb.Completed += (_, _) =>
            {
                if (gen != _cartAnimGen || _cartOpen) return;
                _cartStoryboard = null;
                GlobalCartHost.Width = 0;
                GlobalCartHost.Visibility = Visibility.Collapsed;
                UpdateWorkspaceMargins();
            };
            _cartStoryboard = sb;
            sb.Begin();

            Visuals.ZoomHide(_globalCart, 0.985f, 26f, 0f, 210, () => { });
        }
    }

    private static void CushionSlide(UIElement element, float fromX, int durationMs = 260)
    {
        if (!Visuals.Enabled) return;
        ElementCompositionPreview.SetIsTranslationEnabled(element, true);
        var visual = ElementCompositionPreview.GetElementVisual(element);
        var compositor = visual.Compositor;
        var anim = compositor.CreateVector3KeyFrameAnimation();
        anim.InsertKeyFrame(0f, new Vector3(fromX, 0f, 0f));
        anim.InsertKeyFrame(1f, Vector3.Zero, Visuals.EaseOut(compositor));
        anim.Duration = TimeSpan.FromMilliseconds(durationMs);
        visual.StartAnimation("Translation", anim);
    }

    internal void Go(Section section, bool instant = false)
    {
        if (!_ready || IsPresenting || (_busy && !instant && !_isBenchmark)) return;
        // A second press on the active tab must not cancel the pending exit callback.
        if (!instant && section == _section && _pages.TryGetValue(section, out var current))
        {
            current.Display();
            return;
        }
        int gen = ++_navGen;
        var old = _section;
        bool switching = old != section;
        bool reversing = _exitingSection == section;
        int dir = (int)section > (int)old ? 1 : -1;

        if (switching && _pages.TryGetValue(old, out var prior))
        {
            prior.Deactivate();
            if (instant || !Visuals.Enabled)
            {
                foreach (var (key, page) in _pages)
                {
                    if (key == section) continue;
                    page.Visibility = Visibility.Collapsed;
                    page.IsHitTestVisible = true;
                }
                _exitingSection = null;
            }
            else
            {
                foreach (var (key, page) in _pages)
                {
                    if (key == section || key == old) continue;
                    page.Visibility = Visibility.Collapsed;
                    page.IsHitTestVisible = true;
                }
                _exitingSection = old;
                prior.IsHitTestVisible = false;
                Visuals.CrossFadeOut(prior, -dir * 14f, 0f, 155, () =>
                {
                    if (gen == _navGen && _section != old)
                    {
                        prior.Visibility = Visibility.Collapsed;
                        prior.IsHitTestVisible = true;
                        if (_exitingSection == old) _exitingSection = null;
                        if (_isBenchmark) _completedExits++;
                    }
                });
            }
        }

        _section = section;
        if (!_pages.TryGetValue(section, out var next))
        {
            next = section switch
            {
                Section.Home => new HomePage(this, _treeState),
                Section.Library => new LibraryPage(this, _catalogState),
                Section.Canvas => new DesignerPage(this, _canvasHistory),
                Section.Compare => new ComparisonPage(this),
                _ => new DeploymentPage(this)
            };
            _pages[section] = next;
            if (next is DesignerPage designer) _canvasHistory = designer.History;
            Workspace.Children.Add(next);
        }
        next.Visibility = Visibility.Visible;
        next.IsHitTestVisible = true;
        next.Display();

        if (_lastActiveTab != section)
        {
            _lastActiveTab = section;
            for (int i = 0; i < _tabs.Count; i++)
                AutomationProperties.SetItemStatus(_tabs[i].Button, i == (int)section ? Loc.Pick("当前页", "Current page") : "");
            SyncTabForegrounds();
        }
        UpdateIndicator(section, switching && !instant);

        if (switching && !instant && Visuals.Enabled)
        {
            if (_isBenchmark) _animatedSwitches++;
            if (reversing)
            {
                Visuals.AnimateOpacity(next, 1f, 180);
                Visuals.GlideTo(next, 0f, 0f, 235);
            }
            else Visuals.Reveal(next, dir * 20f, 0f, 255);
        }
        else if (instant || !Visuals.Enabled)
        {
            Visuals.AnimateOpacity(next, 1f, animate: false);
            Visuals.GlideTo(next, 0f, 0f, animate: false);
        }
    }

    private async void RootLoaded(object sender, RoutedEventArgs e)
    {
        Root.Loaded -= RootLoaded;
        DockRow.IsHitTestVisible = Toolbar.IsHitTestVisible = false;
        string? error = null;
        try { _settings = await Preferences.LoadAsync(); }
        catch (Exception ex) { error = Loc.Pick("无法读取偏好设置。", "Could not read preferences. ") + ex.Message; }
        if (_settings.Language == Loc.EnglishUS)
        {
            ApplyLanguage(_settings.Language);
            _plan = Studio.New();
        }
        ApplyAppearance();
        Visuals.System.AdvancedEffectsEnabledChanged += EffectsChanged;
        Visuals.System.AnimationsEnabledChanged += EffectsChanged;
        Closed += (_, _) =>
        {
            Visuals.System.AdvancedEffectsEnabledChanged -= EffectsChanged;
            Visuals.System.AnimationsEnabledChanged -= EffectsChanged;
        };
        ProjectPlan? recent = null;
        try
        {
            await _store.InitializeAsync();
            var projects = await _store.ListAsync();
            if (projects.Count > 0 && await _store.LoadAsync(projects[0].Id) is { } plan)
                recent = Studio.Upgrade(plan);
        }
        catch (Exception ex) { error = Loc.Pick("本地项目加载失败，仍可编辑并导出。", "Could not load local projects. Editing and export are still available. ") + ex.Message; }
        _ready = true;
        DockRow.IsHitTestVisible = Toolbar.IsHitTestVisible = true;
        if (!_isBenchmark) ShortcutService.EnsureOnNormalStartup();
        ShowPlan(recent ?? _plan, recent != null);
#if DEBUG
        if (Environment.GetCommandLineArgs().Contains("--ui-regression"))
        {
            await RunWindowRegressionAsync(error);
            return;
        }
#endif
        if (error is not null) await Notice(Loc.Pick("请检查本地存储", "Check local storage"), error);
        if (_isBenchmark) await RunBenchmarkAsync();
        else await CheckRecoveryAsync();
    }

    private void EffectsChanged(Windows.UI.ViewManagement.UISettings sender, object args) =>
        DispatcherQueue.TryEnqueue(ApplyAppearance);

    private void ApplyAppearance()
    {
        Visuals.Motion = _settings.Motion;
        bool wantGlass = Glass;
        if (wantGlass)
        {
            _backdrop ??= new DesktopAcrylicBackdrop();
            if (!ReferenceEquals(SystemBackdrop, _backdrop)) SystemBackdrop = _backdrop;
        }
        else if (SystemBackdrop is not null)
        {
            SystemBackdrop = null;
        }
        Root.Background = Visuals.Brush(wantGlass ? 0xe9f7faff : 0xfff6f9fe);
        Glow.Opacity = wantGlass ? 1 : .85;
        DockLight.Visibility = wantGlass ? Visibility.Visible : Visibility.Collapsed;
        Dock.Background = wantGlass ? _dockAcrylic ??= new AcrylicBrush
        {
            TintColor = Windows.UI.Color.FromArgb(255, 244, 249, 255),
            TintOpacity = .36,
            TintLuminosityOpacity = .68,
            FallbackColor = Windows.UI.Color.FromArgb(255, 231, 241, 253)
        } : Visuals.Brush(0xffeaf2fc);
        if (!Visuals.Enabled)
        {
            UpdateIndicator(_section, false);
            ApplyCartVisibility();
        }
        SyncBrandVisuals();
        if (_ready)
        {
            _pages[_section].Display();
            _globalCart.Sync(_plan, wantGlass);
        }
    }

    private void ShowPlan(ProjectPlan plan, bool stored)
    {
        _plan = Studio.Upgrade(plan);
        _stored = stored;
        _dirty = false;
        if (_pages.TryGetValue(_section, out var current)) current.Deactivate();
        _canvasHistory?.Clear();
        if (_pages.TryGetValue(Section.Canvas, out var canvas)) ((DesignerPage)canvas).ResetHistory();
        SetStatus(stored ? Loc.Pick("已从本机载入", "Loaded from this PC") : Loc.Pick("新项目 · 尚未保存", "New project · Unsaved"));
        Go(Section.Home, true);
        if (_ready)
        {
            Visuals.ZoomReveal(Workspace, 0.985f, 0f, 10f, 320);
            if (_cartOpen) Visuals.ZoomReveal(_globalCart, 0.985f, 28f, 0f, 340);
        }
    }

    private void SetStatus(string message)
    {
        StatusText.Text = _dirty ? message + Loc.Pick("   ·   未保存", "   ·   Unsaved") : message;
        SyncBrandVisuals();
        if (_lastProjectTitle != _plan.Name)
        {
            _lastProjectTitle = _plan.Name;
            ProjectTitle.Text = _plan.Name;
        }
        var active = Design.ActiveGroup();
        int activeCount = active.Board.Nodes.Length;
        int total = Design.TotalComponents();
        string footerText = (Loc.English ? $"{active.Name} ({activeCount})   ·   {total} items total" : $"当前分组：{active.Name} ({activeCount})   ·   总计 {total} 项");
        if (_lastFooterText != footerText)
        {
            _lastFooterText = footerText;
            FooterCount.Text = footerText;
        }
        string cartText = total == 0 ? Loc.Pick("购物车", "Cart") : (Loc.English ? $"Cart {total}" : $"购物车 {total}");
        if (_lastCartText != cartText)
        {
            _lastCartText = cartText;
            CartToggleText.Text = cartText;
        }
        _globalCart.Sync(_plan, Glass);
    }

    internal void ChangeBoard(DesignBoard board, string message, bool refresh = true) =>
        ChangeDesign(Design.WithActive(board), message, refresh);

    internal void ChangeDesign(WorkspaceDesign design, string message, bool refresh = true)
    {
        if (IsPresenting || _closing) return;
        _plan = _plan with { Design = design };
        if (_pages.TryGetValue(Section.Canvas, out var canvas)) ((DesignerPage)canvas).SyncHistory();
        MarkEdited();
        SetStatus(message);
        if (refresh) _pages[_section].Display();
        else _pages[_section].RememberState();
    }
}
