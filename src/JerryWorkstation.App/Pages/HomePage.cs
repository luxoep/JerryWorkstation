using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Hosting;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Shapes;
using Microsoft.UI.Composition;
using System.Numerics;
using Windows.Foundation;
using JerryWorkstation.Core;
using JerryWorkstation.App.Controls;
using JerryWorkstation.App.Services;
using static JerryWorkstation.App.Pages.Ui;
using static JerryWorkstation.App.Services.Visuals;
using PathShape = Microsoft.UI.Xaml.Shapes.Path;

namespace JerryWorkstation.App.Pages;

internal sealed class HomePage : StudioPage
{
    private const double CenterX = 420, CenterY = 404;
    private readonly record struct TreeSlot(
        PathShape HaloBranch,
        PathShape AccentBranch,
        Ellipse Joint,
        Border Glow,
        Button Orb,
        Image IconImage,
        Grid LabelHost,
        TextBlock Label);

    private readonly Canvas _sky = new() { Width = 840, Height = 472 };
    private readonly Grid _scene = new() { CornerRadius = new CornerRadius(24) };
    private readonly Border _preview = Card(new Grid(), 16, 18);
    private readonly TextBlock _page = Single($"{1:00} / {(Knowledge.All.Count + 7) / 8:00}", 12, Muted, true);
    private readonly List<(FrameworkElement Element, int Index)> _stars = [];
    private readonly TreeSlot[] _nodes = new TreeSlot[Points.Length];
    private readonly bool?[] _slotSelectedState = new bool?[Points.Length];
    private readonly Dictionary<string, StackPanel> _previewCache = new();
    private readonly ScrollViewer _previewScroll;
    private readonly FontIcon _actionIcon = Symbol("\uE710", 13.5, 0xffffffff);
    private readonly TextBlock _actionText = Single("", 12.5, 0xffffffff, true);
    private readonly Button _actionButton;
    private readonly BrandMark _centerBrand = new(52);
    private readonly Ellipse _cursorAura = new() { Width = 88, Height = 88, IsHitTestVisible = false };
    private readonly Border _cursorHalo = new()
    {
        Width = 80,
        Height = 80,
        CornerRadius = new CornerRadius(40),
        BorderThickness = new Thickness(2.2),
        Background = Brush(0x16ffffff),
        HorizontalAlignment = HorizontalAlignment.Center,
        VerticalAlignment = VerticalAlignment.Center,
        IsHitTestVisible = false
    };
    private readonly Grid _cursorRing = new() { Width = 88, Height = 88, IsHitTestVisible = false };
    private ComponentInfo? _actionInfo;
    private (string Id, bool Added, string GroupName)? _lastActionState;
    private string? _lastPreviewTechId;
    private uint? _lastCursorColor;
    private bool? _lastGlass;
    private int _group, _selected;
    private int _cursorSlot = -1;
    private bool _cursorPositioned;
    private bool _running;
    private static readonly (int X, int Y)[] Points = [
        (114, 196), (242, 92), (402, 54), (576, 84),
        (726, 184), (656, 316), (186, 322), (492, 190)
    ];

    internal (int Group, int Selected) BrowseState => (_group, _selected);

