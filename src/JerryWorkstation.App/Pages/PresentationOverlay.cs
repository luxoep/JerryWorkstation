using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Shapes;
using Windows.Foundation;
using Windows.System;
using Windows.UI;
using JerryWorkstation.Core;
using JerryWorkstation.App.Controls;
using JerryWorkstation.App.Services;
using static JerryWorkstation.App.Pages.Ui;
using static JerryWorkstation.App.Services.Visuals;
using Path = Microsoft.UI.Xaml.Shapes.Path;

namespace JerryWorkstation.App.Pages;

internal sealed class PresentationOverlay : UserControl
{
    private const double CardWidth = 188, CardHeight = 68;
    private const uint Amber = 0xFF914909;
    private static readonly uint[] GroupAccents = [Aqua, Lilac, 0xFF017B67u, 0xFF974A07u];

    private enum SlideKind { Overview, Architecture, Topology, Compare }
    private sealed record SlideEntry(
        SlideKind Kind,
        string Badge,
        string ShortTitle,
        PlanGroup? Group = null,
        PlanGroup? CompareRight = null,
        uint Accent = Aqua,
        uint RightAccent = Lilac);
    private sealed record FlowDot(Point P0, Point P1, Point P2, Point P3, Grid Dot, double Offset);

    private readonly MainWindow _shell;
    private ProjectPlan? _snapshot;
    private readonly BrandMark _brandMark = new(24);
    private readonly TextBlock _projectTitle = Single("", 15, White, true);
    private readonly TextBlock _slideBadgeText = Single("", 11.5, Aqua, true);
    private readonly TextBlock _versionText = Single("", 11, Muted, true);
    private readonly ToggleButton _flowButton;
    private readonly FontIcon _flowIcon = Symbol("\uE768", 12, Aqua);
    private readonly TextBlock _flowLabel = Single(Loc.Pick("数据流演示", "Data flow"), 12.5, Aqua, true);
    private readonly Border _stage = new() { HorizontalAlignment = HorizontalAlignment.Stretch, VerticalAlignment = VerticalAlignment.Stretch };
    private readonly Border _pagerBar;
    private readonly Button _prevButton;
    private readonly Button _nextButton;
    private readonly StackPanel _dotsPanel = Row(5);
    private readonly TextBlock _counterText = Single("01 / 01", 11.5, Muted, true);

    private readonly List<SlideEntry> _slides = [];
    private readonly List<FlowDot> _activeFlows = [];
    private readonly DispatcherTimer _flowTimer = new() { Interval = TimeSpan.FromMilliseconds(33) };
    private int _index;
    private int _prevSlideIndex = -1;
    private bool _flowOn;
    private double _flowPhase;

    public PresentationOverlay(MainWindow shell)
    {
        _shell = shell;
        RequestedTheme = ElementTheme.Light;
        IsTabStop = true;
        HorizontalAlignment = HorizontalAlignment.Stretch;
        VerticalAlignment = VerticalAlignment.Stretch;
        HorizontalContentAlignment = HorizontalAlignment.Stretch;
        VerticalContentAlignment = VerticalAlignment.Stretch;

        _flowTimer.Tick += OnFlowTick;
        Unloaded += (_, _) =>
        {
            StopFlow();
            _brandMark.SetState(BrandState.Presenting, false);
        };
        PreviewKeyDown += OnPreviewKeyDown;

        // Full-window bright pure Apple Keynote backdrop (100% opaque to prevent underlying ghosting, non-hit-testable for top drag strip).
        var backdrop = new Grid { IsHitTestVisible = false, Background = Brush(0xFFF6FAFF) };
        backdrop.Children.Add(new Rectangle
        {
            Fill = new RadialGradientBrush
            {
                Center = new Point(0.14, 0.08),
                GradientOrigin = new Point(0.14, 0.08),
                RadiusX = 0.62,
                RadiusY = 0.78,
                GradientStops =
                {
                    new GradientStop { Color = Brush(0x7096D6FF).Color, Offset = 0 },
                    new GradientStop { Color = Brush(0x00AFDCFF).Color, Offset = 1 }
                }
            }
        });
        backdrop.Children.Add(new Rectangle
        {
            Fill = new RadialGradientBrush
            {
                Center = new Point(0.84, 0.14),
                GradientOrigin = new Point(0.84, 0.14),
                RadiusX = 0.52,
                RadiusY = 0.72,
                GradientStops =
                {
                    new GradientStop { Color = Brush(0x58DCCBFF).Color, Offset = 0 },
                    new GradientStop { Color = Brush(0x00E2D8FA).Color, Offset = 1 }
                }
            }
        });
        backdrop.Children.Add(new Rectangle
        {
            Fill = new RadialGradientBrush
            {
                Center = new Point(0.48, 0.94),
                GradientOrigin = new Point(0.48, 0.94),
                RadiusX = 0.58,
                RadiusY = 0.52,
                GradientStops =
                {
                    new GradientStop { Color = Brush(0x5EB0F1E9).Color, Offset = 0 },
                    new GradientStop { Color = Brush(0x00D1FAF5).Color, Offset = 1 }
                }
            }
        });

        // Top minimal bar (positioned below the top drag strip).
        var slideBadge = new Border
        {
            Background = Brush(0xD8EAF8FF),
            BorderBrush = Brush(0x28096ADE),
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(10),
            Padding = new Thickness(9, 3, 9, 3),
            VerticalAlignment = VerticalAlignment.Center,
            Child = _slideBadgeText
        };
        var versionChip = new Border
        {
            Background = Brush(0xB8FFFFFF),
            BorderBrush = Brush(0x22163868),
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(9),
            Padding = new Thickness(7, 2.5, 7, 2.5),
            VerticalAlignment = VerticalAlignment.Center,
            Child = _versionText
        };
        _versionText.Text = "v" + MainWindow.AppVersion;

        _flowButton = new ToggleButton
        {
            Content = Row(6, _flowIcon, _flowLabel),
            Background = Brush(0xDCFFFFFF),
            BorderBrush = Brush(0x36096ADE),
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(15),
            Padding = new Thickness(11, 5, 11, 5),
            VerticalAlignment = VerticalAlignment.Center,
            Visibility = Visibility.Collapsed
        };
        _flowButton.Resources["ToggleButtonBackgroundChecked"] = Brush(0xFF096ADE);
        _flowButton.Resources["ToggleButtonBackgroundCheckedPointerOver"] = Brush(0xFF085AC3);
        _flowButton.Resources["ToggleButtonBackgroundCheckedPressed"] = Brush(0xFF054AAB);
        _flowButton.Resources["ToggleButtonBorderBrushChecked"] = Brush(0xFF096ADE);
        _flowButton.Resources["ToggleButtonForegroundChecked"] = Brush(0xFFFFFFFF);
        _flowButton.Resources["ToggleButtonForegroundCheckedPointerOver"] = Brush(0xFFFFFFFF);
        _flowButton.Resources["ToggleButtonForegroundCheckedPressed"] = Brush(0xFFFFFFFF);
        AutomationProperties.SetName(_flowButton, Loc.Pick("播放数据流", "Play data flow"));
        _flowButton.Click += OnFlowToggleClick;

        var exitButton = ActionButton(Loc.Pick("退出演示 Esc", "Exit  Esc"), () => _shell.ClosePresentation(), "\uE711");
        exitButton.CornerRadius = new CornerRadius(15);
        exitButton.Padding = new Thickness(11, 5, 11, 5);
        exitButton.Background = Brush(0xE8FFFFFF);
        if (exitButton.Content is StackPanel esp && esp.Children.Count == 2)
        {
            esp.Spacing = 6;
            if (esp.Children[0] is FontIcon eicon) eicon.FontSize = 13;
            if (esp.Children[1] is TextBlock etext) etext.FontSize = 12.5;
        }
        AutomationProperties.SetName(exitButton, Loc.Pick("退出演示", "Exit presentation"));

        var topBar = Columns(10,
            (-1, Columns(9, (24, _brandMark), (-1, _projectTitle), (-1, slideBadge), (0, versionChip))),
            (0, Row(8, _flowButton, exitButton)));
        slideBadge.HorizontalAlignment = HorizontalAlignment.Left;
        topBar.Margin = new Thickness(26, 44, 26, 6);

        // Bottom floating glass pager.
        _prevButton = Round("\uE76B", Loc.Pick("上一页", "Previous slide"), () => Step(-1));
        _prevButton.Width = _prevButton.Height = 30;
        _prevButton.CornerRadius = new CornerRadius(15);
        _nextButton = Round("\uE76C", Loc.Pick("下一页", "Next slide"), () => Step(1));
        _nextButton.Width = _nextButton.Height = 30;
        _nextButton.CornerRadius = new CornerRadius(15);

        // Scroll only the titles. Keep step buttons and the page count visible for large decks.
        var titles = new ScrollViewer
        {
            Content = _dotsPanel,
            HorizontalScrollBarVisibility = ScrollBarVisibility.Auto,
            HorizontalScrollMode = ScrollMode.Enabled,
            VerticalScrollBarVisibility = ScrollBarVisibility.Disabled,
            VerticalScrollMode = ScrollMode.Disabled,
            VerticalContentAlignment = VerticalAlignment.Center,
            IsTabStop = false
        };
        var pagerContent = Columns(10, (30, _prevButton), (-1, titles), (0, _counterText), (30, _nextButton));
        _pagerBar = new Border
        {
            Background = Ui.Glass(true, true),
            BorderBrush = Brush(0xEEFFFFFF),
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(22),
            Padding = new Thickness(8, 5, 8, 5),
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
            Margin = new Thickness(20, 4, 20, 14),
            Child = pagerContent
        };

        var frame = new Grid();
        frame.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        frame.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
        frame.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

        frame.Children.Add(topBar);
        Grid.SetRow(_stage, 1);
        _stage.Margin = new Thickness(26, 4, 26, 6);
        frame.Children.Add(_stage);
        Grid.SetRow(_pagerBar, 2);
        frame.Children.Add(_pagerBar);

        var root = new Grid();
        root.Children.Add(backdrop);
        root.Children.Add(frame);
        Content = root;
    }

