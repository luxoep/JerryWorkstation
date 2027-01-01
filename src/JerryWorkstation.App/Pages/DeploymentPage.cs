using JerryWorkstation.App.Services;
using JerryWorkstation.Core;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Windows.Foundation;
using Windows.System;
using static JerryWorkstation.App.Pages.Ui;
using static JerryWorkstation.App.Services.Visuals;
using Path = Microsoft.UI.Xaml.Shapes.Path;

namespace JerryWorkstation.App.Pages;

internal sealed class DeploymentPage : StudioPage
{
    private const uint Amber = 0xff914909;
    private readonly HashSet<string> _folded = [];
    private readonly ScrollViewer _map;
    private readonly ScrollViewer _list;
    private readonly Border _empty;
    private readonly TextBlock _emptyTitle;
    private readonly Grid _workspace;
    private readonly TextBlock _groupChipLabel;
    private readonly Button _applyButton;
    private readonly Border _graph;
    private readonly TextBlock _zoneCountLabel;
    private readonly TextBlock _acrossCountLabel;
    private readonly Border _panel;
    private readonly Border _pendingChip;
    private readonly TextBlock _pendingLabel;
    private readonly StackPanel _rows = Stack(8);
    private readonly StackPanel _mapSection;
    private readonly Grid _diagramGrid;
    private readonly Canvas _rail = new() { VerticalAlignment = VerticalAlignment.Top };
    private readonly StackPanel _zonesStack = Stack(10);
    private readonly TextBlock _pendingNotice;
    private readonly TextBlock _edgesTitle;
    private readonly TextBlock _edgesEmpty;
    private readonly StackPanel _edgesList = Stack(10);
    private readonly Dictionary<string, AssignmentRow> _assignmentPool = new();
    private readonly Dictionary<string, ZoneCard> _zonePool = new();
    private readonly List<Grid> _activeZoneGrids = [];
    private readonly Dictionary<string, Button> _zoneItemPool = new();
    private readonly Dictionary<(string From, string To), EdgeDetailRow> _edgeDetailPool = new();
    private string? _lastGroupId;
    private bool? _lastGlass;
    private DesignNode[] _suggested = [];
    private DesignBoard? _mapBoard;
    private Dictionary<string, string>? _mapLocations;