    public HomePage(MainWindow shell, (int Group, int Selected) state = default) : base(shell)
    {
        (_group, _selected) = state;
        _page.Text = $"{_group + 1:00} / {(Knowledge.All.Count + 7) / 8:00}";
        var title = Stack(3, Txt(Loc.Pick("技术栈树", "Stack explorer"), 20, White, true),
            Txt(Loc.Pick("悬停预览适用方向，点击查看笔记与选型依据。", "Hover to preview. Select a node to see its source."), 12, Muted));
        var header = Columns(10, (-1, title), (0, Row(8, Round("\uE76B", Loc.Pick("上一组技术", "Previous set"), () => Cycle(-1)), _page,
            Round("\uE76C", Loc.Pick("下一组技术", "Next set"), () => Cycle(1)))));
        header.Margin = new Thickness(20, 16, 18, 0);
        var space = new Viewbox { Stretch = Stretch.Uniform, Child = _sky, Margin = new Thickness(6, 0, 6, 0) };
        var browse = ActionButton((Loc.English ? $"Browse all {Knowledge.All.Count} technologies" : $"浏览全部 {Knowledge.All.Count} 项技术"), () => Goto(Section.Library), "\uE71D");
        browse.HorizontalAlignment = HorizontalAlignment.Center;
        browse.Margin = new Thickness(0, 0, 0, 12);
        browse.Padding = new Thickness(14, 7, 14, 7);
        browse.CornerRadius = new CornerRadius(16);
        if (browse.Content is StackPanel browseRow && browseRow.Children.Count == 2)
        {
            browseRow.Spacing = 6;
            if (browseRow.Children[0] is FontIcon bi) bi.FontSize = 13;
            if (browseRow.Children[1] is TextBlock bt) bt.FontSize = 12.5;
        }
        _scene.Background = new LinearGradientBrush
        {
            StartPoint = new(0, 0), EndPoint = new(1, 1), GradientStops = {
                new GradientStop { Color = Brush(0x9dffffff).Color, Offset = 0 },
                new GradientStop { Color = Brush(0x8de0edff).Color, Offset = .45 },
                new GradientStop { Color = Brush(0xb2e1dcff).Color, Offset = .77 },
                new GradientStop { Color = Brush(0xb8ffffff).Color, Offset = 1 } }
        };
        _scene.Children.Add(new Rectangle { Fill = Aura(0x838bcffe), IsHitTestVisible = false });
        _scene.Children.Add(Layout(header, space, browse, 2));

        var primary = Card(_scene, 0, 24, 0x3bffffff);
        var previewTitle = Row(7, Symbol("\uE945", 14, Aqua), Txt(Loc.Pick("技术预览", "Technology preview"), 13.5, White, true));
        _previewScroll = Scroll(new Grid());
        var actionRow = Row(6, _actionIcon, _actionText);
        actionRow.HorizontalAlignment = HorizontalAlignment.Center;
        _actionButton = new Button
        {
            Content = actionRow,
            HorizontalAlignment = HorizontalAlignment.Stretch,
            Height = 36,
            CornerRadius = new CornerRadius(18),
            Padding = new Thickness(14, 6, 14, 6),
            VerticalAlignment = VerticalAlignment.Center
        };
        _actionButton.Click += (_, _) =>
        {
            if (_actionInfo is not { } info) return;
            if (Board.Has(info.Id)) Shell.FocusGlobalCart();
            else Shell.ChangeBoard(Studio.Add(Board, info.Id), (Loc.English ? $"Added {info.Name} to {GroupName}" : $"已将 {info.Name} 加入 {GroupName}"));
        };
        _preview.Child = Layout(previewTitle, _previewScroll, _actionButton, 12);
        var pane = Columns(14, (-1, primary), (272, _preview));
        pane.SizeChanged += (_, e) =>
        {
            pane.ColumnDefinitions[1].Width = new GridLength(Math.Clamp(e.NewSize.Width * .28, 248, 300));
            _preview.Padding = new Thickness(e.NewSize.Height < 540 ? 13 : 16);
            title.Children[1].Visibility = e.NewSize.Height < 500 ? Visibility.Collapsed : Visibility.Visible;
        };
        Content = pane;
        BuildTreeOnce();
    }

    private ComponentInfo Item(int index) => Knowledge.All[(_group * 8 + index) % Knowledge.All.Count];
    private void Cycle(int direction)
    {
        int groups = (Knowledge.All.Count + 7) / 8;
        _group = (_group + groups + direction) % groups;
        _page.Text = $"{_group + 1:00} / {groups:00}";
        _selected = 0;
        BindGroupSlots();
        _slotSelectedState[0] = null;
        _cursorSlot = -1;
        Present();
        if (Animate)
        {
            for (int i = 1; i < _nodes.Length; i++)
            {
                var slot = _nodes[i];
                Visuals.WaveIn(slot.Orb, direction * 20f, 0.86f, 0.2f, 32f, 32f, 270, i * 16);
                Visuals.WaveIn(slot.LabelHost, direction * 14f, 0.94f, 0.25f, 80f, 14f, 250, i * 16 + 20);
            }
            Visuals.AnimateOpacity(_nodes[0].Orb, 1f, 220, true);
        }
    }

    private void Place(FrameworkElement item, double x, double y)
    {
        Canvas.SetLeft(item, x);
        Canvas.SetTop(item, y);
        _sky.Children.Add(item);
    }