    internal void Open(ProjectPlan snapshot)
    {
        StopFlow();
        _snapshot = snapshot.Snapshot();
        _prevSlideIndex = -1;
        _pagerBar.Background = Ui.Glass(_shell.Glass, true);
        BuildDeck(_snapshot);
        BuildPager();
        ShowSlide(0, animate: false);
        Visuals.Reveal(_pagerBar, 0f, 18f, 340, delayMs: 60);
        _brandMark.SetState(BrandState.Presenting, Animate);
        Focus(FocusState.Programmatic);
    }

    internal void Close()
    {
        StopFlow();
        _snapshot = null;
        _slides.Clear();
        _activeFlows.Clear();
        _dotsPanel.Children.Clear();
        _stage.Child = null;
        _brandMark.SetState(BrandState.Presenting, false);
    }

    private void BuildDeck(ProjectPlan plan)
    {
        _slides.Clear();
        var design = plan.Design!;
        _projectTitle.Text = string.IsNullOrWhiteSpace(plan.Name) ? Loc.Pick("未命名项目", "Untitled project") : plan.Name;

        ToolTipService.SetToolTip(_projectTitle, _projectTitle.Text);
        _slides.Add(new SlideEntry(SlideKind.Overview, Loc.Pick("需求概览", "Requirements"), Loc.Pick("概览", "Overview")));

        var groups = design.AllGroups();
        for (int i = 0; i < groups.Length; i++)
        {
            var g = groups[i];
            if (g.Board.Nodes.Length == 0) continue;
            uint accent = GroupAccents[i % GroupAccents.Length];
            _slides.Add(new SlideEntry(SlideKind.Architecture, (Loc.English ? $"{g.Name} · Architecture" : $"{g.Name} · 架构图"), (Loc.English ? $"{g.Name} design" : $"{g.Name} 架构"), g, Accent: accent));
            _slides.Add(new SlideEntry(SlideKind.Topology, (Loc.English ? $"{g.Name} · Deployment" : $"{g.Name} · 部署拓扑"), (Loc.English ? $"{g.Name} map" : $"{g.Name} 拓扑"), g, Accent: accent));
        }

        var (left, right) = design.Comparison();
        if (right is not null)
        {
            _slides.Add(new SlideEntry(
                SlideKind.Compare,
                (Loc.English ? $"{left.Name} / {right.Name} comparison" : $"{left.Name} / {right.Name} 决策对比"),
                Loc.Pick("对比决策", "Comparison"),
                left,
                right,
                Aqua,
                Lilac));
        }
    }