    public DeploymentPage(MainWindow shell) : base(shell)
    {
        _emptyTitle = Txt("", 18, White, true);
        var emptyStack = Stack(14, Icon("Architecture", 44), _emptyTitle,
            Txt(Loc.Pick("加入组件后，可在这里分配部署位置并查看各位置间的连线。", "Add components to assign locations and see connections between them."), 13, Muted),
            CompactAction(Loc.Pick("打开技术选型", "Open catalog"), () => Goto(Section.Library), "\uE710", true));
        emptyStack.MaxWidth = 420;
        foreach (FrameworkElement item in emptyStack.Children) item.HorizontalAlignment = HorizontalAlignment.Center;
        emptyStack.HorizontalAlignment = HorizontalAlignment.Center;
        emptyStack.VerticalAlignment = VerticalAlignment.Center;
        _empty = Card(emptyStack, 22, 18);
        _empty.Visibility = Visibility.Collapsed;

        var groupChip = Chip("", Lilac);
        _groupChipLabel = (TextBlock)groupChip.Child;
        var title = Stack(3,
            Row(10, Txt(Loc.Pick("部署拓扑", "Topology"), 20, White, true), groupChip),
            Txt(Loc.Pick("按部署位置归组，箭头沿用架构画布连线。", "Grouped by location, using links from the canvas."), 12, Muted));
        _applyButton = CompactAction(Loc.Pick("应用建议位置", "Apply suggestions"), () =>
        {
            var next = Board;
            foreach (var node in _suggested) next = Studio.Assign(next, node.Id, Studio.Info(node.Id).Environment);
            Shell.ChangeBoard(next, (Loc.English ? $"Assigned {_suggested.Length} components to suggested locations" : $"已为 {_suggested.Length} 个待分配组件应用建议位置"));
        }, "\uE945", true);
        _applyButton.Visibility = Visibility.Collapsed;
        ToolTipService.SetToolTip(_applyButton, Loc.Pick("只填入有建议值的待分配组件，保留已设置的位置", "Fill unassigned locations only. Keep all manual assignments."));
        var heading = Columns(10, (-1, title), (0, CompactAction(Loc.Pick("架构画布", "Canvas"), () => Goto(Section.Canvas), "\uE71B")), (0, _applyButton));

        var zoneCountChip = CompactChip("", Aqua);
        _zoneCountLabel = (TextBlock)zoneCountChip.Child;
        var acrossCountChip = CompactChip("", Lilac);
        _acrossCountLabel = (TextBlock)acrossCountChip.Child;
        var graphHeader = Columns(8, (-1, Row(8, Icon("Host", 22), Single(Loc.Pick("位置关系", "Deployment map"), 15, White, true))),
            (0, zoneCountChip), (0, acrossCountChip));

        _diagramGrid = Columns(0, (0, _rail), (-1, _zonesStack));
        _pendingNotice = Txt(Loc.Pick("虚线表示至少一端尚未分配位置。", "Dashed lines have at least one unassigned endpoint."), 11.5, Amber);
        _edgesTitle = Txt("", 12.5, White, true);
        _edgesEmpty = Txt(Loc.Pick("暂无连线。可在架构画布中连接组件。", "No links yet. Connect components on the canvas."), 12, Muted);
        _mapSection = Stack(10, _diagramGrid, _pendingNotice, Line(), _edgesTitle, _edgesEmpty, _edgesList);
        _map = Scroll(_mapSection);
        _graph = Card(Layout(graphHeader, _map, gap: 10), 14, 16);

        _pendingChip = CompactChip("", Amber);
        _pendingLabel = (TextBlock)_pendingChip.Child;
        var listHeader = Stack(3,
            Columns(8, (-1, Txt(Loc.Pick("组件归属", "Components"), 15, White, true)), (0, _pendingChip)),
            Txt(Loc.Pick("点击组件可设置或自定义位置。", "Select a component to set its location."), 12, Muted));
        _list = Scroll(_rows);
        _panel = Card(Layout(listHeader, _list, gap: 10), 14, 16);

        _workspace = Layout(heading, Columns(12, (-1, _graph), (264, _panel)), gap: 12);
        _workspace.Visibility = Visibility.Collapsed;

        var root = new Grid();
        root.Children.Add(_empty);
        root.Children.Add(_workspace);
        Content = root;
    }

    private static Button CompactAction(string label, Action fn, string? glyph = null, bool primary = false)
    {
        var btn = ActionButton(label, fn, glyph, primary);
        btn.CornerRadius = new CornerRadius(14);
        btn.Padding = new Thickness(11, 6, 11, 6);
        if (btn.Content is StackPanel sp && sp.Children.Count == 2)
        {
            sp.Spacing = 6;
            if (sp.Children[0] is FontIcon icon) icon.FontSize = 13;
            if (sp.Children[1] is TextBlock text) text.FontSize = 12.5;
        }
        else if (btn.Content is TextBlock text)
        {
            text.FontSize = 12.5;
        }
        return btn;
    }

    private static Border CompactChip(string label, uint color) => new()
    {
        Background = Brush(0x1cffffff & (color | 0xff000000)),
        CornerRadius = new CornerRadius(10),
        Padding = new Thickness(8, 2.5, 8, 2.5),
        Child = Single(label, 11, color, true),
        HorizontalAlignment = HorizontalAlignment.Left,
        VerticalAlignment = VerticalAlignment.Center
    };

