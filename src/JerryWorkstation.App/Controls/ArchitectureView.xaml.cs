using System.Numerics;
using JerryWorkstation.App.Services;
using JerryWorkstation.Core;
using Microsoft.UI.Input;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;
using Microsoft.UI.Xaml.Hosting;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using Windows.Foundation;
using Windows.System;
using Windows.UI;
using Windows.UI.Core;
using static JerryWorkstation.App.Services.Visuals;

namespace JerryWorkstation.App.Controls;

public sealed partial class ArchitectureView : UserControl
{
    public event Action<DesignBoard>? Changed;
    public event Action<string>? Inspect;
    public event Action<string>? RemoveRequested;

    private const double CardWidth = 188, CardHeight = 68, Gutter = 36;
    private readonly Dictionary<string, Border> _cards = [];
    private readonly Dictionary<string, Border> _cardPool = [];
    private readonly Dictionary<string, string> _cardLocations = [];
    private readonly List<DesignWire> _wires = [];
    private readonly CanvasHistory _history = new();
    internal CanvasHistory History => _history;
    private readonly Microsoft.UI.Xaml.Shapes.Line _preview = new()
    {
        IsHitTestVisible = false, Stroke = Brush(0xD3247DC4), StrokeThickness = 2,
        StrokeDashArray = new DoubleCollection { 4, 3 }, Visibility = Visibility.Collapsed
    };
    private DesignBoard _board = new([], []);
    private string? _selected;
    private string? _source;
    private DragSession? _drag;
    private int _front = 2;
    private bool _fit = true;
    private bool _hasDisplayed;
    private bool _wasConnectMode;

    private sealed class DragSession(Border card, uint pointerId, Point press)
    {
        public Border Card { get; } = card;
        public uint PointerId { get; } = pointerId;
        public Point Press { get; } = press;
        public double X { get; } = Canvas.GetLeft(card);
        public double Y { get; } = Canvas.GetTop(card);
        public bool Moving { get; set; }
    }

    private void TranslateCanvas()
    {
        AutomationProperties.SetName(ConnectMode, Loc.Pick("连线", "Connect"));
        ToolTipService.SetToolTip(ConnectMode, Loc.Pick("连线 · 依次选择起点和终点", "Choose the start and end nodes"));
        ConnectCaption.Text = Loc.Pick("连线", "Connect");
        AutomationProperties.SetName(ArrangeAction, Loc.Pick("自动排列", "Arrange"));
        ToolTipService.SetToolTip(ArrangeAction, Loc.Pick("自动排列节点并适应窗口", "Auto-arrange and fit to view"));
        ArrangeCaption.Text = Loc.Pick("自动排列", "Arrange");
        AutomationProperties.SetName(EdgeAction, Loc.Pick("管理连线", "Manage links"));
        ToolTipService.SetToolTip(EdgeAction, Loc.Pick("查看或删除连线", "View or remove links"));
        ManageTitle.Text = Loc.Pick("管理连线", "Manage links");
        AutomationProperties.SetName(SnapMode, Loc.Pick("网格吸附", "Snap to grid"));
        ToolTipService.SetToolTip(SnapMode, Loc.Pick("20px 网格吸附 · 拖动时自动对齐", "Snap to a 20 px grid while dragging"));
        SnapCaption.Text = Loc.Pick("吸附", "Snap");
        AutomationProperties.SetName(UndoAction, Loc.Pick("撤销", "Undo"));
        ToolTipService.SetToolTip(UndoAction, Loc.Pick("撤销  Ctrl+Z", "Undo  Ctrl+Z"));
        AutomationProperties.SetName(RedoAction, Loc.Pick("重做", "Redo"));
        ToolTipService.SetToolTip(RedoAction, Loc.Pick("重做  Ctrl+Y", "Redo  Ctrl+Y"));
        AutomationProperties.SetName(ZoomOutButton, Loc.Pick("缩小", "Zoom out"));
        ToolTipService.SetToolTip(ZoomOutButton, Loc.Pick("缩小", "Zoom out"));
        AutomationProperties.SetName(ResetZoomButton, Loc.Pick("重置缩放", "Reset zoom"));
        ToolTipService.SetToolTip(ResetZoomButton, Loc.Pick("重置为 100%", "Reset to 100%"));
        AutomationProperties.SetName(ZoomInButton, Loc.Pick("放大", "Zoom in"));
        ToolTipService.SetToolTip(ZoomInButton, Loc.Pick("放大", "Zoom in"));
        AutomationProperties.SetName(FitClickButton, Loc.Pick("适应窗口", "Fit to view"));
        ToolTipService.SetToolTip(FitClickButton, Loc.Pick("适应窗口", "Fit to view"));
        EmptyTitle.Text = Loc.Pick("画布还是空的", "Empty canvas");
        EmptyHint.Text = Loc.Pick("在组件库加入技术后，即可拖动节点、绘制连线。", "Add components in Catalog to drag and connect them.");
    }

