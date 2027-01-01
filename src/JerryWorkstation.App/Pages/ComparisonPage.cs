using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;
using JerryWorkstation.App.Services;
using JerryWorkstation.Core;
using static JerryWorkstation.App.Pages.Ui;
using static JerryWorkstation.App.Services.Visuals;

namespace JerryWorkstation.App.Pages;

internal sealed class ComparisonPage : StudioPage
{
    private sealed record GroupOption(string Id, string Name)
    {
        public override string ToString() => Name;
    }

    private readonly ComboBox _leftCombo;
    private readonly ComboBox _rightCombo;
    private readonly Button _copyButton;
    private readonly Border _statsCard;
    private readonly Border _singleBanner;
    private readonly TextBlock _statShared;
    private readonly TextBlock _statOnlyLeft;
    private readonly TextBlock _statOnlyRight;
    private readonly TextBlock _statSharedEdges;
    private readonly TextBlock _statMoved;
    private readonly Grid _bodyGrid;
    private readonly SidePanel _panelLeft;
    private readonly SidePanel _panelRight;
    private string? _leftGroupId;
    private string? _rightGroupId;
    private string? _prevLeftGroupId;
    private string? _prevRightGroupId;
    private (string Id, string Name)[] _lastGroupOptions = [];
    private bool _syncingSelectors;
    private bool? _lastGlass;