    protected override void Refresh()
    {
        var board = Board;
        bool groupSwitched = _lastGroupId is not null && _lastGroupId != ActiveGroup.Id;
        if (board.Nodes.Length == 0)
        {
            _emptyTitle.Text = (Loc.English ? $"{GroupName} is empty" : $"{GroupName} 还没有组件");
            _empty.Visibility = Visibility.Visible;
            _workspace.Visibility = Visibility.Collapsed;
            _folded.Clear();
            _lastGroupId = ActiveGroup.Id;
            if (groupSwitched) Visuals.Reveal(_empty, 0f, 10f, 250);
            return;
        }
        _empty.Visibility = Visibility.Collapsed;
        _workspace.Visibility = Visibility.Visible;

        if (_lastGroupId != ActiveGroup.Id)
        {
            _folded.Clear();
            if (_map.IsLoaded) _map.ChangeView(null, 0, null, true);
            if (_list.IsLoaded) _list.ChangeView(null, 0, null, true);
            _lastGroupId = ActiveGroup.Id;
        }
        if (_lastGlass != Shell.Glass)
        {
            _graph.Background = Glass(Shell.Glass, true);
            _panel.Background = Glass(Shell.Glass);
            _lastGlass = Shell.Glass;
        }

        var remaining = board.Nodes.Where(n => n.Location == Studio.Unassigned).ToArray();
        _suggested = remaining.Where(n => HasSuggestion(Studio.Info(n.Id))).ToArray();
        _groupChipLabel.Text = GroupName;
        _applyButton.Visibility = _suggested.Length > 0 ? Visibility.Visible : Visibility.Collapsed;

        var locations = board.Nodes.ToDictionary(n => n.Id, n => n.Location);
        int count = locations.Values.Where(x => x != Studio.Unassigned).Distinct().Count();
        _zoneCountLabel.Text = (Loc.English ? $"{count} locations" : $"{count} 个位置");

        uint pendingColor = remaining.Length == 0 ? ColorOf("Host") : Amber;
        _pendingLabel.Text = remaining.Length == 0 ? Loc.Pick("全部已分配", "All assigned") : (Loc.English ? $"{remaining.Length} pending" : $"{remaining.Length} 项待分配");
        _pendingLabel.Foreground = Brush(pendingColor);
        _pendingChip.Background = Brush(0x1cffffff & (pendingColor | 0xff000000));

        bool sameOrder = _rows.Children.Count == board.Nodes.Length;
        for (int i = 0; i < board.Nodes.Length; i++)
        {
            var node = board.Nodes[i];
            if (!_assignmentPool.TryGetValue(node.Id, out var row))
            {
                row = new AssignmentRow(node, r => EditLocation(r.Button, r.Node, r.Info));
                _assignmentPool[node.Id] = row;
            }
            row.Update(node);
            if (sameOrder && !ReferenceEquals(_rows.Children[i], row.Button))
                sameOrder = false;
        }
        if (!sameOrder)
        {
            _rows.Children.Clear();
            foreach (var node in board.Nodes)
                _rows.Children.Add(_assignmentPool[node.Id].Button);
        }

        BuildMap(board, locations);
        if (groupSwitched) Visuals.Reveal(_workspace, 0f, 10f, 250);
    }

    private static bool HasSuggestion(ComponentInfo info) =>
        !string.IsNullOrWhiteSpace(info.Environment) && info.Environment != Studio.Unassigned;

    private void EditLocation(Button anchor, DesignNode node, ComponentInfo info)
    {
        var flyout = new Flyout();
        var input = new TextBox
        {
            Header = Loc.Pick("部署位置", "Deployment location"), PlaceholderText = Loc.Pick("输入位置名称，最多 60 个字符", "Location name (up to 60 characters)"), MaxLength = 60,
            Text = node.Location == Studio.Unassigned ? "" : Loc.Place(node.Location), CornerRadius = new(10)
        };
        var error = Txt("", 12, 0xFFAF1736);
        error.Visibility = Visibility.Collapsed;
        void Save(string value)
        {
            DesignBoard next;
            // A translated suggestion still identifies the same stored zone.
            string zone = Board.Nodes.Select(n => n.Location).Append(info.Environment)
                .FirstOrDefault(z => z != Studio.Unassigned && Loc.Place(z) == value) ?? value;
            try { next = Studio.Assign(Board, node.Id, zone); }
            catch (ArgumentException ex)
            {
                error.Text = ex.Message;
                error.Visibility = Visibility.Visible;
                return;
            }
            flyout.Hide();
            Shell.ChangeBoard(next, (Loc.English ? $"Location updated for {info.Name}" : $"{info.Name} 的部署位置已更新"));
        }
        var save = CompactAction(Loc.Pick("应用", "Apply"), () => Save(input.Text), "\uE73E", true);
        save.IsEnabled = input.Text.Length > 0;
        input.TextChanged += (_, _) => save.IsEnabled = !string.IsNullOrWhiteSpace(input.Text);
        input.KeyDown += (_, e) =>
        {
            if (e.Key != VirtualKey.Enter || !save.IsEnabled) return;
            e.Handled = true;
            Save(input.Text);
        };
        var fields = Stack(10, Row(9, Mark(info, 26), Txt(info.Name, 15, White, true)), input);
        if (HasSuggestion(info))
            fields.Children.Add(CompactAction((Loc.English ? $"Use {Loc.Place(info.Environment)}" : $"采用建议 · {Loc.Place(info.Environment)}"), () => Save(info.Environment), "\uE945"));
        var other = Board.Nodes.Select(n => n.Location).Distinct().Where(x => x != node.Location && x != Studio.Unassigned).ToArray();
        if (other.Length > 0)
        {
            var reuse = new ComboBox
            {
                PlaceholderText = Loc.Pick("选择已有位置", "Choose an existing location"), ItemsSource = other.Select(Loc.Place).ToArray(), CornerRadius = new(10),
                HorizontalAlignment = HorizontalAlignment.Stretch
            };
            AutomationProperties.SetName(reuse, Loc.Pick("选择已有位置", "Choose an existing location"));
            reuse.SelectionChanged += (_, _) =>
            {
                if (reuse.SelectedItem is string location) input.Text = location;
            };
            fields.Children.Add(reuse);
        }
        var clear = CompactAction(Loc.Pick("移回待分配", "Clear assignment"), () => Save(Studio.Unassigned));
        clear.IsEnabled = node.Location != Studio.Unassigned;
        fields.Children.Add(error);
        fields.Children.Add(Columns(8, (-1, clear), (0, save)));
        fields.Width = 276;
        flyout.Content = fields;
        flyout.ShowAt(anchor);
    }