    private void ShowSlide(int index, bool animate = true)
    {
        StopFlow();
        if (_snapshot is not { } plan || _slides.Count == 0) return;
        _index = Math.Clamp(index, 0, _slides.Count - 1);
        int direction = _prevSlideIndex < 0 ? 0 : (_index >= _prevSlideIndex ? 1 : -1);
        var entry = _slides[_index];
        _slideBadgeText.Text = entry.Badge;
        ToolTipService.SetToolTip(_slideBadgeText, entry.Badge);
        _counterText.Text = $"{_index + 1:00} / {_slides.Count:00}";
        _prevButton.IsEnabled = _index > 0;
        _nextButton.IsEnabled = _index < _slides.Count - 1;

        var design = plan.Design!;

        _activeFlows.Clear();
        bool isArch = entry.Kind == SlideKind.Architecture;
        _flowButton.Visibility = isArch ? Visibility.Visible : Visibility.Collapsed;
        _flowButton.IsChecked = false;

        UIElement body = entry.Kind switch
        {
            SlideKind.Overview => BuildOverviewSlide(plan, design),
            SlideKind.Architecture => BuildArchitectureSlide(entry.Group!, entry.Accent),
            SlideKind.Topology => BuildTopologySlide(entry.Group!, entry.Accent),
            _ => BuildCompareSlide(plan, entry.Group!, entry.CompareRight!, entry.Accent, entry.RightAccent)
        };

        if (isArch)
        {
            bool hasEdges = _activeFlows.Count > 0;
            _flowButton.Opacity = Animate && hasEdges ? 1 : 0.68;
            ToolTipService.SetToolTip(_flowButton, !Animate
                ? Loc.Pick("动效已关闭，当前仅显示静态方向箭头", "Motion is off. Arrows show direction.")
                : hasEdges ? Loc.Pick("沿有向连线播放数据流光点", "Animate the direction of data flow.") : Loc.Pick("当前方案暂无连线，添加连线后可播放数据流", "Add links to play the data flow."));
        }

        _stage.Child = body;
        if (_prevSlideIndex >= 0) UpdatePagerButton(_prevSlideIndex, false);
        UpdatePagerButton(_index, true);
        _prevSlideIndex = _index;
        if (animate)
        {
            if (direction != 0)
                Visuals.Reveal(body, direction * 36f, 0f, 300);
            else
                Visuals.ZoomReveal(body, 0.975f, 0f, 10f, 300);
        }
    }

    private void Step(int delta)
    {
        int next = _index + delta;
        if (next >= 0 && next < _slides.Count) ShowSlide(next);
    }

    private void UpdatePagerButton(int index, bool active)
    {
        var button = (Button)_dotsPanel.Children[index];
        button.Background = Brush(active ? 0xFFFFFFFFu : 0x45FFFFFFu);
        button.BorderBrush = Brush(active ? 0x40096ADEu : 0x00FFFFFFu);
        ((TextBlock)button.Content).Foreground = Brush(active ? Aqua : Muted);
        if (active) button.StartBringIntoView();
    }

    private void BuildPager()
    {
        _dotsPanel.Children.Clear();
        for (int i = 0; i < _slides.Count; i++)
        {
            int target = i;
            var slide = _slides[i];
            var pill = new Button
            {
                Background = Brush(0x45FFFFFF),
                BorderBrush = Brush(0x00FFFFFF),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(12),
                MaxWidth = 180,
                Padding = new Thickness(9, 4, 9, 4),
                Content = Single(slide.ShortTitle, 11.5, Muted, true)
            };
            pill.Resources["ButtonBackgroundPointerOver"] = Brush(0xEEFFFFFF);
            pill.Resources["ButtonBackgroundPressed"] = Brush(0xFFF4F8FF);
            pill.Resources["ButtonBorderBrushPointerOver"] = Brush(0x40096ADE);
            pill.Resources["ButtonBorderBrushPressed"] = Brush(0x55096ADEu);
            AutomationProperties.SetName(pill, (Loc.English ? $"Go to slide {i + 1} · {slide.Badge}" : $"跳转到第 {i + 1} 页 {slide.Badge}"));
            ToolTipService.SetToolTip(pill, slide.Badge);
            pill.Click += (_, _) =>
            {
                if (target != _index) ShowSlide(target);
            };
            _dotsPanel.Children.Add(pill);
        }
    }

    private void OnFlowToggleClick(object sender, RoutedEventArgs e)
    {
        if (!Animate)
        {
            _flowButton.IsChecked = false;
            StopFlow();
            return;
        }
        if (_flowButton.IsChecked == true && _activeFlows.Count > 0)
        {
            _flowOn = true;
            _flowPhase = 0;
            _flowIcon.Foreground = _flowLabel.Foreground = Brush(0xFFFFFFFF);
            foreach (var flow in _activeFlows) flow.Dot.Visibility = Visibility.Visible;
            UpdateFlowPositions();
            _flowTimer.Start();
        }
        else
        {
            StopFlow();
        }
    }

    private void StopFlow()
    {
        _flowOn = false;
        _flowTimer.Stop();
        if (_flowButton.IsChecked == true) _flowButton.IsChecked = false;
        _flowIcon.Foreground = _flowLabel.Foreground = Brush(Aqua);
        foreach (var flow in _activeFlows) flow.Dot.Visibility = Visibility.Collapsed;
    }

    private void OnFlowTick(object? sender, object e)
    {
        if (!_flowOn || !Animate || _activeFlows.Count == 0)
        {
            StopFlow();
            return;
        }
        _flowPhase = (_flowPhase + 0.015) % 1.0;
        UpdateFlowPositions();
    }

    private void UpdateFlowPositions()
    {
        foreach (var flow in _activeFlows)
        {
            double t = (_flowPhase + flow.Offset) % 1.0;
            var pos = BezierPoint(flow.P0, flow.P1, flow.P2, flow.P3, t);
            Canvas.SetLeft(flow.Dot, pos.X - 8);
            Canvas.SetTop(flow.Dot, pos.Y - 8);
            flow.Dot.Opacity = Math.Clamp(Math.Sin(t * Math.PI) * 1.35, 0.15, 1.0);
        }
    }

    private static Point BezierPoint(Point p0, Point p1, Point p2, Point p3, double t)
    {
        double u = 1.0 - t;
        double uu = u * u, tt = t * t;
        double uuu = uu * u, ttt = tt * t;
        double x = uuu * p0.X + 3 * uu * t * p1.X + 3 * u * tt * p2.X + ttt * p3.X;
        double y = uuu * p0.Y + 3 * uu * t * p1.Y + 3 * u * tt * p2.Y + ttt * p3.Y;
        return new Point(x, y);
    }

    private void OnPreviewKeyDown(object sender, KeyRoutedEventArgs e)
    {
        switch (e.Key)
        {
            case VirtualKey.Escape:
                e.Handled = true;
                _shell.ClosePresentation();
                break;
            case VirtualKey.Left:
            case VirtualKey.PageUp:
                e.Handled = true;
                Step(-1);
                break;
            case VirtualKey.Right:
            case VirtualKey.PageDown:
                e.Handled = true;
                Step(1);
                break;
            case VirtualKey.Space:
                if (e.OriginalSource is not ButtonBase)
                {
                    e.Handled = true;
                    Step(1);
                }
                break;
        }
    }

