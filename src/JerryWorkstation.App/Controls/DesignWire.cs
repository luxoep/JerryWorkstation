using JerryWorkstation.Core;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using Windows.Foundation;
using static JerryWorkstation.App.Services.Visuals;
using Path = Microsoft.UI.Xaml.Shapes.Path;

namespace JerryWorkstation.App.Controls;

// The visible curve and the wider transparent touch target share coordinates.
// Only the points of existing segments change while a connected node is dragged.
internal sealed class DesignWire
{
    public DesignEdge Edge { get; private set; }
    public bool Paired => _paired;
    internal bool Connects(Border from, Border to) => ReferenceEquals(_from, from) && ReferenceEquals(_to, to);
    private readonly Border _from;
    private readonly Border _to;
    private readonly bool _paired;
    private readonly Path _line = new() { StrokeThickness = 1.8, IsHitTestVisible = false, StrokeLineJoin = PenLineJoin.Round };
    private readonly Path _hit = new() { Stroke = Brush(0x01000000), StrokeThickness = 22 };
    private readonly TextBlock _badgeText = new() { FontSize = 10.5, Foreground = Brush(0xFF284673) };
    private readonly Border _badge;
    private readonly PathFigure _curve = new();
    private readonly PathFigure _area = new();
    private readonly PathFigure _arrow = new();
    private readonly BezierSegment _segment = new();
    private readonly BezierSegment _touch = new();
    private readonly LineSegment _tip = new();
    private readonly LineSegment _wing = new();
    private TappedEventHandler? _tap;
    private Point _mid;
    private bool _active;
    private bool _hover;

    public DesignWire(DesignEdge edge, Border source, Border target, bool paired, string label)
    {
        Edge = edge;
        _from = source;
        _to = target;
        _paired = paired;
        _badge = new Border
        {
            Background = Brush(0xF7FFFFFF),
            BorderBrush = Brush(0x66A4C1E9),
            BorderThickness = new(1),
            CornerRadius = new(9),
            Padding = new(8, 2, 8, 2),
            IsHitTestVisible = false,
            Child = _badgeText,
            Visibility = Visibility.Collapsed
        };
        Canvas.SetZIndex(_line, 0);
        Canvas.SetZIndex(_hit, 1);
        Canvas.SetZIndex(_badge, 1);
        _curve.Segments.Add(_segment);
        _area.Segments.Add(_touch);
        _arrow.Segments.Add(_tip);
        _arrow.Segments.Add(_wing);
        var stroke = new PathGeometry();
        stroke.Figures.Add(_curve);
        stroke.Figures.Add(_arrow);
        _line.Data = stroke;
        var hit = new PathGeometry();
        hit.Figures.Add(_area);
        _hit.Data = hit;
        UpdateEdge(edge, label);
        _hit.PointerEntered += (_, _) => { _hover = true; Highlight(_active); };
        _hit.PointerExited += (_, _) => { _hover = false; Highlight(_active); };
        Highlight(false);
        Update();
    }

    public void UpdateEdge(DesignEdge edge, string tooltip)
    {
        Edge = edge;
        ToolTipService.SetToolTip(_hit, (Loc.English ? $"{tooltip}\nClick to edit the label or remove this link" : $"{tooltip}\n点击可编辑标注或删除连线"));
        if (string.IsNullOrWhiteSpace(edge.Label))
        {
            _badgeText.Text = string.Empty;
            _badge.Visibility = Visibility.Collapsed;
        }
        else
        {
            var text = edge.Label.Trim();
            bool changed = _badgeText.Text != text || _badge.Visibility != Visibility.Visible;
            _badgeText.Text = text;
            _badge.Visibility = Visibility.Visible;
            if (changed) _badge.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
            PositionBadge();
        }
    }

    public void AddTo(Canvas graph, TappedEventHandler tap)
    {
        _tap = tap;
        _hit.Tapped += tap;
        graph.Children.Add(_line);
        graph.Children.Add(_hit);
        graph.Children.Add(_badge);
    }

    public void RemoveFrom(Canvas graph)
    {
        if (_tap != null)
        {
            _hit.Tapped -= _tap;
            _tap = null;
        }
        graph.Children.Remove(_badge);
        graph.Children.Remove(_hit);
        graph.Children.Remove(_line);
    }

