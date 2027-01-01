using JerryWorkstation.App.Services;
using JerryWorkstation.Core;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Shapes;
using Windows.Foundation;
using static JerryWorkstation.App.Pages.Ui;
using static JerryWorkstation.App.Services.Visuals;

namespace JerryWorkstation.App.Controls;

internal sealed class PresetPreview : UserControl
{
    private readonly WorkspaceDesign _source;
    private readonly Border _graphic = new();
    private readonly StackPanel _details = Stack(7);
    private readonly TextBlock _summary = Txt("", 12.5, Aqua, true);
    private readonly TextBlock _notice = Txt("", 12, Muted);
    private readonly ScrollViewer _scroll;
    public DesignPreset Preset { get; private set; }
    public event Action? Changed;

    public PresetPreview(WorkspaceDesign design)
    {
        _source = design;
        Preset = new DesignPreset(design);
        var choices = new ComboBox
        {
            ItemsSource = Enum.GetValues<Starter>().Select(DesignPreset.Title).ToArray(),
            SelectedIndex = 0, HorizontalAlignment = HorizontalAlignment.Stretch,
            Visibility = Preset.IsExample ? Visibility.Visible : Visibility.Collapsed
        };
        AutomationProperties.SetName(choices, Loc.Pick("选择预制示例", "Choose a starter"));
        var heading = Preset.IsExample ? Loc.Pick("示例适合空分组，确认后才添加组件。", "Explore a starter before adding components.")
            : Loc.Pick("当前分组 · ", "Selected group · ") + design.ActiveGroup().Name;
        var body = Stack(9, Txt(heading, 13, White, true), choices, _summary,
            _graphic, _notice, Line(), _details);
        body.Padding = new Thickness(0, 0, 5, 0);
        _scroll = Scroll(body);
        _scroll.MaxHeight = 405;
        HorizontalContentAlignment = HorizontalAlignment.Stretch;
        Width = 446;
        Content = _scroll;
        choices.SelectionChanged += (_, _) =>
        {
            if (choices.SelectedIndex < 0) return;
            Preset = new DesignPreset(_source, (Starter)choices.SelectedIndex);
            Refresh();
            Changed?.Invoke();
        };
        Refresh();
    }

    private void Refresh()
    {
        var board = Preset.Board;
        _summary.Text = Loc.English
            ? $"{board.Nodes.Length} components    ·    {Preset.NewLinks} new links    ·    {Preset.NewLocations} placements"
            : $"{board.Nodes.Length} 个组件    ·    新增 {Preset.NewLinks} 条连线    ·    补全 {Preset.NewLocations} 个位置";
        _graphic.Child = Diagram(board);
        _notice.Text = !Preset.CanApply
            ? Loc.Pick("已达 12 组上限。仍可预览，腾出分组名额后可创建副本。",
                "All 12 groups are in use. Free a slot to create a copy.")
            : Preset.Existing is { } same
            ? Loc.Pick("已有相同方案，将直接打开 ", "A matching design already exists. Open ") + same.Name
            : Loc.Pick("工作台建议，确认后在新分组中排列节点。保留原分组、手工连线和已分配的位置。",
                "Workstation suggestion. A new group keeps existing links and locations. The original group stays intact.");
        _details.Children.Clear();
        _details.Children.Add(Single(Loc.Pick("架构连线", "Connections"), 13.5, White, true));
        if (board.Edges.Length == 0)
            _details.Children.Add(Txt(Loc.Pick("暂无明确的连线建议，可在画布中手动连接。",
                "No specific link suggested. Connect components on the canvas."), 12, Muted));
        int original = board.Edges.Length - Preset.NewLinks;
        for (int i = 0; i < board.Edges.Length; i++)
        {
            bool added = i >= original;
            var badge = added ? Loc.Pick("建议", "Suggested") : Loc.Pick("已有", "Existing");
            _details.Children.Add(Columns(7, (0, Chip(badge, added ? Aqua : Muted)),
                (-1, Txt(Studio.EdgeText(board.Edges[i]), 12.5, White))));
        }
        _details.Children.Add(Line());
        _details.Children.Add(Single(Loc.Pick("部署位置", "Deployment locations"), 13.5, White, true));
        foreach (var zone in board.Nodes.GroupBy(n => n.Location))
            _details.Children.Add(Columns(8, (145, Txt(Loc.Place(zone.Key), 12.5, Aqua, true)),
                (-1, Txt(string.Join(", ", zone.Select(n => Studio.Info(n.Id).Name)), 12.5, White))));
        _details.Children.Add(Line());
        _details.Children.Add(Single(Loc.Pick("组件原文 · Jerry 开发笔记", "Component references · Chinese"), 13, White, true));
        foreach (var n in board.Nodes)
        {
            var info = Studio.Info(n.Id);
            if (info.Url.Length > 0) _details.Children.Add(Link(info));
        }
        _scroll.ChangeView(null, 0, null, true);
        Reveal(_graphic, 0, 6, 180);
    }