    private void BuildMap(DesignBoard board, Dictionary<string, string> locations, string? expandedLocation = null)
    {
        _mapBoard = board;
        _mapLocations = locations;

        foreach (var grid in _activeZoneGrids) grid.Children.Clear();
        _activeZoneGrids.Clear();
        _zonesStack.Children.Clear();

        var zones = board.Nodes.GroupBy(n => n.Location).OrderBy(g => g.Key == Studio.Unassigned).ToArray();
        var index = zones.Select((g, i) => (g.Key, i)).ToDictionary(x => x.Key, x => x.i);
        var centers = new double[zones.Length];
        double height = 0;
        for (int i = 0; i < zones.Length; i++)
        {
            var zone = zones[i];
            if (!_zonePool.TryGetValue(zone.Key, out var block))
            {
                block = new ZoneCard(zone.Key, location =>
                {
                    bool expanding = !_folded.Add(location);
                    if (expanding) _folded.Remove(location);
                    if (_mapBoard is not null && _mapLocations is not null)
                        BuildMap(_mapBoard, _mapLocations, expanding ? location : null);
                });
                _zonePool[zone.Key] = block;
            }
            block.Update(zone.ToArray(), _folded.Contains(zone.Key), _zoneItemPool, _activeZoneGrids, Shell.Inspect);
            if (expandedLocation == zone.Key) block.RevealBody();
            centers[i] = height + 22;
            _zonesStack.Children.Add(block.Card);
            height += block.Card.Height + _zonesStack.Spacing;
        }

        // Only group parallel links. The detail list retains every source and target,
        // including links that stay within a single location.
        var routes = board.Edges
            .GroupBy(e => (From: index[locations[e.From]], To: index[locations[e.To]]))
            .Where(g => g.Key.From != g.Key.To).OrderBy(g => Math.Abs(g.Key.From - g.Key.To)).ToArray();
        double width = routes.Length == 0 ? 0 : Math.Min(98, 26 + 9 * routes.Length);
        _diagramGrid.ColumnDefinitions[0].Width = new GridLength(width);
        _rail.Children.Clear();
        _rail.Height = Math.Max(0, height - _zonesStack.Spacing);
        bool hasDashedRoute = false;
        for (int i = 0; i < routes.Length; i++)
        {
            var route = routes[i];
            var (from, to) = route.Key;
            bool pending = DeploymentRoutes.Classify(zones[from].Key, zones[to].Key) == RouteState.Pending;
            hasDashedRoute |= pending;
            double lane = width - 22 - (i % 9) * 8;
            string details = string.Join("\n", route.Select(Studio.EdgeText));
            DrawArrow(_rail, lane, width, centers[from] - 5, centers[to] + 5, pending, details);
        }

        _pendingNotice.Visibility = hasDashedRoute ? Visibility.Visible : Visibility.Collapsed;
        var counts = DeploymentRoutes.Count(board.Edges, locations);
        _acrossCountLabel.Text = (Loc.English ? $"Cross-zone · {counts.CrossZone}" : $"{counts.CrossZone} 条跨区连线");
        _edgesTitle.Text = counts.Total == 0 ? Loc.Pick("连接明细", "Connections") : (Loc.English ? $"Connections · {counts.Total}  {counts.Summary}" : $"连接明细 · {counts.Total}　{counts.Summary}");
        _edgesEmpty.Visibility = board.Edges.Length == 0 ? Visibility.Visible : Visibility.Collapsed;
        _edgesList.Visibility = board.Edges.Length == 0 ? Visibility.Collapsed : Visibility.Visible;

        bool sameEdges = _edgesList.Children.Count == board.Edges.Length;
        for (int i = 0; i < board.Edges.Length; i++)
        {
            var edge = board.Edges[i];
            if (!_edgeDetailPool.TryGetValue((edge.From, edge.To), out var detail))
            {
                detail = new EdgeDetailRow(edge);
                _edgeDetailPool[(edge.From, edge.To)] = detail;
            }
            detail.Update(edge, locations[edge.From], locations[edge.To]);
            if (sameEdges && !ReferenceEquals(_edgesList.Children[i], detail.Root))
                sameEdges = false;
        }
        if (!sameEdges)
        {
            _edgesList.Children.Clear();
            foreach (var edge in board.Edges)
                _edgesList.Children.Add(_edgeDetailPool[(edge.From, edge.To)].Root);
        }
    }