    private void BuildTreeOnce()
    {
        var random = new Random(727);
        for (int i = 0; i < 36; i++)
        {
            double x = random.Next(16, 824), y = random.Next(10, 448);
            var d = random.Next(2, 5);
            uint dotColor = (i % 3) switch
            {
                0 => 0xffffffffu,
                1 => 0xeb76a4ffu,
                _ => 0xe09b8bffu
            };
            var dot = new Ellipse { Width = d, Height = d, Fill = Brush(dotColor), IsHitTestVisible = false };
            Place(dot, x, y);
        }
        for (int s = 0; s < 9; s++)
        {
            double x = random.Next(22, 808), y = random.Next(14, 434);
            uint sparkColor = (s % 3) switch
            {
                0 => 0xffffffffu,
                1 => 0xff76a4ffu,
                _ => 0xff9b8bffu
            };
            bool hero = s % 3 == 0;
            var spark = Single("✦", random.Next(hero ? 14 : 10, hero ? 19 : 15), sparkColor);
            spark.IsHitTestVisible = false;
            if (hero)
            {
                uint haloColor = ((s / 3) % 3) switch
                {
                    1 => 0x7276a4ffu,
                    2 => 0x6a9b8bffu,
                    _ => 0x84ffffffu
                };
                var heroBox = new Grid { Width = 28, Height = 28, IsHitTestVisible = false };
                heroBox.Children.Add(new Ellipse { Width = 28, Height = 28, Fill = Aura(haloColor), IsHitTestVisible = false });
                spark.HorizontalAlignment = HorizontalAlignment.Center;
                spark.VerticalAlignment = VerticalAlignment.Center;
                heroBox.Children.Add(spark);
                Place(heroBox, x - 9, y - 9);
                _stars.Add((heroBox, s));
            }
            else
            {
                Place(spark, x, y);
                _stars.Add((spark, s));
            }
        }
        for (int ring = 0; ring < 3; ring++)
        {
            double w = 186 + ring * 76, h = 38 + ring * 15;
            Place(new Ellipse
            {
                Width = w, Height = h, Stroke = Brush(0x9affffff), StrokeThickness = 1.4,
                Fill = Brush(0x16ffffff), IsHitTestVisible = false
            }, CenterX - w / 2, CenterY - h / 2);
        }

        var haloBranches = new PathShape[Points.Length];
        var accentBranches = new PathShape[Points.Length];
        var joints = new Ellipse[Points.Length];
        var glows = new Border[Points.Length];
        for (int i = 0; i < Points.Length; i++)
        {
            var (x, y) = Points[i];
            var midpoint = new Point(CenterX + (x - CenterX) * .22, y + (CenterY - y) * .42);
            PathGeometry Branch()
            {
                var geo = new PathGeometry();
                var curve = new PathFigure { StartPoint = new Point(CenterX, CenterY) };
                curve.Segments.Add(new BezierSegment
                {
                    Point1 = new(CenterX, CenterY - (CenterY - y) * .18),
                    Point2 = new(CenterX + (x - CenterX) * .045, midpoint.Y + (CenterY - y) * .13),
                    Point3 = midpoint
                });
                curve.Segments.Add(new BezierSegment
                {
                    Point1 = new(midpoint.X + (x - CenterX) * .35, midpoint.Y - (CenterY - y) * .19),
                    Point2 = new(x, y + Math.Min(138, (CenterY - y) * .56)),
                    Point3 = new(x, y)
                });
                geo.Figures.Add(curve);
                return geo;
            }
            var haloBranch = new PathShape { Data = Branch(), Stroke = Brush(0x5cffffff), StrokeThickness = 8.5, IsHitTestVisible = false };
            Place(haloBranch, 0, 0);
            haloBranches[i] = haloBranch;

            var accentBranch = new PathShape { Data = Branch(), StrokeThickness = 1.5, IsHitTestVisible = false };
            Place(accentBranch, 0, 0);
            accentBranches[i] = accentBranch;

            var joint = new Ellipse { Width = 8, Height = 8, Fill = Brush(0xffffffff), StrokeThickness = 1.4, IsHitTestVisible = false };
            Place(joint, midpoint.X - 4, midpoint.Y - 4);
            joints[i] = joint;

            var glow = new Border { Width = 128, Height = 128, IsHitTestVisible = false };
            Place(glow, x - 64, y - 64);
            glows[i] = glow;
        }

        _cursorRing.Children.Add(_cursorAura);
        _cursorRing.Children.Add(_cursorHalo);
        Place(_cursorRing, 0, 0);

        for (int i = 0; i < Points.Length; i++)
        {
            int slotIndex = i;
            var (x, y) = Points[i];

            var iconImage = new Image { Width = 34, Height = 34, Stretch = Stretch.Uniform };
            var button = new Button
            {
                Width = 64, Height = 64, CornerRadius = new CornerRadius(32), Padding = new Thickness(0),
                Background = Brush(0xe8ffffff), BorderThickness = new Thickness(1.6), BorderBrush = Brush(0xffffffff),
                Content = iconImage
            };
            button.Resources["ButtonBackgroundPointerOver"] = Brush(0xffffffff);
            button.Resources["ButtonBackgroundPressed"] = Brush(0xffd8eaff);
            button.PointerEntered += (_, _) => Choose(slotIndex);
            button.GotFocus += (_, _) => Choose(slotIndex);
            button.Click += (_, _) => { Choose(slotIndex); Shell.Inspect(Item(slotIndex).Id); };
            Place(button, x - 32, y - 32);

            var label = Single("", 13, White, true);
            label.TextAlignment = TextAlignment.Center;
            var pill = new Border
            {
                HorizontalAlignment = HorizontalAlignment.Center,
                MaxWidth = 148,
                Background = Brush(0xd6ffffff),
                BorderThickness = new Thickness(1),
                BorderBrush = Brush(0xeeffffff),
                CornerRadius = new CornerRadius(13),
                Padding = new Thickness(10, 3.5, 10, 3.5),
                Child = label
            };
            var labelHost = new Grid { Width = 160, IsHitTestVisible = false };
            labelHost.Children.Add(pill);
            Place(labelHost, x - 80, y + 36);

            _nodes[i] = new TreeSlot(haloBranches[i], accentBranches[i], joints[i], glows[i], button, iconImage, labelHost, label);
        }

        var center = Card(_centerBrand, 6, 24, 0xe8ffffff);
        center.Width = center.Height = 66;
        Place(center, CenterX - 33, CenterY - 33);

        BindGroupSlots();
        Present(false);
        SetMotion();
    }