    public ArchitectureView()
    {
        InitializeComponent();
        TranslateCanvas();
        Canvas.SetZIndex(_preview, 10000);
        Graph.Children.Add(_preview);
        Graph.PointerMoved += (_, e) =>
        {
            if (_source != null) PreviewLink(e.GetCurrentPoint(Graph).Position);
        };
        Graph.PointerExited += (_, _) => _preview.Visibility = Visibility.Collapsed;
        Unloaded += (_, _) => CancelDrag();
    }

    internal ArchitectureView(CanvasHistory history) : this() => _history = history;

    public void ResetHistory()
    {
        CancelDrag();
        _history.Clear();
        _hasDisplayed = false;
        UpdateHistoryButtons();
    }

    private void UpdateHistoryButtons()
    {
        UndoAction.IsEnabled = _history.CanUndo;
        RedoAction.IsEnabled = _history.CanRedo;
    }

    internal void SyncHistory(Guid projectId, string groupId, DesignBoard board)
    {
        _history.Synchronize(projectId, groupId, board);
        UpdateHistoryButtons();
    }

    private void CommitEdit(DesignBoard next)
    {
        _history.Record(next);
        _board = next;
        UpdateHistoryButtons();
    }

    private void Undo()
    {
        if (!_history.CanUndo) return;
        CancelDrag();
        ApplyBoardInternal(_history.Undo());
        UpdateHistoryButtons();
        Hint.Text = Loc.Pick("已撤销", "Undone");
        Changed?.Invoke(_board);
    }

    private void Redo()
    {
        if (!_history.CanRedo) return;
        CancelDrag();
        ApplyBoardInternal(_history.Redo());
        UpdateHistoryButtons();
        Hint.Text = Loc.Pick("已重做", "Redone");
        Changed?.Invoke(_board);
    }

    private void UndoClick(object sender, RoutedEventArgs e) => Undo();
    private void RedoClick(object sender, RoutedEventArgs e) => Redo();

    public void Display(DesignBoard board) => RenderBoard(board, allowFit: true);

    private void ApplyBoardInternal(DesignBoard restored) => RenderBoard(restored, allowFit: false);

    private void RenderBoard(DesignBoard board, bool allowFit)
    {
        CancelDrag();
        Connections.Hide();
        ConnectionRows.Children.Clear();
        var prevSize = Bounds();
        bool boardAlreadyDisplayed = _hasDisplayed;
        var nextIds = new HashSet<string>(board.Nodes.Length);
        foreach (var node in board.Nodes) nextIds.Add(node.Id);
        bool nodeSetChanged = _cards.Count != nextIds.Count || nextIds.Any(id => !_cards.ContainsKey(id));

        _board = board;
        _selected = null;
        _source = null;
        _front = 2;
        ConnectMode.IsChecked = false;
        _preview.Visibility = Visibility.Collapsed;

        List<string>? removed = null;
        foreach (var id in _cards.Keys)
        {
            if (!nextIds.Contains(id)) (removed ??= []).Add(id);
        }
        if (removed != null)
        {
            foreach (var id in removed)
            {
                Graph.Children.Remove(_cards[id]);
                _cards.Remove(id);
            }
        }

        List<Border>? addedCards = null;
        foreach (var node in board.Nodes)
        {
            if (!_cards.TryGetValue(node.Id, out var card))
            {
                if (!_cardPool.TryGetValue(node.Id, out card))
                {
                    card = CreateCard(Studio.Info(node.Id));
                    _cardPool[node.Id] = card;
                }
                else
                {
                    Visuals.AnimateScale(card, 1f, (float)(CardWidth / 2), (float)(CardHeight / 2), 0, animate: false);
                }
                _cards.Add(node.Id, card);
                Graph.Children.Add(card);
                if (boardAlreadyDisplayed && _drag == null)
                    (addedCards ??= []).Add(card);
            }
            SetPosition(card, node.X, node.Y);
            Canvas.SetZIndex(card, 2);
            Highlight(card, false);
            if (!_cardLocations.TryGetValue(node.Id, out var loc) || loc != node.Location)
            {
                var info = Studio.Info(node.Id);
                ToolTipService.SetToolTip(card, $"{info.Name}  ·  {Loc.Place(node.Location)}\n{info.Direction}");
                _cardLocations[node.Id] = node.Location;
            }
        }

        bool wasEmptyVisible = EmptyState.Visibility == Visibility.Visible;
        EmptyState.Visibility = board.Nodes.Length == 0 ? Visibility.Visible : Visibility.Collapsed;
        ConnectMode.IsEnabled = board.Nodes.Length >= 2;
        ArrangeAction.IsEnabled = board.Nodes.Length != 0;
        RefreshWires();
        SetHint();
        _hasDisplayed = true;
        if (addedCards != null)
        {
            foreach (var card in addedCards)
            {
                ElementCompositionPreview.GetElementVisual(card).CenterPoint =
                    new Vector3((float)(CardWidth / 2), (float)(CardHeight / 2), 0f);
                Visuals.ZoomReveal(card, 0.90f, 0f, 6f, 240);
            }
        }
        if (boardAlreadyDisplayed && !wasEmptyVisible && EmptyState.Visibility == Visibility.Visible)
            Visuals.Reveal(EmptyState, 0f, -6f, 200);
        if (!allowFit)
        {
            _fit = false;
            ResizeGraph();
            return;
        }
        var nextSize = Bounds();
        bool boundsChanged = Math.Abs(prevSize.Width - nextSize.Width) > 0.5 || Math.Abs(prevSize.Height - nextSize.Height) > 0.5;
        if (_fit || nodeSetChanged || boundsChanged) Fit();
        else ResizeGraph();
    }