    private sealed class AssignmentRow
    {
        public DesignNode Node { get; private set; }
        public ComponentInfo Info { get; }
        public Button Button { get; }
        private readonly TextBlock _location;
        private readonly TextBlock _suggestion;

        public AssignmentRow(DesignNode node, Action<AssignmentRow> onEdit)
        {
            Node = node;
            Info = Studio.Info(node.Id);
            _location = Single("", 11.5, Amber, true);
            _suggestion = Single(HasSuggestion(Info) ? (Loc.English ? $"Suggested · {Loc.Place(Info.Environment)}" : $"建议放在 {Loc.Place(Info.Environment)}") : "", 11, Muted);
            var labels = Stack(2, Single(Info.Name, 12.5, White, true), _location, _suggestion);
            Button = new Button
            {
                HorizontalAlignment = HorizontalAlignment.Stretch, HorizontalContentAlignment = HorizontalAlignment.Stretch,
                Background = Brush(0xDCFFFFFF), BorderBrush = Brush(0x2543689D),
                CornerRadius = new(13), Padding = new(10, 8, 10, 8),
                Content = Columns(9, (26, Mark(Info, 26)), (-1, labels), (16, Ui.Symbol("\uE70F", 13, Muted)))
            };
            Button.PointerEntered += (_, _) => Visuals.GlideTo(Button, 2.5f, 0f, 180);
            Button.PointerExited += (_, _) => Visuals.GlideTo(Button, 0f, 0f, 180);
            Button.Click += (_, _) => onEdit(this);
        }

        public void Update(DesignNode node)
        {
            Node = node;
            bool pending = node.Location == Studio.Unassigned;
            _location.Text = Loc.Place(node.Location);
            _location.Foreground = Brush(pending ? Amber : Aqua);
            _suggestion.Visibility = pending && HasSuggestion(Info) ? Visibility.Visible : Visibility.Collapsed;
            AutomationProperties.SetName(Button, (Loc.English ? $"Change location of {Info.Name}, currently {Loc.Place(node.Location)}" : $"设置 {Info.Name} 的部署位置，当前为{Loc.Place(node.Location)}"));
            ToolTipService.SetToolTip(Button, $"{Info.Name} · {Loc.Place(node.Location)}");
        }
    }

    private sealed class ZoneCard
    {
        public Border Card { get; }
        private readonly string _location;
        private readonly Button _header;
        private readonly TextBlock _count;
        private readonly FontIcon _chevron;
        private readonly Grid _itemsGrid;