    private void BindGroupSlots()
    {
        for (int i = 0; i < _nodes.Length; i++)
        {
            var slot = _nodes[i];
            var tech = Item(i);
            uint color = ColorOf(tech.Icon);
            slot.IconImage.Source = Mark(tech, 34).Source;
            slot.AccentBranch.Stroke = Brush(color);
            slot.Joint.Stroke = Brush(color);
            slot.Glow.Background = Aura((color & 0xffffff) | 0x63000000);
            slot.Orb.Resources["ButtonBorderBrushPointerOver"] = Brush(color);
            slot.Orb.Resources["ButtonBorderBrushPressed"] = Brush(color);
            AutomationProperties.SetName(slot.Orb, tech.Name + " · " + tech.Direction);
        }
    }

    private void Choose(int i)
    {
        if (_selected == i) return;
        _selected = i;
        Present();
    }

    private StackPanel GetPreviewBody(ComponentInfo info)
    {
        if (_previewCache.TryGetValue(info.Id, out var cached)) return cached;
        var chip = Chip(info.Category, ColorOf(info.Icon));
        chip.Padding = new Thickness(8, 2.5, 8, 2.5);
        chip.CornerRadius = new CornerRadius(10);
        if (chip.Child is TextBlock chipText) chipText.FontSize = 11;

        var link = Link(info);
        if (link.Content is TextBlock linkText) linkText.FontSize = 12.5;

        var panel = Stack(10,
            Row(11, Card(Mark(info, 36), 9, 14, 0xedffffff),
                Stack(3, Single(info.Name, 17, White, true), chip)),
            Line(),
            Txt(Loc.Pick("适用方向", "Use case"), 11.5, Muted, true),
            Txt(info.Direction, 14, White, true),
            Line(),
            Txt(Loc.Pick("知识指引", "Technical notes"), 11.5, Muted, true),
            Txt(info.Guidance, 12.5, 0xff364e70),
            Txt(Loc.Pick("出处  ·  Jerry 开发笔记", "Source · Jerry’s developer notes"), 11.5, Muted, true),
            link,
            Line(),
            Txt(Loc.Pick("同类技术", "In this category"), 11.5, Muted, true));
        var nearby = Row(6);
        foreach (var related in Knowledge.All.Where(t => t.Category == info.Category && t.Id != info.Id).Take(2))
        {
            var other = ActionButton(related.Name, () => Shell.Inspect(related.Id));
            other.Padding = new Thickness(8, 5, 9, 5);
            other.CornerRadius = new CornerRadius(14);
            other.Content = Row(6, Mark(related, 16), Single(related.Name, 11.5, White, true));
            nearby.Children.Add(other);
        }
        panel.Children.Add(nearby);
        _previewCache[info.Id] = panel;
        return panel;
    }