    private Border CreateCard(ComponentInfo info)
    {
        var (tint, accent) = info.Icon switch
        {
            "Client" => (0xFACBE7FFu, 0xFF135B9Au),
            "Service" => (0xFAE5D8FFu, 0xFF6538A2u),
            "Data" => (0xFAFFE5C7u, 0xFF95420Eu),
            "Host" => (0xFAC6F4EBu, 0xFF116956u),
            _ => (0xFAFFDDF0u, 0xFF943967u)
        };
        var fill = new LinearGradientBrush { StartPoint = new(0, 0), EndPoint = new(1, .8) };
        fill.GradientStops.Add(new GradientStop { Color = Brush(tint).Color, Offset = 0 });
        fill.GradientStops.Add(new GradientStop { Color = Color.FromArgb(244, 255, 255, 255), Offset = 1 });
        var card = new Border
        {
            Width = CardWidth, Height = CardHeight, CornerRadius = new(15),
            BorderThickness = new(1.2), BorderBrush = Brush(0x554D74A1), Background = fill,
            Padding = new(11, 6, 10, 6), Tag = info.Id, IsTabStop = true,
            UseSystemFocusVisuals = true, ManipulationMode = ManipulationModes.None
        };
        Canvas.SetZIndex(card, 2);
        var row = new Grid { ColumnSpacing = 9 };
        row.ColumnDefinitions.Add(new() { Width = new GridLength(34) });
        row.ColumnDefinitions.Add(new() { Width = new GridLength(1, GridUnitType.Star) });
        row.Children.Add(Pages.Ui.Mark(info, 34));
        var labels = new StackPanel { VerticalAlignment = VerticalAlignment.Center, Spacing = 2 };
        labels.Children.Add(new TextBlock
        {
            Text = info.Category, Foreground = Brush(accent), FontSize = 11,
            TextTrimming = TextTrimming.CharacterEllipsis
        });
        labels.Children.Add(new TextBlock
        {
            Text = info.Name, FontSize = 13.5, FontWeight = Microsoft.UI.Text.FontWeights.SemiBold,
            Foreground = Brush(0xFF172F54), TextTrimming = TextTrimming.CharacterEllipsis
        });
        Grid.SetColumn(labels, 1);
        row.Children.Add(labels);
        row.IsHitTestVisible = false;
        card.Child = row;
        AutomationProperties.SetName(card, $"{info.Category} · {info.Name}");
        ToolTipService.SetToolTip(card, $"{info.Name}\n{info.Direction}");
        card.PointerEntered += (_, _) =>
        {
            Highlight(card, true);
            if (_drag == null)
                Visuals.AnimateScale(card, 1.028f, (float)(CardWidth / 2), (float)(CardHeight / 2), 190);
        };
        card.PointerExited += (_, _) =>
        {
            Highlight(card, false);
            if (_drag == null)
                Visuals.AnimateScale(card, 1f, (float)(CardWidth / 2), (float)(CardHeight / 2), 190);
        };
        card.PointerPressed += StartDrag;
        card.PointerMoved += Drag;
        card.PointerReleased += EndDrag;
        card.PointerCanceled += DragInterrupted;
        card.PointerCaptureLost += DragInterrupted;
        card.RightTapped += NodeRightTapped;
        card.KeyDown += NodeKeyDown;
        return card;
    }

    private void NodeRightTapped(object sender, RightTappedRoutedEventArgs args)
    {
        args.Handled = true;
        var card = (Border)sender;
        var id = (string)card.Tag;
        if (ConnectMode.IsChecked != true) Select(id);

        var menu = new MenuFlyout();
        var inspect = new MenuFlyoutItem { Text = Loc.Pick("查看笔记与出处", "View notes and source"), Icon = new FontIcon { Glyph = "\uE8A5" } };
        inspect.Click += (_, _) => Inspect?.Invoke(id);

        var connect = new MenuFlyoutItem
        {
            Text = Loc.Pick("从此节点连线", "Connect from here"),
            Icon = new FontIcon { Glyph = "\uE71B" },
            IsEnabled = _board.Nodes.Length >= 2
        };
        connect.Click += (_, _) =>
        {
            CancelDrag();
            ConnectMode.IsChecked = true;
            _source = id;
            Select(id);
            SetHint();
        };

        var bringFront = new MenuFlyoutItem { Text = Loc.Pick("置顶显示", "Bring to front"), Icon = new FontIcon { Glyph = "\uE74A" } };
        bringFront.Click += (_, _) => Canvas.SetZIndex(card, ++_front);

        var remove = new MenuFlyoutItem { Text = Loc.Pick("移除组件", "Remove component"), Icon = new SymbolIcon(Symbol.Delete) };
        remove.Click += (_, _) => RemoveRequested?.Invoke(id);

        menu.Items.Add(inspect);
        menu.Items.Add(connect);
        menu.Items.Add(bringFront);
        menu.Items.Add(new MenuFlyoutSeparator());
        menu.Items.Add(remove);
        menu.ShowAt(card, args.GetPosition(card));
    }