    // Miniature of the exact coordinates in the editable copy. Large diagrams can scroll
    // in both directions without shrinking labels to illegible sizes.
    private static FrameworkElement Diagram(DesignBoard board)
    {
        const double width = 116, height = 69, pitchX = 145, pitchY = 91;
        var points = board.Nodes.ToDictionary(n => n.Id,
            n => new Point(9 + (n.X - 45) * pitchX / 304, 12 + (n.Y - 45) * pitchY / 158));
        var canvas = new Canvas
        {
            Width = points.Values.Max(p => p.X) + width + 9,
            Height = points.Values.Max(p => p.Y) + height + 12,
            HorizontalAlignment = HorizontalAlignment.Center
        };
        foreach (var edge in board.Edges)
        {
            var a = points[edge.From];
            var b = points[edge.To];
            bool vertical = a.X == b.X;
            int sign = Math.Sign(vertical ? b.Y - a.Y : b.X - a.X);
            var start = vertical ? new Point(a.X + width / 2, a.Y + (sign > 0 ? height : 0))
                : new Point(a.X + (sign > 0 ? width : 0), a.Y + height / 2);
            var end = vertical ? new Point(b.X + width / 2, b.Y + (sign < 0 ? height : 0))
                : new Point(b.X + (sign < 0 ? width : 0), b.Y + height / 2);
            var ink = Brush(0xff488ce4);
            canvas.Children.Add(new Line { X1 = start.X, Y1 = start.Y, X2 = end.X, Y2 = end.Y,
                StrokeThickness = 1.7, Stroke = ink });
            var arrow = new Polygon { Fill = ink };
            arrow.Points.Add(end);
            foreach (var offset in new[] { -4, 4 })
                arrow.Points.Add(vertical ? new Point(end.X + offset, end.Y - sign * 7)
                    : new Point(end.X - sign * 7, end.Y + offset));
            canvas.Children.Add(arrow);
        }
        foreach (var node in board.Nodes)
        {
            var info = Studio.Info(node.Id);
            var label = Single(info.Name, 12, White, true);
            var card = Card(Stack(4, Columns(5, (18, Mark(info, 18)), (-1, Single(info.Category, 10.5, ColorOf(info.Icon), true))),
                label), 9, 13, 0xfaffffff);
            card.Width = width;
            card.Height = height;
            card.BorderBrush = Brush(0xffc8dff4);
            ToolTipService.SetToolTip(card, info.Name + " · " + Loc.Place(node.Location));
            Canvas.SetLeft(card, points[node.Id].X);
            Canvas.SetTop(card, points[node.Id].Y);
            canvas.Children.Add(card);
        }
        var viewport = new ScrollViewer
        {
            Content = canvas, HorizontalScrollMode = ScrollMode.Enabled,
            HorizontalScrollBarVisibility = ScrollBarVisibility.Auto, VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
            MaxHeight = 210, HorizontalContentAlignment = HorizontalAlignment.Center
        };
        return Card(viewport, 1, 16, 0xffedf5ff);
    }
}