    private void Present(bool animateSelection = true)
    {
        bool animate = animateSelection && Animate;
        for (int i = 0; i < _nodes.Length; i++)
        {
            var slot = _nodes[i];
            var tech = Item(i);
            bool on = i == _selected;
            uint accent = ColorOf(tech.Icon);

            if (_slotSelectedState[i] != on)
            {
                _slotSelectedState[i] = on;
                slot.AccentBranch.StrokeThickness = on ? 2.6 : 1.5;
                slot.Orb.BorderBrush = Brush(on ? accent : 0xffffffff);
                slot.Label.Foreground = Brush(on ? accent : White);

                if (Animate)
                {
                    Visuals.AnimateTransform(slot.Orb, 0f, on ? -5f : 0f, on ? 1.11f : 1f, 32f, 32f, 280, animate);
                    Visuals.AnimateOpacity(slot.Glow, on ? 1f : 0.28f, 280, animate);
                    Visuals.AnimateScale(slot.Glow, on ? 1.18f : 0.82f, 64f, 64f, 300, animate);
                    Visuals.AnimateOpacity(slot.AccentBranch, on ? 0.96f : 0.28f, 260, animate);
                    Visuals.AnimateScale(slot.Joint, on ? 1.45f : 1f, 4f, 4f, 260, animate);
                    Visuals.AnimateTransform(slot.LabelHost, 0f, on ? 3f : 0f, on ? 1.05f : 1f, 80f, 14f, 260, animate);
                }
                else
                {
                    Visuals.AnimateTransform(slot.Orb, 0f, 0f, 1f, 32f, 32f, 280, false);
                    Visuals.AnimateOpacity(slot.Glow, on ? 0.95f : 0.28f, 280, false);
                    Visuals.AnimateScale(slot.Glow, 1f, 64f, 64f, 300, false);
                    Visuals.AnimateOpacity(slot.AccentBranch, on ? 0.96f : 0.28f, 260, false);
                    Visuals.AnimateScale(slot.Joint, 1f, 4f, 4f, 260, false);
                    Visuals.AnimateTransform(slot.LabelHost, 0f, 0f, 1f, 80f, 14f, 260, false);
                }
            }

            string formatted = tech.Name + (Board.Has(tech.Id) ? " ✓" : "");
            if (slot.Label.Text != formatted) slot.Label.Text = formatted;
        }

        var info = Item(_selected);
        uint selectedAccent = ColorOf(info.Icon);
        if (_lastCursorColor != selectedAccent)
        {
            _lastCursorColor = selectedAccent;
            _cursorAura.Fill = Aura((selectedAccent & 0xffffff) | 0x48000000);
            _cursorHalo.BorderBrush = Brush(selectedAccent);
        }
        if (!_cursorPositioned || _cursorSlot != _selected)
        {
            bool glide = animate && _cursorPositioned;
            _cursorPositioned = true;
            _cursorSlot = _selected;
            var pt = Points[_selected];
            float liftY = Animate ? 5f : 0f;
            Visuals.GlideTo(_cursorRing, (float)(pt.X - 44), (float)(pt.Y - 44 - liftY), 300, glide);
            if (glide)
            {
                var ringVisual = ElementCompositionPreview.GetElementVisual(_cursorRing);
                ringVisual.CenterPoint = new Vector3(44f, 44f, 0f);
                ringVisual.Scale = new Vector3(0.93f, 0.93f, 1f);
                Visuals.AnimateScale(_cursorRing, 1f, 44f, 44f, 300, true);
            }
            else
            {
                Visuals.AnimateScale(_cursorRing, 1f, 44f, 44f, 240, false);
            }
        }

        if (_lastPreviewTechId != info.Id)
        {
            var body = GetPreviewBody(info);
            _previewScroll.Content = body;
            _lastPreviewTechId = info.Id;
            if (_previewScroll.IsLoaded) _previewScroll.ChangeView(null, 0, null, true);
            if (animateSelection) Visuals.Reveal(body, 0f, 11f, 250);
        }

        _actionInfo = info;
        bool added = Board.Has(info.Id);
        var actionState = (info.Id, added, GroupName);
        if (_lastActionState != actionState)
        {
            _lastActionState = actionState;
            bool primary = !added;
            string label = added ? Loc.Pick("已在当前分组 · 看购物车", "In this group · View cart") : (Loc.English ? $"+ Add to {GroupName}" : $"+ 加入 {GroupName}");
            uint color = primary ? 0xffffffffu : White;
            _actionText.Text = label;
            _actionText.Foreground = Brush(color);
            _actionIcon.Glyph = "\uE73E";
            _actionIcon.Foreground = Brush(color);
            _actionIcon.Visibility = added ? Visibility.Visible : Visibility.Collapsed;
            _actionButton.Background = Brush(primary ? 0xff0c70e6u : 0xa9ffffffu);
            _actionButton.BorderBrush = Brush(primary ? 0x101255aeu : 0x24163868u);
            if (primary)
            {
                _actionButton.Resources["ButtonBackgroundPointerOver"] = Brush(0xff0059c3u);
                _actionButton.Resources["ButtonBackgroundPressed"] = Brush(0xff0051b6u);
            }
            else
            {
                _actionButton.Resources.Remove("ButtonBackgroundPointerOver");
                _actionButton.Resources.Remove("ButtonBackgroundPressed");
            }
            AutomationProperties.SetName(_actionButton, label);
        }
    }