    private UIElement BuildOverviewSlide(ProjectPlan plan, WorkspaceDesign design)
    {
        var eyebrow = Single("ARCHITECTURE & TECH STACK OVERVIEW", 10.5, Aqua, true);
        eyebrow.CharacterSpacing = 140;

        var title = Txt(string.IsNullOrWhiteSpace(plan.Name) ? Loc.Pick("未命名项目", "Untitled project") : plan.Name, 32, White, true);

        var pills = Row(8,
            KeynotePill((Loc.English ? $"{plan.Users:N0} expected users" : $"预计 {plan.Users:N0} 人使用"), Aqua, true),
            KeynotePill(plan.Intranet ? Loc.Pick("仅限内网访问", "Intranet only") : Loc.Pick("未限定内网", "No intranet restriction"), plan.Intranet ? Aqua : Lilac, true),
            KeynotePill(plan.WindowsServer ? Loc.Pick("已有 Windows Server", "Windows Server available") : Loc.Pick("未确认 Windows Server", "Windows Server unconfirmed"), plan.WindowsServer ? ColorOf("Host") : Muted, plan.WindowsServer),
            KeynotePill(Loc.Pick("手机访问", "Mobile access"), plan.Mobile ? ColorOf("Client") : Muted, plan.Mobile),
            KeynotePill(Loc.Pick("离线操作", "Offline access"), plan.Offline ? Amber : Muted, plan.Offline),
            KeynotePill(Loc.Pick("实时更新", "Live updates"), plan.Realtime ? Lilac : Muted, plan.Realtime));

        var notesText = string.IsNullOrWhiteSpace(plan.Notes)
            ? Loc.Pick("未填写额外业务说明，以下方案基于选定的技术组件与部署位置整理。", "No business notes. These designs show your components and deployment choices.")
            : plan.Notes.Trim();
        var quoteBar = new Border { Width = 3.5, CornerRadius = new CornerRadius(2), Background = Brush(0xFF096ADE) };
        var quoteBody = Stack(4,
            Single(Loc.Pick("业务背景与需求说明", "Business context"), 11.5, Muted, true),
            Txt(notesText, 14, string.IsNullOrWhiteSpace(plan.Notes) ? Muted : White));
        var quoteCard = Card(Columns(14, (3.5, quoteBar), (-1, quoteBody)), 16, 18, 0xD8FFFFFF);

        var visibleGroups = design.AllGroups();
        var groupGrid = new Grid { ColumnSpacing = 14, RowSpacing = 14 };
        if (visibleGroups.Length <= 1)
        {
            groupGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        }
        else
        {
            groupGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            groupGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        }
        int rows = (visibleGroups.Length + 1) / 2;
        if (visibleGroups.Length <= 1) rows = visibleGroups.Length;
        for (int r = 0; r < rows; r++) groupGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

        for (int i = 0; i < visibleGroups.Length; i++)
        {
            var g = visibleGroups[i];
            var card = BuildGroupSummaryCard(g, GroupAccents[i % GroupAccents.Length]);
            Grid.SetRow(card, visibleGroups.Length <= 1 ? i : i / 2);
            Grid.SetColumn(card, visibleGroups.Length <= 1 ? 0 : i % 2);
            if (visibleGroups.Length > 1 && visibleGroups.Length % 2 != 0 && i == visibleGroups.Length - 1)
                Grid.SetColumnSpan(card, 2);
            groupGrid.Children.Add(card);
        }

        var stack = Stack(16, Stack(6, eyebrow, title), pills, quoteCard, groupGrid);
        if (design.TotalComponents() == 0)
        {
            var gentle = Card(Row(10,
                Symbol("\uE946", 16, Aqua),
                Txt(Loc.Pick("当前购物车为空，退出后可从首页技术栈树、组件库或右侧全局购物车挑选组件。", "The cart is empty. Exit and choose components from Home or Catalog."), 14, White, true)),
                15, 16, 0xE6EAF4FF);
            gentle.BorderBrush = Brush(0x36096ADE);
            stack.Children.Add(gentle);
        }

        stack.MaxWidth = 980;
        stack.Margin = new Thickness(0, 6, 0, 10);
        var scroller = Scroll(stack);
        scroller.VerticalAlignment = VerticalAlignment.Center;
        return scroller;
    }

    private static Border KeynotePill(string label, uint color, bool active)
    {
        uint bg = active ? (0x1CFFFFFF & (color | 0xFF000000)) : 0x7AFFFFFF;
        uint fg = active ? color : 0xFF7B8CA5;
        return new Border
        {
            Background = Brush(bg),
            BorderBrush = Brush(active ? (0x36FFFFFF & (color | 0xFF000000)) : 0x22163868),
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(12),
            Padding = new Thickness(10, 5, 10, 5),
            Child = Single(label, 12, fg, active)
        };
    }

    private Border BuildGroupSummaryCard(PlanGroup group, uint accent)
    {
        var board = group.Board;
        int zones = board.Nodes.Select(n => n.Location).Where(l => l != Studio.Unassigned).Distinct().Count();
        var groupName = Txt(group.Name, 15, accent, true);
        var header = Columns(8,
            (-1, groupName), (0, Chip(board.Nodes.Length == 0 ? Loc.Pick("尚未配置", "Empty") : (Loc.English ? $"{board.Nodes.Length} components" : $"{board.Nodes.Length} 个组件"), accent)));

        var body = Stack(11, header, Line());
        if (board.Nodes.Length == 0)
        {
            body.Children.Add(Txt((Loc.English ? $"{group.Name} has no components yet." : $"{group.Name} 暂未加入组件。"), 13.5, Muted));
        }
        else
        {
            var chips = new Grid { ColumnSpacing = 7, RowSpacing = 6 };
            chips.ColumnDefinitions.Add(new());
            chips.ColumnDefinitions.Add(new());
            for (int i = 0; i < Math.Min(4, board.Nodes.Length); i++)
            {
                if (i % 2 == 0) chips.RowDefinitions.Add(new() { Height = GridLength.Auto });
                var info = Studio.Info(board.Nodes[i].Id);
                var chip = new Border
                {
                    Background = Brush(0xEEFFFFFF),
                    BorderBrush = Brush(0x26163868),
                    BorderThickness = new Thickness(1),
                    CornerRadius = new CornerRadius(10),
                    Padding = new Thickness(8, 4, 8, 4),
                    Child = Columns(5, (16, Mark(info, 16)), (-1, Single(info.Name, 12, White, true)))
                };
                Grid.SetColumn(chip, i % 2);
                Grid.SetRow(chip, i / 2);
                ToolTipService.SetToolTip(chip, info.Name);
                chips.Children.Add(chip);
            }
            body.Children.Add(chips);

            var jump = ActionButton(Loc.Pick("查看架构图", "View architecture"), () =>
            {
                int idx = _slides.FindIndex(s => s.Kind == SlideKind.Architecture && s.Group?.Id == group.Id);
                if (idx >= 0) ShowSlide(idx);
            }, "\uE76C");
            jump.CornerRadius = new CornerRadius(14);
            jump.Padding = new Thickness(11, 6, 11, 6);
            if (jump.Content is StackPanel jsp && jsp.Children.Count == 2)
            {
                jsp.Spacing = 6;
                if (jsp.Children[0] is FontIcon jicon) jicon.FontSize = 12.5;
                if (jsp.Children[1] is TextBlock jtext) jtext.FontSize = 12.5;
            }
            AutomationProperties.SetName(jump, (Loc.English ? $"Show architecture for {group.Name}" : $"查看 {group.Name} 架构图"));
            var extra = board.Nodes.Length > 4 ? (Loc.English ? $" · {board.Nodes.Length - 4} more" : $" · 另有 {board.Nodes.Length - 4} 个组件") : "";
            var stats = Txt((Loc.English ? $"{board.Edges.Length} links · {zones} locations{extra}" : $"{board.Edges.Length} 条连线 · {zones} 个位置{extra}"), 12, Muted);
            body.Children.Add(Columns(8, (-1, stats), (0, jump)));
        }

        var card = Card(body, 16, 18, 0xCCFFFFFF);
        card.BorderBrush = Brush(board.Nodes.Length > 0 ? (0x32FFFFFF & (accent | 0xFF000000)) : 0xCCFFFFFF);
        return card;
    }