        public ZoneCard(string location, Action<string> toggle)
        {
            _location = location;
            bool pending = location == Studio.Unassigned;
            uint accent = pending ? Amber : Aqua;
            _count = Single("", 11.5, Muted);
            _chevron = Ui.Symbol("\uE70D", 11, Muted);
            _header = new Button
            {
                HorizontalAlignment = HorizontalAlignment.Stretch, HorizontalContentAlignment = HorizontalAlignment.Stretch,
                Background = Brush(0x00FFFFFF), BorderThickness = new(0), CornerRadius = new(11),
                Padding = new(8, 0, 8, 0), Height = 32,
                Content = Columns(8, (16, Ui.Symbol(pending ? "\uE7BA" : "\uE707", 14, accent)),
                    (-1, Single(Loc.Place(location), 13.5, pending ? Amber : White, true)), (0, _count), (14, _chevron))
            };
            _header.Click += (_, _) => toggle(_location);
            ToolTipService.SetToolTip(_header, Loc.Place(location));

            _itemsGrid = new Grid { ColumnSpacing = 6, RowSpacing = 5, Margin = new(3, 0, 3, 3) };
            _itemsGrid.ColumnDefinitions.Add(new());
            _itemsGrid.ColumnDefinitions.Add(new());

            var content = Stack(3, _header, _itemsGrid);
            Card = Ui.Card(content, 5, 15);
            Card.BorderBrush = Brush(pending ? 0x67E7B465u : 0x55A4C1E9u);
            Card.Background = new LinearGradientBrush
            {
                StartPoint = new(0, 0), EndPoint = new(1, .5),
                GradientStops =
                {
                    new GradientStop { Offset = 0, Color = Brush(pending ? 0xEEFFF1D9u : 0xE5DDEFFFu).Color },
                    new GradientStop { Offset = 1, Color = Brush(pending ? 0xCCFFFAF2u : 0xD7F1EEFFu).Color }
                }
            };
        }

        public void Update(DesignNode[] nodes, bool folded, Dictionary<string, Button> itemPool,
            List<Grid> activeGrids, Action<string> inspect)
        {
            _count.Text = (Loc.English ? $"{nodes.Length} items" : $"{nodes.Length} 项");
            _chevron.Glyph = folded ? "\uE76C" : "\uE70D";
            AutomationProperties.SetName(_header, (folded ? Loc.Pick("展开 ", "Expand ") : Loc.Pick("折叠 ", "Collapse ")) + Loc.Place(_location));

            double height = 44;
            if (folded)
            {
                _itemsGrid.Visibility = Visibility.Collapsed;
            }
            else
            {
                int rows = (nodes.Length + 1) / 2;
                while (_itemsGrid.RowDefinitions.Count < rows) _itemsGrid.RowDefinitions.Add(new() { Height = new(32) });
                while (_itemsGrid.RowDefinitions.Count > rows) _itemsGrid.RowDefinitions.RemoveAt(_itemsGrid.RowDefinitions.Count - 1);
                _itemsGrid.Visibility = Visibility.Visible;
                activeGrids.Add(_itemsGrid);
                for (int i = 0; i < nodes.Length; i++)
                {
                    var id = nodes[i].Id;
                    if (!itemPool.TryGetValue(id, out var btn))
                    {
                        var info = Studio.Info(id);
                        btn = new Button
                        {
                            HorizontalAlignment = HorizontalAlignment.Stretch, HorizontalContentAlignment = HorizontalAlignment.Stretch,
                            Background = Brush(0xDEFFFFFF), BorderBrush = Brush(0x216886AF), CornerRadius = new(10),
                            Padding = new(8, 3, 8, 3), Height = 32,
                            Content = Columns(7, (20, Mark(info, 20)), (-1, Single(info.Name, 12, White, true)))
                        };
                        ToolTipService.SetToolTip(btn, (Loc.English ? $"{info.Name} · Details" : $"{info.Name} · 查看详情"));
                        AutomationProperties.SetName(btn, (Loc.English ? $"View {info.Name} details" : $"查看 {info.Name} 的详情"));
                        btn.Click += (_, _) => inspect(info.Id);
                        itemPool[id] = btn;
                    }
                    Grid.SetRow(btn, i / 2);
                    Grid.SetColumn(btn, i % 2);
                    Grid.SetColumnSpan(btn, nodes.Length == 1 ? 2 : 1);
                    _itemsGrid.Children.Add(btn);
                }
                height = 45 + 37 * rows;
            }
            Card.Height = height;
        }