    private static void SetPosition(Border card, double x, double y)
    {
        Canvas.SetLeft(card, x);
        Canvas.SetTop(card, y);
    }

    private void Highlight(Border card, bool hover)
    {
        bool selected = (string)card.Tag == (_source ?? _selected);
        card.BorderBrush = Brush(selected ? 0xFF265DD3u : hover ? 0xD46D8ED4u : 0x554D74A1u);
    }

    private void Select(string? id)
    {
        _preview.Visibility = Visibility.Collapsed;
        _selected = id;
        foreach (var card in _cards.Values) Highlight(card, false);
        foreach (var wire in _wires) wire.Highlight(wire.Edge.From == id || wire.Edge.To == id);
    }

    private void StartDrag(object sender, PointerRoutedEventArgs e)
    {
        var point = e.GetCurrentPoint(Graph);
        if (_drag != null || !point.IsInContact || point.Properties.IsRightButtonPressed ||
            point.Properties.IsMiddleButtonPressed) return;
        var card = (Border)sender;
        if (!card.CapturePointer(e.Pointer)) return;
        _drag = new(card, e.Pointer.PointerId, point.Position);
        Visuals.AnimateScale(card, 1f, (float)(CardWidth / 2), (float)(CardHeight / 2), 120);
        card.Focus(FocusState.Pointer);
        Canvas.SetZIndex(card, ++_front);
        if (ConnectMode.IsChecked != true) Select((string)card.Tag);
        e.Handled = true;
    }

    private void Drag(object sender, PointerRoutedEventArgs e)
    {
        if (_drag is not { } d || d.PointerId != e.Pointer.PointerId) return;
        var now = e.GetCurrentPoint(Graph).Position;
        double dx = now.X - d.Press.X, dy = now.Y - d.Press.Y;
        if (!d.Moving && (Math.Abs(dx) + Math.Abs(dy)) * Viewport.ZoomFactor < 5) return;
        d.Moving = true;
        if (ConnectMode.IsChecked == true)
        {
            if (_source == null) Activate((string)d.Card.Tag);
            PreviewLink(now);
            e.Handled = true;
            return;
        }
        // Positions and wire geometry stay in canvas space, including under native touch zoom.
        double rawX = d.X + dx, rawY = d.Y + dy;
        double x = SnapMode.IsChecked == true ? Math.Max(8, Math.Round(rawX / 20.0) * 20.0) : Math.Max(8, rawX);
        double y = SnapMode.IsChecked == true ? Math.Max(8, Math.Round(rawY / 20.0) * 20.0) : Math.Max(8, rawY);
        SetPosition(d.Card, x, y);
        if (x + CardWidth > Graph.Width) Graph.Width = x + CardWidth + Gutter;
        if (y + CardHeight > Graph.Height) Graph.Height = y + CardHeight + Gutter;
        DrawIncident((string)d.Card.Tag);
        e.Handled = true;
    }

    private void PreviewLink(Point destination)
    {
        if (_source == null) return;
        var start = _cards[_source];
        _preview.X1 = Canvas.GetLeft(start) + CardWidth / 2;
        _preview.Y1 = Canvas.GetTop(start) + CardHeight / 2;
        _preview.X2 = destination.X;
        _preview.Y2 = destination.Y;
        _preview.Visibility = Visibility.Visible;
    }

    private void EndDrag(object sender, PointerRoutedEventArgs e)
    {
        if (_drag is not { } d || d.PointerId != e.Pointer.PointerId) return;
        Drag(sender, e);
        _drag = null;
        d.Card.ReleasePointerCapture(e.Pointer);
        e.Handled = true;
        var id = (string)d.Card.Tag;
        if (d.Moving && ConnectMode.IsChecked == true)
        {
            var position = e.GetCurrentPoint(Graph).Position;
            var target = _cards.Values
                .Where(card => new Rect(Canvas.GetLeft(card), Canvas.GetTop(card), CardWidth, CardHeight).Contains(position))
                .MaxBy(Canvas.GetZIndex);
            _preview.Visibility = Visibility.Collapsed;
            if (target != null) Activate((string)target.Tag);
            return;
        }
        if (d.Moving) Move(id, Canvas.GetLeft(d.Card), Canvas.GetTop(d.Card));
        else Activate(id);
    }

    private void DragInterrupted(object sender, PointerRoutedEventArgs e)
    {
        if (_drag?.PointerId == e.Pointer.PointerId) CancelDrag();
    }