    private UIElement BuildArchitectureSlide(PlanGroup group, uint accent)
    {
        var board = group.Board;
        var canvas = new Canvas();
        double maxX = board.Nodes.Max(n => n.X);
        double maxY = board.Nodes.Max(n => n.Y);
        canvas.Width = Math.Max(760, maxX + CardWidth + 44);
        canvas.Height = Math.Max(400, maxY + CardHeight + 44);

        var nodeMap = board.Nodes.ToDictionary(n => n.Id);
        var directions = board.Edges.Select(e => (e.From, e.To)).ToHashSet();
        int edgeIndex = 0;
        foreach (var edge in board.Edges)
        {
            if (!nodeMap.TryGetValue(edge.From, out var fromNode) || !nodeMap.TryGetValue(edge.To, out var toNode))
                continue;

            bool paired = directions.Contains((edge.To, edge.From));
            var (start, c1, c2, end, arrowStart, arrowWing) = ComputeBezier(fromNode, toNode, paired);

            var curve = new PathFigure { StartPoint = start };
            curve.Segments.Add(new BezierSegment { Point1 = c1, Point2 = c2, Point3 = end });

            var arrow = new PathFigure { StartPoint = arrowStart };
            arrow.Segments.Add(new LineSegment { Point = end });
            arrow.Segments.Add(new LineSegment { Point = arrowWing });

            var geo = new PathGeometry();
            geo.Figures.Add(curve);
            geo.Figures.Add(arrow);

            var line = new Path
            {
                Data = geo,
                Stroke = Brush(0xFF5674C4),
                StrokeThickness = 2.0,
                StrokeLineJoin = PenLineJoin.Round,
                IsHitTestVisible = false
            };
            Canvas.SetZIndex(line, 0);
            canvas.Children.Add(line);

            var dot = new Grid { Width = 16, Height = 16, IsHitTestVisible = false, Visibility = Visibility.Collapsed };
            dot.Children.Add(new Ellipse { Width = 16, Height = 16, Fill = Aura(0x99096ADE), IsHitTestVisible = false });
            dot.Children.Add(new Ellipse
            {
                Width = 7,
                Height = 7,
                Fill = Brush(0xFF096ADE),
                Stroke = Brush(0xFFFFFFFF),
                StrokeThickness = 1.2,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
                IsHitTestVisible = false
            });
            Canvas.SetZIndex(dot, 2);
            canvas.Children.Add(dot);
            _activeFlows.Add(new FlowDot(start, c1, c2, end, dot, (edgeIndex++ * 0.23) % 1.0));

            if (!string.IsNullOrWhiteSpace(edge.Label))
            {
                var mid = BezierPoint(start, c1, c2, end, 0.5);
                var pill = new Border
                {
                    Background = Brush(0xF5FFFFFF),
                    BorderBrush = Brush(0x45096ADE),
                    BorderThickness = new Thickness(1),
                    CornerRadius = new CornerRadius(9),
                    Padding = new Thickness(8, 2.5, 8, 2.5),
                    IsHitTestVisible = false,
                    Child = Single(edge.Label, 11, 0xFF1A438A, true)
                };
                pill.Measure(new Size(240, 40));
                Canvas.SetLeft(pill, mid.X - pill.DesiredSize.Width / 2);
                Canvas.SetTop(pill, mid.Y - pill.DesiredSize.Height / 2);
                Canvas.SetZIndex(pill, 3);
                canvas.Children.Add(pill);
            }
        }

        foreach (var node in board.Nodes)
        {
            var info = Studio.Info(node.Id);
            var card = CreateReadOnlyNodeCard(node, info);
            Canvas.SetLeft(card, node.X);
            Canvas.SetTop(card, node.Y);
            Canvas.SetZIndex(card, 4);
            canvas.Children.Add(card);
        }

        var viewbox = new Viewbox
        {
            Stretch = Stretch.Uniform,
            Child = canvas,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center
        };

        var header = Columns(10,
            (-1, Row(9,
                Chip(group.Name, accent),
                Single((Loc.English ? $"{board.Nodes.Length} nodes · {board.Edges.Length} links" : $"{board.Nodes.Length} 个组件 · {board.Edges.Length} 条连线"), 13.5, White, true))),
            (0, Single(Loc.Pick("点击任意组件卡片查看知识指引与原文出处", "Select a component for notes and sources."), 12, Muted)));

        var container = Card(Layout(header, viewbox, null, 10), 16, 20, 0xC6FFFFFF);
        container.BorderBrush = Brush(0xEEFFFFFF);
        return container;
    }

