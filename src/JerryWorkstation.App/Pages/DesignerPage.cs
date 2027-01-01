using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using JerryWorkstation.Core;
using JerryWorkstation.App.Controls;
using JerryWorkstation.App.Services;
using static JerryWorkstation.App.Pages.Ui;

namespace JerryWorkstation.App.Pages;

internal sealed class DesignerPage : StudioPage
{
    private readonly ArchitectureView _diagram;
    internal CanvasHistory History => _diagram.History;
    private readonly TextBlock _groupChipLabel;
    private readonly TextBlock _stats = Single("", 12, Muted);
    private readonly TextBlock _emptyTitle = Txt("", 18, White, true);
    private readonly Border _empty;
    private readonly Grid _host = new();
    private DesignBoard? _displayed;
    private string? _lastGroupId;
    private Guid? _lastProjectId;

    public DesignerPage(MainWindow shell, CanvasHistory? history = null) : base(shell)
    {
        _diagram = history == null ? new() : new(history);
        if (history != null)
        {
            _lastGroupId = ActiveGroup.Id;
            _lastProjectId = Shell.Plan.Id;
        }
        var groupChip = Chip("", Aqua);
        groupChip.MaxWidth = 136;
        _groupChipLabel = (TextBlock)groupChip.Child;

        var top = Columns(10,
            (-1, Columns(9, (0, Txt(Loc.Pick("架构画布", "Canvas"), 20, White, true)), (0, groupChip), (-1, _stats))),
            (0, CompactAction(Loc.Pick("预制效果", "Preview"), Shell.PreviewPresets, "\uE8BD")),
            (0, CompactAction(Loc.Pick("添加组件", "Add"), () => Goto(Section.Library), "\uE710")),
            (0, CompactAction(Loc.Pick("部署拓扑", "Topology"), () => Goto(Section.Topology), "\uE753", true)));

        _diagram.Inspect += id => Shell.Inspect(id);
        _diagram.RemoveRequested += id => Shell.Remove(id);
        _diagram.Changed += updated =>
        {
            _displayed = updated;
            Shell.ChangeBoard(updated, Loc.Pick("架构已调整", "Architecture updated"), false);
            UpdateStats(updated);
        };

        var emptyStack = Stack(14, Icon("Architecture", 44), _emptyTitle,
            Txt(Loc.Pick("在右侧全局购物车或组件库中加入技术后，即可在画布中拖动组件、连接依赖。", "Add components from Catalog, then drag nodes and draw links."), 13, Muted),
            CompactAction(Loc.Pick("打开技术选型", "Open catalog"), () => Goto(Section.Library), "\uE710", true));
        emptyStack.MaxWidth = 420;
        foreach (FrameworkElement item in emptyStack.Children) item.HorizontalAlignment = HorizontalAlignment.Center;
        emptyStack.HorizontalAlignment = HorizontalAlignment.Center;
        emptyStack.VerticalAlignment = VerticalAlignment.Center;
        _empty = Card(emptyStack, 22, 18);
        _empty.Visibility = Visibility.Collapsed;
        _diagram.Visibility = Visibility.Collapsed;
        _host.Children.Add(_empty);
        _host.Children.Add(_diagram);

        Content = Layout(top, _host, gap: 12);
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

    private void UpdateStats(DesignBoard board) =>
        _stats.Text = (Loc.English ? $"{board.Nodes.Length} nodes · {board.Edges.Length} links" : $"{board.Nodes.Length} 个组件 · {board.Edges.Length} 条连线");

    internal void ResetHistory()
    {
        _diagram.ResetHistory();
        SyncHistory();
    }

    internal void SyncHistory() => _diagram.SyncHistory(Shell.Plan.Id, ActiveGroup.Id, Board);

    protected override void Refresh()
    {
        _groupChipLabel.Text = GroupName;
        UpdateStats(Board);
        _emptyTitle.Text = (Loc.English ? $"{GroupName} is empty" : $"{GroupName} 还没有组件");

        bool groupSwitched = _lastGroupId is not null && _lastGroupId != ActiveGroup.Id;
        if (_lastGroupId != ActiveGroup.Id || _lastProjectId != Shell.Plan.Id)
        {
            _lastGroupId = ActiveGroup.Id;
            _lastProjectId = Shell.Plan.Id;
            _diagram.ResetHistory();
        }

        SyncHistory();
        if (ReferenceEquals(Board, _displayed))
        {
            if (groupSwitched) Visuals.Reveal(_host, 0f, 10f, 250);
            return;
        }
        bool hadDisplayed = _displayed is not null;
        bool wasEmpty = _empty.Visibility == Visibility.Visible;
        _displayed = Board;
        bool empty = Board.Nodes.Length == 0;
        _empty.Visibility = empty ? Visibility.Visible : Visibility.Collapsed;
        _diagram.Visibility = empty ? Visibility.Collapsed : Visibility.Visible;
        _diagram.Display(Board);

        if (groupSwitched)
            Visuals.Reveal(_host, 0f, 10f, 250);
        else if (hadDisplayed && wasEmpty != empty)
            Visuals.Reveal(empty ? _empty : _diagram, 0f, 10f, 250);
    }
}