    public ComparisonPage(MainWindow shell) : base(shell)
    {
        _leftCombo = new ComboBox
        {
            MinWidth = 126,
            MaxWidth = 174,
            CornerRadius = new CornerRadius(10),
            FontSize = 12.5,
            Padding = new Thickness(10, 4, 8, 4),
            VerticalAlignment = VerticalAlignment.Center
        };
        AutomationProperties.SetName(_leftCombo, Loc.Pick("左侧对比方案", "Left design"));
        _leftCombo.SelectionChanged += (_, _) =>
        {
            if (_syncingSelectors || _leftCombo.SelectedItem is not GroupOption opt) return;
            SelectSide(opt.Id, true);
        };

        _rightCombo = new ComboBox
        {
            MinWidth = 126,
            MaxWidth = 174,
            CornerRadius = new CornerRadius(10),
            FontSize = 12.5,
            Padding = new Thickness(10, 4, 8, 4),
            VerticalAlignment = VerticalAlignment.Center
        };
        AutomationProperties.SetName(_rightCombo, Loc.Pick("右侧对比方案", "Right design"));
        _rightCombo.SelectionChanged += (_, _) =>
        {
            if (_syncingSelectors || _rightCombo.SelectedItem is not GroupOption opt) return;
            SelectSide(opt.Id, false);
        };

        _copyButton = CompactAction(Loc.Pick("左侧复制到右侧", "Copy left to right"), () =>
        {
            if (_leftGroupId is not null && _rightGroupId is not null && _leftGroupId != _rightGroupId)
                Shell.CopyGroupConfirm(_leftGroupId, _rightGroupId);
        }, "\uE8C8");

        var heading = Columns(10,
            (-1, Row(10,
                Txt(Loc.Pick("方案对比", "Compare"), 20, White, true),
                _leftCombo,
                Single("vs", 12.5, Muted, true),
                _rightCombo)),
            (0, _copyButton));

        _statShared = Single("", 12.5, White, true);
        _statOnlyLeft = Single("", 12.5, Aqua, true);
        _statOnlyRight = Single("", 12.5, Lilac, true);
        _statSharedEdges = Single("", 12.5, White, true);
        _statMoved = Single("", 12.5, 0xff994f09, true);
        _statsCard = Card(Columns(8,
            (-1, _statShared),
            (-1, _statOnlyLeft),
            (-1, _statOnlyRight),
            (-1, _statSharedEdges),
            (-1, _statMoved)), 10, 13);

        _singleBanner = Card(Row(10,
            Ui.Symbol("\uE946", 15, Aqua),
            Txt(Loc.Pick("当前只有 1 个方案分组。在右侧全局购物车点击「+」新建第二个自定义分组后即可并排对比。", "Select + in the cart to add a second group for comparison."), 12.5, White, true)),
            12, 14, 0xE6EAF4FF);
        _singleBanner.BorderBrush = Brush(0x36096ADE);
        _singleBanner.Visibility = Visibility.Collapsed;

        _panelLeft = new SidePanel(shell, Aqua);
        _panelRight = new SidePanel(shell, Lilac);
        _bodyGrid = Columns(14, (-1, _panelLeft.Card), (-1, _panelRight.Card));

        Content = Layout(Stack(10, heading, _statsCard, _singleBanner), _bodyGrid, gap: 12);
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

    private void SelectSide(string id, bool leftSide)
    {
        if (Design.AllGroups().Length < 2) return;
        var next = Design.SelectComparison(id, leftSide);
        if (!ReferenceEquals(next, Design))
            Shell.ChangeDesign(next, Loc.Pick("对比方案已同步到导出和演示", "Presentation and report comparison updated"));
    }

    protected override void Refresh()
    {
        var groups = Design.AllGroups();
        if (groups.Length == 0) return;

        var (left, selection) = Design.Comparison();
        var right = selection ?? left;
        _leftGroupId = left.Id;
        _rightGroupId = selection?.Id;
        _leftCombo.IsEnabled = _rightCombo.IsEnabled = selection is not null;
        _rightCombo.PlaceholderText = Loc.Pick("待添加方案", "Add a group");
        SyncSelectors(groups);

        bool singleGroup = groups.Length < 2;
        bool sameGroup = left.Id == right.Id;
        bool leftChanged = _prevLeftGroupId is not null && _prevLeftGroupId != _leftGroupId;
        bool rightChanged = _prevRightGroupId is not null && _prevRightGroupId != _rightGroupId;
        bool wasSingleBannerVisible = _singleBanner.Visibility == Visibility.Visible;

        _copyButton.IsEnabled = !sameGroup && left.Board.Nodes.Length > 0;
        _singleBanner.Visibility = singleGroup ? Visibility.Visible : Visibility.Collapsed;
        _statsCard.Visibility = singleGroup ? Visibility.Collapsed : Visibility.Visible;

        if (singleGroup)
        {
            _panelRight.Card.Visibility = Visibility.Collapsed;
            _bodyGrid.ColumnSpacing = 0;
            _bodyGrid.ColumnDefinitions[1].Width = new GridLength(0);
        }
        else
        {
            _panelRight.Card.Visibility = Visibility.Visible;
            _bodyGrid.ColumnSpacing = 14;
            _bodyGrid.ColumnDefinitions[1].Width = new GridLength(1, GridUnitType.Star);
        }

        var diff = DesignDiff.Compare(left.Board, right.Board);
        _statShared.Text = (Loc.English ? $"Shared {diff.Shared.Length}" : $"共用组件 {diff.Shared.Length}");
        _statOnlyLeft.Text = (Loc.English ? $"{left.Name} only · {diff.OnlyA.Length}" : $"仅 {left.Name} {diff.OnlyA.Length}");
        _statOnlyRight.Text = (Loc.English ? $"{right.Name} only · {diff.OnlyB.Length}" : $"仅 {right.Name} {diff.OnlyB.Length}");
        _statSharedEdges.Text = (Loc.English ? $"Shared links {diff.SharedEdges.Length}" : $"共用连线 {diff.SharedEdges.Length}");
        _statMoved.Text = (Loc.English ? $"Moved {diff.Moved.Length}" : $"部署差异 {diff.Moved.Length}");

        bool updateGlass = _lastGlass != Shell.Glass;
        _panelLeft.Update(left, diff, singlePreview: sameGroup, Shell.Plan, updateGlass, Shell.Glass);
        if (!singleGroup)
            _panelRight.Update(right, diff, singlePreview: sameGroup, Shell.Plan, updateGlass, Shell.Glass);
        _lastGlass = Shell.Glass;

        if (_prevLeftGroupId is not null && !wasSingleBannerVisible && _singleBanner.Visibility == Visibility.Visible)
            Visuals.Reveal(_singleBanner, 0f, -8f, 240);
        if (leftChanged)
            Visuals.Reveal(_panelLeft.Card, 0f, 10f, 240);
        if (rightChanged && !singleGroup)
            Visuals.Reveal(_panelRight.Card, 0f, 10f, 240);
        if ((leftChanged || rightChanged) && !singleGroup)
            Visuals.Reveal(_statsCard, 0f, 6f, 220);

        _prevLeftGroupId = _leftGroupId;
        _prevRightGroupId = _rightGroupId;
    }

    private void SyncSelectors(PlanGroup[] groups)
    {
        var nextOptions = groups.Select(g => (g.Id, g.Name)).ToArray();
        bool listChanged = nextOptions.Length != _lastGroupOptions.Length
            || !nextOptions.SequenceEqual(_lastGroupOptions);

        _syncingSelectors = true;
        try
        {
            if (listChanged)
            {
                _lastGroupOptions = nextOptions;
                var items = nextOptions.Select(o => new GroupOption(o.Id, o.Name)).ToArray();
                _leftCombo.ItemsSource = items;
                _rightCombo.ItemsSource = items;
            }

            int leftIndex = Array.FindIndex(nextOptions, o => o.Id == _leftGroupId);
            int rightIndex = Array.FindIndex(nextOptions, o => o.Id == _rightGroupId);
            if (_leftCombo.SelectedIndex != leftIndex) _leftCombo.SelectedIndex = leftIndex;
            if (_rightCombo.SelectedIndex != rightIndex) _rightCombo.SelectedIndex = rightIndex;
        }
        finally
        {
            _syncingSelectors = false;
        }
    }

    private sealed class SidePanel
    {
        private readonly MainWindow _shell;
        private readonly uint _color;
        private readonly TextBlock _title;
        private readonly TextBlock _summary;
        private readonly TextBlock _emptyText;
        private readonly StackPanel _filledPanel;
        private readonly StackPanel _nodesPanel;
        private readonly TextBlock _edgesEmptyText;
        private readonly StackPanel _edgesPanel;
        private readonly TextBlock _checksEmptyText;
        private readonly StackPanel _checksPanel;
        private readonly Dictionary<string, NodeRow> _nodePool = new();
        private readonly List<EdgeRow> _edgePool = [];
        private readonly List<TextBlock> _checkPool = [];

        public Border Card { get; }

        public SidePanel(MainWindow shell, uint color)
        {
            _shell = shell;
            _color = color;
            _title = Single("", 16, color, true);
            _summary = Single("", 12, Muted);
            var head = Columns(10, (-1, _title), (0, _summary));

            _emptyText = Txt("", 13, Muted);
            _nodesPanel = Stack(8);
            _edgesEmptyText = Txt(Loc.Pick("此方案尚未绘制连线。", "No links in this design."), 12.5, Muted);
            _edgesPanel = Stack(8);
            _checksEmptyText = Txt(Loc.Pick("当前无待核对项。", "No open checks."), 12.5, Muted);
            _checksPanel = Stack(8);
            _filledPanel = Stack(10, _nodesPanel, Line(), Txt(Loc.Pick("架构连线", "Architecture links"), 14, White, true),
                _edgesEmptyText, _edgesPanel, Line(), Txt(Loc.Pick("工作台核对项", "Design checks"), 14, White, true),
                _checksEmptyText, _checksPanel);

            var content = Stack(10, _emptyText, _filledPanel);
            Card = Ui.Card(Layout(head, Scroll(content), gap: 10), 13, 15);
        }

        public void Update(PlanGroup group, DesignDiff diff, bool singlePreview, ProjectPlan plan, bool updateGlass, bool glass)
        {
            if (updateGlass) Card.Background = Ui.Glass(glass);
            _title.Text = group.Name;
            var board = group.Board;
            _summary.Text = (Loc.English ? $"{board.Nodes.Length} nodes · {board.Edges.Length} links" : $"{board.Nodes.Length} 个组件 · {board.Edges.Length} 条连线");
            _emptyText.Text = (Loc.English ? $"{group.Name} is empty. Copy another design or add components from Catalog." : $"{group.Name} 还没有组件。可复制其他分组，或在右侧全局购物车挑选技术。");

            if (board.Nodes.Length == 0)
            {
                _emptyText.Visibility = Visibility.Visible;
                _filledPanel.Visibility = Visibility.Collapsed;
                return;
            }

            _emptyText.Visibility = Visibility.Collapsed;
            _filledPanel.Visibility = Visibility.Visible;

            var orderedNodes = board.Nodes.OrderBy(n => diff.Shared.Contains(n.Id)).ToArray();
            bool sameNodes = _nodesPanel.Children.Count == orderedNodes.Length;
            for (int i = 0; i < orderedNodes.Length; i++)
            {
                var n = orderedNodes[i];
                if (!_nodePool.TryGetValue(n.Id, out var row))
                {
                    row = new NodeRow(Studio.Info(n.Id), _shell);
                    _nodePool[n.Id] = row;
                }
                var common = diff.Shared.Contains(n.Id);
                var changed = !singlePreview && diff.Moved.Contains(n.Id);
                var tag = singlePreview ? Loc.Pick("当前", "Current") : changed ? Loc.Pick("部署不同", "Moved") : common ? Loc.Pick("共用", "Shared") : (Loc.English ? $"{group.Name} only" : $"仅 {group.Name}");
                uint tagColor = singlePreview ? _color : changed ? 0xff994f09u : common ? Muted : _color;
                row.Update(group.Id, n.Location, changed ? 0xff994f09u : Muted, tag, tagColor);
                if (sameNodes && !ReferenceEquals(_nodesPanel.Children[i], row.Card))
                    sameNodes = false;
            }
            if (!sameNodes)
            {
                _nodesPanel.Children.Clear();
                foreach (var n in orderedNodes)
                    _nodesPanel.Children.Add(_nodePool[n.Id].Card);
            }

            _edgesEmptyText.Visibility = board.Edges.Length == 0 ? Visibility.Visible : Visibility.Collapsed;
            _edgesPanel.Visibility = board.Edges.Length == 0 ? Visibility.Collapsed : Visibility.Visible;
            while (_edgePool.Count < board.Edges.Length) _edgePool.Add(new EdgeRow());
            for (int i = 0; i < board.Edges.Length; i++)
            {
                var edge = board.Edges[i];
                bool same = diff.SharedEdges.Contains(edge);
                string edgeTag = singlePreview ? Loc.Pick("当前", "Current") : same ? Loc.Pick("共用", "Shared") : (Loc.English ? $"{group.Name} only" : $"仅 {group.Name}");
                uint edgeTagColor = singlePreview ? _color : same ? Muted : _color;
                _edgePool[i].Update(Studio.EdgeText(edge), edgeTag, edgeTagColor);
            }
            while (_edgesPanel.Children.Count < board.Edges.Length)
                _edgesPanel.Children.Add(_edgePool[_edgesPanel.Children.Count].Root);
            while (_edgesPanel.Children.Count > board.Edges.Length)
                _edgesPanel.Children.RemoveAt(_edgesPanel.Children.Count - 1);

            var checks = Studio.Review(board, plan).ToArray();
            _checksEmptyText.Visibility = checks.Length == 0 ? Visibility.Visible : Visibility.Collapsed;
            _checksPanel.Visibility = checks.Length == 0 ? Visibility.Collapsed : Visibility.Visible;
            while (_checkPool.Count < checks.Length) _checkPool.Add(Txt("", 12.5, Muted));
            for (int i = 0; i < checks.Length; i++)
                _checkPool[i].Text = "•  " + checks[i];
            while (_checksPanel.Children.Count < checks.Length)
                _checksPanel.Children.Add(_checkPool[_checksPanel.Children.Count]);
            while (_checksPanel.Children.Count > checks.Length)
                _checksPanel.Children.RemoveAt(_checksPanel.Children.Count - 1);
        }

        private sealed class NodeRow
        {
            public Border Card { get; }
            private readonly TextBlock _location;
            private readonly Border _tagChip;
            private readonly TextBlock _tagLabel;
            private string _groupId = "";

            public NodeRow(ComponentInfo info, MainWindow shell)
            {
                _location = Single("", 11, Muted);
                _tagChip = CompactChip("", Muted);
                _tagLabel = (TextBlock)_tagChip.Child;

                var infoBtn = Round("\uE946", Loc.Pick("查看 ", "View ") + info.Name + Loc.Pick(" 依据", " source"), () => shell.InspectIn(info.Id, _groupId));
                infoBtn.Width = infoBtn.Height = 28;
                infoBtn.CornerRadius = new CornerRadius(14);
                if (infoBtn.Content is FontIcon icon) icon.FontSize = 13;

                var row = Columns(10, (0, Mark(info, 28)),
                    (-1, Stack(2, Single(info.Name, 13.5, White, true), _location)),
                    (0, _tagChip),
                    (0, infoBtn));
                Card = Ui.Card(row, 10, 12, 0xb2ffffff);
            }

            public void Update(string groupId, string location, uint locationColor, string tag, uint tagColor)
            {
                _groupId = groupId;
                _location.Text = Loc.Place(location);
                _location.Foreground = Brush(locationColor);
                _tagLabel.Text = tag;
                _tagLabel.Foreground = Brush(tagColor);
                _tagChip.Background = Brush(0x1cffffff & (tagColor | 0xff000000));
            }
        }

        private sealed class EdgeRow
        {
            public Grid Root { get; }
            private readonly TextBlock _label;
            private readonly Border _tagChip;
            private readonly TextBlock _tagLabel;

            public EdgeRow()
            {
                _label = Txt("", 12.5);
                _tagChip = CompactChip("", Muted);
                _tagLabel = (TextBlock)_tagChip.Child;
                Root = Columns(8, (-1, _label), (0, _tagChip));
            }

            public void Update(string text, string tag, uint tagColor)
            {
                _label.Text = text;
                _tagLabel.Text = tag;
                _tagLabel.Foreground = Brush(tagColor);
                _tagChip.Background = Brush(0x1cffffff & (tagColor | 0xff000000));
            }
        }

        private static Border CompactChip(string label, uint color) => new()
        {
            Background = Brush(0x1cffffff & (color | 0xff000000)),
            CornerRadius = new CornerRadius(9),
            Padding = new Thickness(8, 2, 8, 2),
            Child = Single(label, 11, color, true),
            HorizontalAlignment = HorizontalAlignment.Left,
            VerticalAlignment = VerticalAlignment.Center
        };
    }
}