    private Button CreateReadOnlyNodeCard(DesignNode node, ComponentInfo info)
    {
        var (tint, accent) = info.Icon switch
        {
            "Client" => (0xFACBE7FFu, 0xFF135B9Au),
            "Service" => (0xFAE5D8FFu, 0xFF6538A2u),
            "Data" => (0xFAFFE5C7u, 0xFF95420Eu),
            "Host" => (0xFAC6F4EBu, 0xFF116956u),
            _ => (0xFAFFDDF0u, 0xFF943967u)
        };
        var fill = new LinearGradientBrush { StartPoint = new(0, 0), EndPoint = new(1, 0.85) };
        fill.GradientStops.Add(new GradientStop { Color = Brush(tint).Color, Offset = 0 });
        fill.GradientStops.Add(new GradientStop { Color = Color.FromArgb(248, 255, 255, 255), Offset = 1 });

        var cardBorder = new Border
        {
            Width = CardWidth,
            Height = CardHeight,
            CornerRadius = new CornerRadius(15),
            BorderThickness = new Thickness(1.2),
            BorderBrush = Brush(0x5A4D74A1),
            Background = fill,
            Padding = new Thickness(11, 6, 10, 6)
        };

        var row = new Grid { ColumnSpacing = 9 };
        row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(34) });
        row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        row.Children.Add(Mark(info, 34));

        var labels = new StackPanel { VerticalAlignment = VerticalAlignment.Center, Spacing = 2 };
        labels.Children.Add(Single($"{info.Category} · {Loc.Place(node.Location)}", 10.5, accent, true));
        labels.Children.Add(Single(info.Name, 13.5, 0xFF172F54, true));
        Grid.SetColumn(labels, 1);
        row.Children.Add(labels);
        cardBorder.Child = row;

        var button = new Button
        {
            Width = CardWidth,
            Height = CardHeight,
            Padding = new Thickness(0),
            BorderThickness = new Thickness(0),
            Background = Brush(0),
            CornerRadius = new CornerRadius(15),
            Content = cardBorder
        };
        button.Resources["ButtonBackgroundPointerOver"] = Brush(0);
        button.Resources["ButtonBackgroundPressed"] = Brush(0);
        button.Resources["ButtonBorderBrushPointerOver"] = Brush(0);
        button.Resources["ButtonBorderBrushPressed"] = Brush(0);
        button.PointerEntered += (_, _) =>
        {
            cardBorder.BorderBrush = Brush(0xFF096ADE);
            Visuals.AnimateScale(button, 1.03f, (float)(CardWidth / 2), (float)(CardHeight / 2), 190);
        };
        button.PointerExited += (_, _) =>
        {
            cardBorder.BorderBrush = Brush(0x5A4D74A1);
            Visuals.AnimateScale(button, 1f, (float)(CardWidth / 2), (float)(CardHeight / 2), 190);
        };
        AutomationProperties.SetName(button, (Loc.English ? $"{info.Name}, deployed at {Loc.Place(node.Location)}. View details" : $"{info.Name}，部署于 {Loc.Place(node.Location)}，点击查看详情"));
        ToolTipService.SetToolTip(button, (Loc.English ? $"{info.Name} · {Loc.Place(node.Location)}\nView notes and source" : $"{info.Name} · {Loc.Place(node.Location)}\n点击查看知识指引与原文出处"));
        button.Click += (_, _) => ShowNodeFlyout(node, info, button);
        return button;
    }

    private void ShowNodeFlyout(DesignNode node, ComponentInfo info, FrameworkElement anchor)
    {
        var flyout = new Flyout { ShouldConstrainToRootBounds = true };
        var body = Stack(10,
            Row(10, Mark(info, 32), Stack(3, Single(info.Name, 17, White, true), Chip(info.Category, ColorOf(info.Icon)))),
            Line(),
            Txt(Loc.Pick("适用方向", "Use case"), 12, Muted, true),
            Txt(info.Direction, 14, White, true),
            Txt(Loc.Pick("知识指引", "Technical notes"), 12, Muted, true),
            Txt(info.Guidance, 13.5, 0xFF364E70),
            Row(8, Symbol("\uE707", 13, node.Location == Studio.Unassigned ? Amber : Aqua),
                Single((Loc.English ? $"Location · {Loc.Place(node.Location)}" : $"部署位置 · {Loc.Place(node.Location)}"), 12.5, node.Location == Studio.Unassigned ? Amber : Aqua, true)),
            Txt(Loc.Pick("出处 · Jerry 开发笔记", "Source · Jerry’s developer notes"), 11.5, Muted, true),
            Link(info));
        body.MaxWidth = 330;
        body.MinWidth = 270;
        flyout.Content = body;
        flyout.ShowAt(anchor);
    }

    private static (Point Start, Point C1, Point C2, Point End, Point ArrowStart, Point ArrowWing) ComputeBezier(
        DesignNode fromNode, DesignNode toNode, bool paired)
    {
        double w = CardWidth, h = CardHeight;
        var a = new Point(fromNode.X + w / 2, fromNode.Y + h / 2);
        var b = new Point(toNode.X + w / 2, toNode.Y + h / 2);
        double dx = b.X - a.X, dy = b.Y - a.Y;
        double offset = paired ? 8 : 0;

        Point from, to;
        double radius;
        if ((Math.Abs(dx) > w * 2 && Math.Abs(dy) < h) ||
            (Math.Abs(dx) < w + 14 && Math.Abs(dy) < h + 14))
        {
            bool below = (paired && dx < 0) || Math.Min(a.Y, b.Y) < h / 2 + 36;
            from = to = new Point(0, below ? 1 : -1);
            radius = 40;
            a.X -= offset;
            b.X += offset;
        }
        else if (Math.Abs(dy) > h * 3 && Math.Abs(dx) < w)
        {
            bool right = (paired && dy < 0) || Math.Min(a.X, b.X) < w / 2 + 34;
            from = to = new Point(right ? 1 : -1, 0);
            radius = 36;
            a.Y -= offset;
            b.Y += offset;
        }
        else if (Math.Abs(dx) >= w + 14 && Math.Abs(dx) >= Math.Abs(dy) * 1.22)
        {
            from = new Point(Math.Sign(dx), 0);
            to = new Point(-from.X, 0);
            radius = Math.Max(23, (Math.Abs(dx) - w) * 0.55);
            a.Y += from.X * offset;
            b.Y += from.X * offset;
        }
        else
        {
            from = new Point(0, Math.Sign(dy));
            to = new Point(0, -from.Y);
            radius = Math.Max(23, (Math.Abs(dy) - h) * 0.55);
            a.X += from.Y * offset;
            b.X += from.Y * offset;
        }

        var start = new Point(a.X + from.X * w / 2, a.Y + from.Y * h / 2);
        var end = new Point(b.X + to.X * (w / 2 + 3), b.Y + to.Y * (h / 2 + 3));
        var c1 = new Point(start.X + from.X * radius, start.Y + from.Y * radius);
        var c2 = new Point(end.X + to.X * radius, end.Y + to.Y * radius);
        var arrowStart = new Point(end.X + 8 * to.X - 5 * to.Y, end.Y + 8 * to.Y + 5 * to.X);
        var arrowWing = new Point(end.X + 8 * to.X + 5 * to.Y, end.Y + 8 * to.Y - 5 * to.X);
        return (start, c1, c2, end, arrowStart, arrowWing);
    }

    private UIElement BuildTopologySlide(PlanGroup group, uint accent)
    {
        var board = group.Board;
        var locations = board.Nodes.ToDictionary(n => n.Id, n => n.Location);
        var zones = board.Nodes.GroupBy(n => n.Location).OrderBy(g => g.Key == Studio.Unassigned).ToArray();
        var zoneIndex = zones.Select((g, i) => (g.Key, i)).ToDictionary(x => x.Key, x => x.i);

        int assignedZones = locations.Values.Where(x => x != Studio.Unassigned).Distinct().Count();
        var counts = DeploymentRoutes.Count(board.Edges, locations);

        var zoneStack = Stack(10);
        var centers = new double[zones.Length];
        double height = 0;

        for (int i = 0; i < zones.Length; i++)
        {
            var zone = zones[i];
            var nodes = zone.ToArray();
            bool pending = zone.Key == Studio.Unassigned;
            uint zoneAccent = pending ? Amber : Aqua;

            var itemsGrid = new Grid { ColumnSpacing = 6, RowSpacing = 5, Margin = new Thickness(3, 1, 3, 3) };
            itemsGrid.ColumnDefinitions.Add(new ColumnDefinition());
            itemsGrid.ColumnDefinitions.Add(new ColumnDefinition());
            int rows = (nodes.Length + 1) / 2;
            for (int r = 0; r < rows; r++) itemsGrid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(34) });

            for (int j = 0; j < nodes.Length; j++)
            {
                var node = nodes[j];
                var info = Studio.Info(node.Id);
                var btn = new Button
                {
                    HorizontalAlignment = HorizontalAlignment.Stretch,
                    HorizontalContentAlignment = HorizontalAlignment.Stretch,
                    Background = Brush(0xE8FFFFFF),
                    BorderBrush = Brush(0x266886AF),
                    CornerRadius = new CornerRadius(10),
                    Padding = new Thickness(9, 3, 9, 3),
                    Height = 34,
                    Content = Columns(8, (22, Mark(info, 22)), (-1, Single(info.Name, 12.5, White, true)))
                };
                ToolTipService.SetToolTip(btn, (Loc.English ? $"{info.Name} · View details" : $"{info.Name} · 点击查看详情"));
                btn.Click += (_, _) => ShowNodeFlyout(node, info, btn);
                Grid.SetRow(btn, j / 2);
                Grid.SetColumn(btn, j % 2);
                Grid.SetColumnSpan(btn, nodes.Length == 1 ? 2 : 1);
                itemsGrid.Children.Add(btn);
            }

            var header = Columns(8,
                (18, Symbol(pending ? "\uE7BA" : "\uE707", 14, zoneAccent)),
                (-1, Single(Loc.Place(zone.Key), 14, pending ? Amber : White, true)),
                (0, Chip((Loc.English ? $"{nodes.Length} items" : $"{nodes.Length} 项"), zoneAccent)));

            double cardHeight = 46 + 39 * rows + 4;
            var card = Card(Stack(5, header, itemsGrid), 10, 15);
            card.Height = cardHeight;
            card.BorderBrush = Brush(pending ? 0x67E7B465u : 0x55A4C1E9u);
            card.Background = new LinearGradientBrush
            {
                StartPoint = new(0, 0),
                EndPoint = new(1, 0.5),
                GradientStops =
                {
                    new GradientStop { Offset = 0, Color = Brush(pending ? 0xEEFFF1D9u : 0xE5DDEFFFu).Color },
                    new GradientStop { Offset = 1, Color = Brush(pending ? 0xCCFFFAF2u : 0xD7F1EEFFu).Color }
                }
            };

            centers[i] = height + 24;
            zoneStack.Children.Add(card);
            height += cardHeight + zoneStack.Spacing;
        }

        var routes = board.Edges
            .GroupBy(e => (From: zoneIndex[locations[e.From]], To: zoneIndex[locations[e.To]]))
            .Where(g => g.Key.From != g.Key.To)
            .OrderBy(g => Math.Abs(g.Key.From - g.Key.To))
            .ToArray();

        double railWidth = routes.Length == 0 ? 0 : Math.Min(100, 26 + 9 * routes.Length);
        var rail = new Canvas { VerticalAlignment = VerticalAlignment.Top, Width = railWidth, Height = Math.Max(0, height - zoneStack.Spacing) };
        for (int i = 0; i < routes.Length; i++)
        {
            var route = routes[i];
            var (from, to) = route.Key;
            bool pending = DeploymentRoutes.Classify(zones[from].Key, zones[to].Key) == RouteState.Pending;
            double lane = railWidth - 22 - (i % 9) * 8;
            string details = string.Join("\n", route.Select(Studio.EdgeText));
            DrawTopologyArrow(rail, lane, railWidth, centers[from] - 5, centers[to] + 5, pending, details);
        }

        var leftHeader = Columns(8,
            (-1, Columns(8, (22, Icon("Host", 22)), (-1, Single(group.Name, 15, accent, true)))),
            (0, Chip((Loc.English ? $"{assignedZones} locations" : $"{assignedZones} 个位置"), Aqua)),
            (0, Chip((Loc.English ? $"Cross-zone · {counts.CrossZone}" : $"{counts.CrossZone} 条跨区连线"), Lilac)));

        var diagramGrid = Columns(0, (railWidth, rail), (-1, zoneStack));
        var leftCard = Card(Layout(leftHeader, Scroll(diagramGrid), gap: 12), 16, 20, 0xCCFFFFFF);

        var edgesPanel = Stack(8);
        if (board.Edges.Length == 0)
        {
            edgesPanel.Children.Add(Txt(Loc.Pick("当前方案尚未配置连线。", "No links in this design."), 13.5, Muted));
        }
        else
        {
            foreach (var edge in board.Edges)
            {
                string fromLoc = locations[edge.From];
                string toLoc = locations[edge.To];
                var state = DeploymentRoutes.Classify(fromLoc, toLoc);
                var stateColor = state == RouteState.Pending ? Amber : state == RouteState.CrossZone ? Lilac : Muted;
                var row = Card(Stack(5,
                    Txt(Studio.EdgeText(edge), 13, White, true),
                    Columns(6,
                        (-1, Txt($"{Loc.Place(fromLoc)} → {Loc.Place(toLoc)}", 12, Muted)),
                        (0, Chip(state.Caption(), stateColor)))),
                    10, 12, 0xE6FFFFFF);
                edgesPanel.Children.Add(row);
            }
        }

        var rightHeader = Stack(4,
            Single((Loc.English ? $"Connections · {counts.Total}" : $"连接明细 · {counts.Total}"), 15.5, White, true),
            Txt(counts.Summary, 12, Muted));
        var rightCard = Card(Layout(rightHeader, Scroll(edgesPanel), gap: 12), 16, 20, 0xC6FFFFFF);

        return Columns(14, (-1, leftCard), (344, rightCard));
    }

    private static void DrawTopologyArrow(Canvas rail, double x, double width, double start, double end, bool pending, string detail)
    {
        var color = Brush(pending ? Amber : start < end ? Aqua : Lilac);
        double r = 8, dy = Math.Sign(end - start) * r;
        var line = new PathFigure { StartPoint = new Point(width - 3, start) };
        line.Segments.Add(new LineSegment { Point = new Point(x + r, start) });
        line.Segments.Add(new QuadraticBezierSegment { Point1 = new Point(x, start), Point2 = new Point(x, start + dy) });
        line.Segments.Add(new LineSegment { Point = new Point(x, end - dy) });
        line.Segments.Add(new QuadraticBezierSegment { Point1 = new Point(x, end), Point2 = new Point(x + r, end) });
        line.Segments.Add(new LineSegment { Point = new Point(width - 4, end) });
        var route = new Path { Data = new PathGeometry { Figures = { line } }, Stroke = color, StrokeThickness = 1.8 };
        if (pending) route.StrokeDashArray = new DoubleCollection { 3, 3 };
        ToolTipService.SetToolTip(route, detail);
        rail.Children.Add(route);

        var dot = new Ellipse { Width = 6, Height = 6, Fill = color };
        Canvas.SetTop(dot, start - 3);
        Canvas.SetLeft(dot, width - 6);
        rail.Children.Add(dot);

        var arrow = new PathFigure { StartPoint = new Point(width - 10, end - 4.5) };
        arrow.Segments.Add(new LineSegment { Point = new Point(width - 4, end) });
        arrow.Segments.Add(new LineSegment { Point = new Point(width - 10, end + 4.5) });
        rail.Children.Add(new Path
        {
            Data = new PathGeometry { Figures = { arrow } },
            Stroke = color,
            StrokeThickness = 2.0,
            StrokeLineJoin = PenLineJoin.Round
        });
    }

    private UIElement BuildCompareSlide(ProjectPlan plan, PlanGroup left, PlanGroup right, uint leftAccent, uint rightAccent)
    {
        var a = left.Board;
        var b = right.Board;
        var diff = DesignDiff.Compare(a, b);
        var locA = a.Nodes.ToDictionary(n => n.Id, n => n.Location);
        var locB = b.Nodes.ToDictionary(n => n.Id, n => n.Location);

        var kpis = Card(Columns(10,
            (-1, StatCell(Loc.Pick("共用组件", "Shared"), diff.Shared.Length.ToString(), White)),
            (-1, StatCell((Loc.English ? $"{left.Name} only" : $"仅 {left.Name}"), diff.OnlyA.Length.ToString(), leftAccent)),
            (-1, StatCell((Loc.English ? $"{right.Name} only" : $"仅 {right.Name}"), diff.OnlyB.Length.ToString(), rightAccent)),
            (-1, StatCell(Loc.Pick("部署差异", "Moved"), diff.Moved.Length.ToString(), Amber)),
            (-1, StatCell(Loc.Pick("共用连线", "Shared links"), diff.SharedEdges.Length.ToString(), ColorOf("Host")))),
            13, 16, 0xD8FFFFFF);

        // Shared & Location Differences + Review checklist.
        var sharedList = Stack(8);
        if (diff.Shared.Length == 0)
        {
            sharedList.Children.Add(Txt((Loc.English ? $"{left.Name} and {right.Name} have no shared components." : $"{left.Name} 与 {right.Name} 没有共用组件。"), 13.5, Muted));
        }
        else
        {
            foreach (var id in diff.Shared)
            {
                var info = Studio.Info(id);
                bool moved = diff.Moved.Contains(id);
                var sub = moved
                    ? $"{left.Name}: {Loc.Place(locA[id])}   →   {right.Name}: {Loc.Place(locB[id])}"
                    : (Loc.English ? $"Both at {Loc.Place(locA[id])}" : $"两端部署相同：{Loc.Place(locA[id])}");
                sharedList.Children.Add(Card(Columns(9,
                    (26, Mark(info, 26)),
                    (-1, Stack(2, Single(info.Name, 13.5, White, true), Single(sub, 11.5, moved ? Amber : Muted, moved))),
                    (0, Chip(moved ? Loc.Pick("位置不同", "Moved") : Loc.Pick("一致", "Same"), moved ? Amber : ColorOf("Host")))),
                    10, 12, 0xE6FFFFFF));
            }
        }

        var reviewsA = Studio.Review(a, plan).ToArray();
        var reviewsB = Studio.Review(b, plan).ToArray();
        var reviewSection = Stack(6,
            Line(),
            Single(Loc.Pick("决策前核对项", "Before you decide"), 14, White, true),
            Single($"{left.Name}：", 12, leftAccent, true));
        if (reviewsA.Length == 0) reviewSection.Children.Add(Txt(Loc.Pick("• 无待核对项", "• No open checks"), 12.5, ColorOf("Host")));
        else foreach (var r in reviewsA) reviewSection.Children.Add(Txt("• " + r, 12.5, Muted));

        reviewSection.Children.Add(Single($"{right.Name}：", 12, rightAccent, true));
        if (reviewsB.Length == 0) reviewSection.Children.Add(Txt(Loc.Pick("• 无待核对项", "• No open checks"), 12.5, ColorOf("Host")));
        else foreach (var r in reviewsB) reviewSection.Children.Add(Txt("• " + r, 12.5, Muted));

        sharedList.Children.Add(reviewSection);
        var sharedCard = Card(Layout(Single(Loc.Pick("共用组件、部署差异与核对项", "Shared components, locations and checks"), 15.5, White, true), Scroll(sharedList), gap: 10), 15, 18, 0xC8FFFFFF);

        var colA = BuildDiffSideCard((Loc.English ? $"Only in {left.Name}" : $"仅 {left.Name} 独有"), diff.OnlyA, diff.EdgesA, locA, leftAccent);
        var colB = BuildDiffSideCard((Loc.English ? $"Only in {right.Name}" : $"仅 {right.Name} 独有"), diff.OnlyB, diff.EdgesB, locB, rightAccent);

        return Layout(kpis, Columns(14, (-1.15, sharedCard), (-1, colA), (-1, colB)), null, 12);
    }

    private static StackPanel StatCell(string label, string value, uint color) =>
        Stack(2, Single(label, 11.5, Muted, true), Single(value, 22, color, true));

    private static Border BuildDiffSideCard(string title, string[] onlyIds, DesignEdge[] onlyEdges,
        Dictionary<string, string> locations, uint accent)
    {
        var list = Stack(8);
        if (onlyIds.Length == 0)
        {
            list.Children.Add(Txt(Loc.Pick("无独有组件。", "No unique components."), 13.5, Muted));
        }
        else
        {
            foreach (var id in onlyIds)
            {
                var info = Studio.Info(id);
                list.Children.Add(Card(Columns(9,
                    (26, Mark(info, 26)),
                    (-1, Stack(2, Single(info.Name, 13.5, White, true), Single(Loc.Place(locations[id]), 11.5, Muted))),
                    (0, Chip(info.Category, ColorOf(info.Icon)))),
                    10, 12, 0xE6FFFFFF));
            }
        }

        list.Children.Add(Line());
        list.Children.Add(Single((Loc.English ? $"Unique links · {onlyEdges.Length}" : $"独有连线 · {onlyEdges.Length}"), 13.5, White, true));
        if (onlyEdges.Length == 0)
        {
            list.Children.Add(Txt(Loc.Pick("无独有连线。", "No unique links."), 12.5, Muted));
        }
        else
        {
            foreach (var edge in onlyEdges)
            {
                list.Children.Add(Card(Txt(Studio.EdgeText(edge), 12.5, White, true), 9, 11, 0xE0FFFFFF));
            }
        }

        var header = Columns(8, (-1, Txt(title, 13, accent, true)), (0, Single((Loc.English ? $"{onlyIds.Length} items" : $"{onlyIds.Length} 项"), 13, Muted)));
        return Card(Layout(header, Scroll(list), gap: 10), 15, 18, 0xC8FFFFFF);
    }
}