    private void CancelDrag()
    {
        if (_drag is not { } d) return;
        _drag = null;
        _preview.Visibility = Visibility.Collapsed;
        d.Card.ReleasePointerCaptures();
        Visuals.AnimateScale(d.Card, 1f, (float)(CardWidth / 2), (float)(CardHeight / 2), 120);
        SetPosition(d.Card, d.X, d.Y);
        DrawIncident((string)d.Card.Tag);
        ResizeGraph();
    }

    private void Move(string id, double x, double y)
    {
        var prev = _board.Nodes.FirstOrDefault(n => n.Id == id);
        var moved = Studio.Move(_board, id, x, y);
        var node = moved.Nodes.First(n => n.Id == id);
        SetPosition(_cards[id], node.X, node.Y);
        DrawIncident(id);
        _fit = false;
        if (prev != null && Math.Abs(prev.X - node.X) < 0.01 && Math.Abs(prev.Y - node.Y) < 0.01)
        {
            ResizeGraph();
            SetHint();
            return;
        }
        CommitEdit(moved);
        ResizeGraph();
        SetHint();
        Changed?.Invoke(_board);
    }

    private void NodeKeyDown(object sender, KeyRoutedEventArgs e)
    {
        var card = (Border)sender;
        var id = (string)card.Tag;
        if (e.Key is VirtualKey.Enter or VirtualKey.Space)
        {
            Activate(id);
            e.Handled = true;
            return;
        }
        if (ConnectMode.IsChecked == true || _drag != null) return;
        var (dx, dy) = e.Key switch
        {
            VirtualKey.Left => (-8, 0), VirtualKey.Right => (8, 0),
            VirtualKey.Up => (0, -8), VirtualKey.Down => (0, 8), _ => (0, 0)
        };
        if (dx == 0 && dy == 0) return;
        Select(id);
        Move(id, Math.Max(8, Canvas.GetLeft(card) + dx), Math.Max(8, Canvas.GetTop(card) + dy));
        card.StartBringIntoView();
        e.Handled = true;
    }

    private void Activate(string id)
    {
        if (ConnectMode.IsChecked != true)
        {
            Select(id);
            SetHint();
            Inspect?.Invoke(id);
            return;
        }
        if (_source == null)
        {
            _source = id;
            Select(id);
            SetHint();
            return;
        }
        var linked = Studio.Connect(_board, _source, id);
        if (linked.Edges.Length == _board.Edges.Length)
        {
            Hint.Text = id == _source ? Loc.Pick("不能连接节点自身，请选择另一个终点。", "Choose a different end node.") : Loc.Pick("已存在这条连线，请选择另一个终点。", "That link already exists. Choose another destination.");
            return;
        }

        var from = _source;
        ConnectMode.IsChecked = false;
        _source = null;
        CommitEdit(linked);
        RefreshWires();
        Select(id);
        Hint.Text = (Loc.English ? $"Connected  {Studio.Info(from).Name} → {Studio.Info(id).Name}  ·  Click the link to edit or remove it" : $"已连接  {Studio.Info(from).Name}  →  {Studio.Info(id).Name}    ·    点击连线可编辑标注或删除");
        Changed?.Invoke(_board);
    }

    private void ConnectClick(object sender, RoutedEventArgs e)
    {
        _source = null;
        Select(null);
        SetHint();
    }

    private void CanvasKeyDown(object sender, KeyRoutedEventArgs e)
    {
        if (e.Key == VirtualKey.Escape)
        {
            CancelDrag();
            ConnectMode.IsChecked = false;
            ConnectClick(sender, e);
            e.Handled = true;
            return;
        }
        if (e.OriginalSource is TextBox) return;
        bool ctrl = InputKeyboardSource.GetKeyStateForCurrentThread(VirtualKey.Control)
            .HasFlag(CoreVirtualKeyStates.Down);
        if (!ctrl) return;
        if (e.Key == VirtualKey.Z)
        {
            Undo();
            e.Handled = true;
        }
        else if (e.Key == VirtualKey.Y)
        {
            Redo();
            e.Handled = true;
        }
    }

    private void BackgroundTap(object sender, TappedRoutedEventArgs e)
    {
        if (e.OriginalSource is not Canvas) return;
        ConnectMode.IsChecked = false;
        ConnectClick(sender, e);
    }

    private void SetHint()
    {
        bool connectMode = ConnectMode.IsChecked == true;
        Hint.Text = connectMode
            ? _source == null ? Loc.Pick("选择连线起点    ·    按 Esc 或点击空白处取消", "Select the start node  ·  Esc or click outside to cancel") : (Loc.English ? $"From {Studio.Info(_source).Name}  ·  Choose a destination  ·  Esc to cancel" : $"从 {Studio.Info(_source).Name} 出发    ·    请选择终点    ·    Esc 取消")
            : _board.Nodes.Length switch
            {
                0 => Loc.Pick("尚未加入组件", "No components yet"),
                1 => Loc.Pick("拖动节点调整位置    ·    再加入一个组件即可连线", "Drag to move  ·  Add another component to connect"),
                _ => (Loc.English ? $"{_board.Nodes.Length} nodes  ·  Drag to move  ·  Click a node or link for details" : $"{_board.Nodes.Length} 个节点    ·    拖动调整位置    ·    点击查看详情    ·    点击连线可删除")
            };
        if (_hasDisplayed && _wasConnectMode != connectMode)
            Visuals.Reveal(Hint, 0f, -6f, 200);
        _wasConnectMode = connectMode;
    }