        public void RevealBody() => Visuals.Reveal(_itemsGrid, 0f, -6f, 220);
    }

    private sealed class EdgeDetailRow
    {
        public StackPanel Root { get; }
        private readonly TextBlock _fromLocation;
        private readonly TextBlock _toLocation;
        private readonly TextBlock _label = Txt("", 11.5, Muted);
        private readonly TextBlock _state = Single("", 11.5, Muted, true);

        public EdgeDetailRow(DesignEdge edge)
        {
            (var fromPanel, _fromLocation) = Endpoint(edge.From);
            (var toPanel, _toLocation) = Endpoint(edge.To);
            Root = Stack(4,
                Columns(10, (-1, fromPanel), (22, Ui.Symbol("\uE72A", 13, Aqua)), (-1, toPanel)),
                Columns(8, (0, _state), (-1, _label)));
        }

        private static (Grid Panel, TextBlock Location) Endpoint(string id)
        {
            var info = Studio.Info(id);
            var location = Single("", 11, Muted);
            var panel = Columns(8, (22, Mark(info, 22)), (-1, Stack(1, Single(info.Name, 12, White, true), location)));
            return (panel, location);
        }

        public void Update(DesignEdge edge, string fromLocation, string toLocation)
        {
            _fromLocation.Text = Loc.Place(fromLocation);
            _fromLocation.Foreground = Brush(fromLocation == Studio.Unassigned ? Amber : Muted);
            _toLocation.Text = Loc.Place(toLocation);
            _toLocation.Foreground = Brush(toLocation == Studio.Unassigned ? Amber : Muted);
            var state = DeploymentRoutes.Classify(fromLocation, toLocation);
            _state.Text = state.Caption();
            _state.Foreground = Brush(state == RouteState.Pending ? Amber : state == RouteState.CrossZone ? Lilac : Muted);
            _label.Text = edge.Label;
            ToolTipService.SetToolTip(Root, $"{Studio.EdgeText(edge)}\n{Loc.Place(fromLocation)} → {Loc.Place(toLocation)} · {_state.Text}");
        }
    }

    private static void DrawArrow(Canvas rail, double x, double width, double start, double end, bool pending, string detail)
    {
        var color = Brush(pending ? Amber : start < end ? Aqua : Lilac);
        double r = 8, dy = Math.Sign(end - start) * r;
        var line = new PathFigure { StartPoint = new(width - 3, start) };
        line.Segments.Add(new LineSegment { Point = new(x + r, start) });
        line.Segments.Add(new QuadraticBezierSegment { Point1 = new(x, start), Point2 = new(x, start + dy) });
        line.Segments.Add(new LineSegment { Point = new(x, end - dy) });
        line.Segments.Add(new QuadraticBezierSegment { Point1 = new(x, end), Point2 = new(x + r, end) });
        line.Segments.Add(new LineSegment { Point = new(width - 4, end) });
        var route = new Path { Data = new PathGeometry { Figures = { line } }, Stroke = color, StrokeThickness = 1.6 };
        if (pending) route.StrokeDashArray = new DoubleCollection { 3, 3 };
        ToolTipService.SetToolTip(route, detail);
        rail.Children.Add(route);
        var dot = new Microsoft.UI.Xaml.Shapes.Ellipse { Width = 6, Height = 6, Fill = color };
        Canvas.SetTop(dot, start - 3);
        Canvas.SetLeft(dot, width - 6);
        rail.Children.Add(dot);
        var arrow = new PathFigure { StartPoint = new(width - 10, end - 4.5) };
        arrow.Segments.Add(new LineSegment { Point = new(width - 4, end) });
        arrow.Segments.Add(new LineSegment { Point = new(width - 10, end + 4.5) });
        rail.Children.Add(new Path
        {
            Data = new PathGeometry { Figures = { arrow } }, Stroke = color,
            StrokeThickness = 2.0, StrokeLineJoin = PenLineJoin.Round
        });
    }
}