    public void Highlight(bool active)
    {
        _active = active;
        _line.Stroke = Brush(_hover ? 0xFFC05313u : active ? 0xFF135ADDu : 0xFF607BC6);
        _line.StrokeThickness = active || _hover ? 2.4 : 1.8;
        _badge.BorderBrush = Brush(_hover ? 0xFFC05313u : active ? 0xFF135ADDu : 0x66A4C1E9u);
    }

    private void PositionBadge()
    {
        if (_badge.Visibility != Visibility.Visible) return;
        if (_badge.DesiredSize.Width <= 0 && _badge.DesiredSize.Height <= 0)
            _badge.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
        Canvas.SetLeft(_badge, _mid.X - _badge.DesiredSize.Width / 2);
        Canvas.SetTop(_badge, _mid.Y - _badge.DesiredSize.Height / 2);
    }

    public void Update()
    {
        double w = _from.Width, h = _from.Height;
        var a = new Point(Canvas.GetLeft(_from) + w / 2, Canvas.GetTop(_from) + h / 2);
        var b = new Point(Canvas.GetLeft(_to) + w / 2, Canvas.GetTop(_to) + h / 2);
        double dx = b.X - a.X, dy = b.Y - a.Y;
        double offset = _paired ? 8 : 0;
        // Outward normals choose the nearest sides. Long routes bend around the
        // middle node in the default three-column arrangement.
        Point from, to;
        double radius;
        if ((Math.Abs(dx) > w * 2 && Math.Abs(dy) < h) ||
            (Math.Abs(dx) < w + 14 && Math.Abs(dy) < h + 14))
        {
            bool below = (_paired && dx < 0) || Math.Min(a.Y, b.Y) < h / 2 + 36;
            from = to = new Point(0, below ? 1 : -1);
            radius = 40;
            a.X -= (float)offset;
            b.X += (float)offset;
        }
        else if (Math.Abs(dy) > h * 3 && Math.Abs(dx) < w)
        {
            bool right = (_paired && dy < 0) || Math.Min(a.X, b.X) < w / 2 + 34;
            from = to = new Point(right ? 1 : -1, 0);
            radius = 36;
            a.Y -= (float)offset;
            b.Y += (float)offset;
        }
        else if (Math.Abs(dx) >= w + 14 && Math.Abs(dx) >= Math.Abs(dy) * 1.22)
        {
            from = new Point(Math.Sign(dx), 0);
            to = new Point(-from.X, 0);
            radius = Math.Max(23, (Math.Abs(dx) - w) * .55);
            a.Y += (float)(from.X * offset);
            b.Y += (float)(from.X * offset);
        }
        else
        {
            from = new Point(0, Math.Sign(dy));
            to = new Point(0, -from.Y);
            radius = Math.Max(23, (Math.Abs(dy) - h) * .55);
            a.X += (float)(from.Y * offset);
            b.X += (float)(from.Y * offset);
        }
        var start = new Point(a.X + from.X * w / 2, a.Y + from.Y * h / 2);
        var end = new Point(b.X + to.X * (w / 2 + 3), b.Y + to.Y * (h / 2 + 3));
        var p1 = new Point(start.X + from.X * radius, start.Y + from.Y * radius);
        var p2 = new Point(end.X + to.X * radius, end.Y + to.Y * radius);
        _curve.StartPoint = _area.StartPoint = start;
        _segment.Point1 = _touch.Point1 = p1;
        _segment.Point2 = _touch.Point2 = p2;
        _segment.Point3 = _touch.Point3 = _tip.Point = end;
        _arrow.StartPoint = new Point(end.X + 8 * to.X - 5 * to.Y, end.Y + 8 * to.Y + 5 * to.X);
        _wing.Point = new Point(end.X + 8 * to.X + 5 * to.Y, end.Y + 8 * to.Y - 5 * to.X);
        _mid = new Point(
            0.125 * start.X + 0.375 * p1.X + 0.375 * p2.X + 0.125 * end.X,
            0.125 * start.Y + 0.375 * p1.Y + 0.375 * p2.Y + 0.125 * end.Y);
        PositionBadge();
    }
}