    private void RefreshWires()
    {
        var edges = new HashSet<(string From, string To)>(_board.Edges.Length);
        foreach (var edge in _board.Edges) edges.Add((edge.From, edge.To));

        var existing = new Dictionary<(string From, string To, bool Paired), DesignWire>(_wires.Count);
        foreach (var wire in _wires) existing[(wire.Edge.From, wire.Edge.To, wire.Paired)] = wire;

        var nextWires = new List<DesignWire>(_board.Edges.Length);
        var kept = new HashSet<DesignWire>();
        foreach (var edge in _board.Edges)
        {
            bool paired = edges.Contains((edge.To, edge.From));
            var fromCard = _cards[edge.From];
            var toCard = _cards[edge.To];
            var key = (edge.From, edge.To, paired);
            if (existing.TryGetValue(key, out var wire) && wire.Connects(fromCard, toCard))
            {
                existing.Remove(key);
                wire.UpdateEdge(edge, EdgeLabel(edge));
                wire.Highlight(false);
                wire.Update();
                nextWires.Add(wire);
                kept.Add(wire);
            }
            else
            {
                DesignWire created = null!;
                created = new DesignWire(edge, fromCard, toCard, paired, EdgeLabel(edge));
                created.AddTo(Graph, (_, args) =>
                {
                    args.Handled = true;
                    ShowWireMenu(created.Edge, args.GetPosition(Graph));
                });
                nextWires.Add(created);
            }
        }
        foreach (var wire in _wires)
        {
            if (!kept.Contains(wire)) wire.RemoveFrom(Graph);
        }
        _wires.Clear();
        _wires.AddRange(nextWires);
        EdgeCount.Text = _board.Edges.Length.ToString();
        EdgeAction.IsEnabled = _board.Edges.Length > 0;
    }

    private void ShowWireMenu(DesignEdge edge, Point position)
    {
        var menu = new MenuFlyout();
        var edit = new MenuFlyoutItem { Text = Loc.Pick("编辑标注…", "Edit label…"), Icon = new FontIcon { Glyph = "\uE70F" } };
        edit.Click += (_, _) => OpenLabelEditor(edge, position);
        var remove = new MenuFlyoutItem { Text = (Loc.English ? $"Remove {EdgeLabel(edge)}" : $"删除  {EdgeLabel(edge)}"), Icon = new SymbolIcon(Symbol.Delete) };
        remove.Click += (_, _) => Disconnect(edge);
        menu.Items.Add(edit);
        menu.Items.Add(remove);
        menu.ShowAt(Graph, position);
    }