    protected override void Refresh()
    {
        if (_lastGlass != Shell.Glass)
        {
            _lastGlass = Shell.Glass;
            _preview.Background = Ui.Glass(Shell.Glass);
        }
        Present();
        SetMotion();
    }
    internal override void Deactivate() => Stop();
    private void Stop()
    {
        _centerBrand.SetState(BrandState.Ready, false);
        foreach (var (e, _) in _stars)
        {
            var visual = ElementCompositionPreview.GetElementVisual(e);
            visual.StopAnimation("Opacity");
            visual.Opacity = .94f;
        }
        if (!Animate)
        {
            for (int i = 0; i < _nodes.Length; i++)
            {
                var slot = _nodes[i];
                bool on = i == _selected;
                _slotSelectedState[i] = null;
                Visuals.AnimateTransform(slot.Orb, 0f, 0f, 1f, 32f, 32f, 0, false);
                Visuals.AnimateOpacity(slot.Glow, on ? 0.95f : 0.28f, 0, false);
                Visuals.AnimateScale(slot.Glow, 1f, 64f, 64f, 0, false);
                Visuals.AnimateOpacity(slot.AccentBranch, on ? 0.96f : 0.28f, 0, false);
                Visuals.AnimateScale(slot.Joint, 1f, 4f, 4f, 0, false);
                Visuals.AnimateTransform(slot.LabelHost, 0f, 0f, 1f, 80f, 14f, 0, false);
            }
            var pt = Points[_selected];
            Visuals.GlideTo(_cursorRing, (float)(pt.X - 44), (float)(pt.Y - 44), 0, false);
            Visuals.AnimateScale(_cursorRing, 1f, 44f, 44f, 0, false);
            _cursorSlot = _selected;
            _cursorPositioned = true;
        }
        _running = false;
    }
    internal void SetMotion()
    {
        _centerBrand.SetState(BrandState.Ready, Shell.AnimateHome);
        if (!Shell.AnimateHome) { Stop(); return; }
        if (_running) return;
        _running = true;
        foreach (var (item, index) in _stars)
        {
            var visual = ElementCompositionPreview.GetElementVisual(item);
            var fade = visual.Compositor.CreateScalarKeyFrameAnimation();
            fade.InsertKeyFrame(0, .36f); fade.InsertKeyFrame(.5f, 1f); fade.InsertKeyFrame(1, .36f);
            fade.Duration = TimeSpan.FromMilliseconds(1800 + index * 29);
            fade.DelayTime = TimeSpan.FromMilliseconds(index * 17);
            fade.IterationBehavior = AnimationIterationBehavior.Forever;
            visual.StartAnimation("Opacity", fade);
        }
    }
}