    private void OpenLabelEditor(DesignEdge edge, Point? position = null)
    {
        var flyout = new Flyout { Placement = FlyoutPlacementMode.Bottom };
        var title = new TextBlock
        {
            Text = $"{Studio.Info(edge.From).Name}  →  {Studio.Info(edge.To).Name}",
            FontSize = 14,
            FontWeight = Microsoft.UI.Text.FontWeights.SemiBold,
            Foreground = Brush(0xFF172F54),
            TextTrimming = TextTrimming.CharacterEllipsis
        };
        var input = new TextBox
        {
            Text = edge.Label,
            MaxLength = 40,
            PlaceholderText = Loc.Pick("输入连线标注（最多 40 字）", "Link label (up to 40 characters)")
        };
        var error = new TextBlock
        {
            FontSize = 12,
            Foreground = Brush(0xFFC3324C),
            TextWrapping = TextWrapping.Wrap,
            Visibility = Visibility.Collapsed
        };

        void Commit(string raw)
        {
            var nextLabel = raw.Trim();
            if (string.Equals(edge.Label, nextLabel, StringComparison.Ordinal))
            {
                flyout.Hide();
                return;
            }
            try
            {
                var updated = Studio.LabelEdge(_board, edge.From, edge.To, nextLabel);
                CommitEdit(updated);
                var nextEdge = _board.Edges.FirstOrDefault(e => e.From == edge.From && e.To == edge.To)
                    ?? edge with { Label = nextLabel };
                var edgeSet = new HashSet<(string From, string To)>(_board.Edges.Length);
                foreach (var item in _board.Edges) edgeSet.Add((item.From, item.To));
                bool paired = edgeSet.Contains((edge.To, edge.From));
                var wire = _wires.FirstOrDefault(w => w.Edge.From == edge.From && w.Edge.To == edge.To && w.Paired == paired);
                if (wire != null)
                {
                    wire.UpdateEdge(nextEdge, EdgeLabel(nextEdge));
                    wire.Update();
                }
                else
                {
                    RefreshWires();
                }
                Hint.Text = string.IsNullOrEmpty(nextEdge.Label)
                    ? (Loc.English ? $"Label cleared  {EdgeLabel(nextEdge)}" : $"已清除连线标注  {EdgeLabel(nextEdge)}")
                    : (Loc.English ? $"Label updated  {EdgeLabel(nextEdge)}" : $"已更新连线标注  {EdgeLabel(nextEdge)}");
                flyout.Hide();
                Changed?.Invoke(_board);
            }
            catch (ArgumentException ex)
            {
                error.Text = ex.Message;
                error.Visibility = Visibility.Visible;
            }
        }

        Button MakeChip(string text)
        {
            var chip = new Button
            {
                Content = text,
                CornerRadius = new(11),
                Padding = new(9, 4, 9, 4),
                FontSize = 12,
                Background = Brush(0xFFF0F6FF),
                BorderBrush = Brush(0x554D74A1),
                BorderThickness = new(1),
                Foreground = Brush(0xFF284673)
            };
            chip.Click += (_, _) =>
            {
                input.Text = text;
                input.SelectionStart = text.Length;
                error.Visibility = Visibility.Collapsed;
                input.Focus(FocusState.Programmatic);
            };
            return chip;
        }

        var row1 = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 6 };
        row1.Children.Add(MakeChip("HTTPS / JSON"));
        row1.Children.Add(MakeChip(Loc.Pick("SQL 读写", "SQL read/write")));
        row1.Children.Add(MakeChip(Loc.Pick("静态托管", "Static hosting")));
        var row2 = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 6 };
        row2.Children.Add(MakeChip(Loc.Pick("实时推送", "Live updates")));
        row2.Children.Add(MakeChip(Loc.Pick("反向代理", "Reverse proxy")));

        var clear = new Button
        {
            Content = Loc.Pick("清空", "Clear"),
            CornerRadius = new(10),
            Padding = new(12, 6, 12, 6),
            Background = Brush(0xFFF4F7FC),
            BorderBrush = Brush(0x444D74A1),
            BorderThickness = new(1),
            Foreground = Brush(0xFF2A4064)
        };
        clear.Click += (_, _) => Commit(string.Empty);

        var save = new Button
        {
            Content = Loc.Pick("保存", "Save"),
            CornerRadius = new(10),
            Padding = new(14, 6, 14, 6),
            Background = Brush(0xFF096ADE),
            BorderThickness = new(0),
            Foreground = Brush(0xFFFFFFFF)
        };
        save.Click += (_, _) => Commit(input.Text);

        input.KeyDown += (_, args) =>
        {
            if (args.Key != VirtualKey.Enter) return;
            args.Handled = true;
            Commit(input.Text);
        };

        var actions = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            Spacing = 8,
            HorizontalAlignment = HorizontalAlignment.Right
        };
        actions.Children.Add(clear);
        actions.Children.Add(save);

        var body = new StackPanel { Spacing = 8, MinWidth = 260, MaxWidth = 320 };
        body.Children.Add(title);
        body.Children.Add(input);
        body.Children.Add(row1);
        body.Children.Add(row2);
        body.Children.Add(error);
        body.Children.Add(actions);
        flyout.Content = body;
        flyout.Opened += (_, _) =>
        {
            input.Focus(FocusState.Programmatic);
            input.SelectAll();
        };

        var anchor = position ?? new Point(Math.Max(16, Viewport.HorizontalOffset + 140), Math.Max(16, Viewport.VerticalOffset + 20));
        flyout.ShowAt(Graph, new FlyoutShowOptions { Position = anchor });
    }

    private void DrawIncident(string id)
    {
        foreach (var wire in _wires)
            if (wire.Edge.From == id || wire.Edge.To == id) wire.Update();
    }

    private static string EdgeLabel(DesignEdge e) => Studio.EdgeText(e);

    private void EdgesClick(object sender, RoutedEventArgs e)
    {
        ConnectionRows.Children.Clear();
        foreach (var edge in _board.Edges)
        {
            var row = new Grid { ColumnSpacing = 8 };
            row.ColumnDefinitions.Add(new() { Width = new GridLength(1, GridUnitType.Star) });
            row.ColumnDefinitions.Add(new() { Width = GridLength.Auto });
            row.ColumnDefinitions.Add(new() { Width = GridLength.Auto });
            row.Children.Add(new TextBlock
            {
                Text = EdgeLabel(edge), FontSize = 13, TextWrapping = TextWrapping.Wrap,
                VerticalAlignment = VerticalAlignment.Center
            });
            var edit = new Button
            {
                CornerRadius = new(9), Height = 34, Width = 34, Padding = new(0),
                Content = new FontIcon { Glyph = "\uE70F", FontSize = 14, Foreground = Brush(0xFF284673) }
            };
            ToolTipService.SetToolTip(edit, Loc.Pick("编辑标注", "Edit label"));
            AutomationProperties.SetName(edit, (Loc.English ? $"Edit label {EdgeLabel(edge)}" : $"编辑标注 {EdgeLabel(edge)}"));
            Grid.SetColumn(edit, 1);
            edit.Click += (_, _) =>
            {
                Connections.Hide();
                OpenLabelEditor(edge);
            };
            row.Children.Add(edit);

            var delete = new Button
            {
                CornerRadius = new(9), Height = 34, Width = 34, Padding = new(0),
                Content = new FontIcon { Glyph = "\uE74D", FontSize = 14, Foreground = Brush(0xFFC3324C) }
            };
            ToolTipService.SetToolTip(delete, Loc.Pick("删除连线", "Remove link"));
            AutomationProperties.SetName(delete, (Loc.English ? $"Remove {EdgeLabel(edge)}" : $"删除 {EdgeLabel(edge)}"));
            Grid.SetColumn(delete, 2);
            delete.Click += (_, _) => Disconnect(edge);
            row.Children.Add(delete);
            ConnectionRows.Children.Add(row);
        }
    }

    private void Disconnect(DesignEdge edge)
    {
        Connections.Hide();
        var board = Studio.Disconnect(_board, edge.From, edge.To);
        if (_board.Edges.Length == board.Edges.Length) return;
        CommitEdit(board);
        _source = null;
        ConnectMode.IsChecked = false;
        RefreshWires();
        Select(null);
        Hint.Text = (Loc.English ? $"Link removed  {EdgeLabel(edge)}" : $"已删除连线  {EdgeLabel(edge)}");
        Changed?.Invoke(_board);
    }

    private void ArrangeClick(object sender, RoutedEventArgs e)
    {
        CancelDrag();
        var arranged = Studio.Arrange(_board);
        CommitEdit(arranged);
        foreach (var node in _board.Nodes) SetPosition(_cards[node.Id], node.X, node.Y);
        foreach (var wire in _wires) wire.Update();
        ConnectMode.IsChecked = false;
        ConnectClick(sender, e);
        Fit();
        Changed?.Invoke(_board);
    }

    private void ToolsResized(object sender, SizeChangedEventArgs e)
    {
        SnapCaption.Visibility = e.NewSize.Width < 490 ? Visibility.Collapsed : Visibility.Visible;
        ArrangeCaption.Visibility = e.NewSize.Width < 400 ? Visibility.Collapsed : Visibility.Visible;
        ConnectCaption.Visibility = e.NewSize.Width < 340 ? Visibility.Collapsed : Visibility.Visible;
    }

    private (double Width, double Height) Bounds()
    {
        if (_board.Nodes.Length == 0) return (1, 1);
        return (_board.Nodes.Max(n => n.X) + CardWidth + Gutter, _board.Nodes.Max(n => n.Y) + CardHeight + Gutter);
    }

    private void ResizeGraph()
    {
        var size = Bounds();
        Graph.Width = Math.Max(size.Width, Viewport.ActualWidth / Viewport.ZoomFactor);
        Graph.Height = Math.Max(size.Height, Viewport.ActualHeight / Viewport.ZoomFactor);
    }

    private void ViewportResized(object sender, SizeChangedEventArgs e)
    {
        if (_fit) Fit();
        else ResizeGraph();
    }

    private void ViewChanged(object? sender, ScrollViewerViewChangedEventArgs e)
    {
        ZoomLabel.Text = $"{Math.Round(Viewport.ZoomFactor * 100)}%";
        if (!e.IsIntermediate && _drag == null) ResizeGraph();
    }

    private void Fit()
    {
        _fit = true;
        ResizeGraph();
        if (Viewport.ActualWidth < 1 || Viewport.ActualHeight < 1) return;
        var size = Bounds();
        var scale = Math.Min((Viewport.ActualWidth - 4) / size.Width, (Viewport.ActualHeight - 4) / size.Height);
        Viewport.ChangeView(0, 0, (float)Math.Clamp(scale, Viewport.MinZoomFactor, 1), true);
    }

    private void ZoomTo(double factor)
    {
        _fit = false;
        var next = (float)Math.Clamp(factor, Viewport.MinZoomFactor, Viewport.MaxZoomFactor);
        var ratio = next / Viewport.ZoomFactor;
        var x = (Viewport.HorizontalOffset + Viewport.ActualWidth / 2) * ratio - Viewport.ActualWidth / 2;
        var y = (Viewport.VerticalOffset + Viewport.ActualHeight / 2) * ratio - Viewport.ActualHeight / 2;
        Viewport.ChangeView(Math.Max(0, x), Math.Max(0, y), next, true);
    }

    private void ZoomIn(object sender, RoutedEventArgs e) => ZoomTo(Viewport.ZoomFactor + .1);
    private void ZoomOut(object sender, RoutedEventArgs e) => ZoomTo(Viewport.ZoomFactor - .1);
    private void ResetZoom(object sender, RoutedEventArgs e) => ZoomTo(1);
    private void FitClick(object sender, RoutedEventArgs e) => Fit();
}
