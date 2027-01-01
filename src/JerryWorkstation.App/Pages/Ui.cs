using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Imaging;
using Microsoft.UI.Xaml.Hosting;
using Microsoft.UI.Composition;
using JerryWorkstation.Core;
using JerryWorkstation.App.Services;
using static JerryWorkstation.App.Services.Visuals;
using System.Numerics;
using Windows.Foundation;

namespace JerryWorkstation.App.Pages;

internal static class Ui
{
    internal const uint White = 0xff182641, Muted = 0xff566781, Aqua = 0xff0866c5, Lilac = 0xff7454b5;
    public static uint ColorOf(string icon) => icon switch
    {
        "Client" => 0xff0865c9, "Service" => 0xff7139bd, "Host" => 0xff017b67, "Data" => 0xff974a07, _ => 0xffa52773
    };
    public static TextBlock Txt(string text, double font = 14, uint color = White, bool strong = false) =>
        new() { Text = text, FontSize = font, TextWrapping = TextWrapping.Wrap, Foreground = Brush(color),
            FontWeight = strong ? Microsoft.UI.Text.FontWeights.SemiBold : Microsoft.UI.Text.FontWeights.Normal,
            VerticalAlignment = VerticalAlignment.Center };
    public static TextBlock Single(string text, double font = 14, uint color = White, bool strong = false)
    {
        var t = Txt(text, font, color, strong);
        t.TextWrapping = TextWrapping.NoWrap; t.TextTrimming = TextTrimming.CharacterEllipsis;
        return t;
    }

    // Only the image source can be shared. Each use needs its own XAML Image.
    private static readonly Dictionary<(string, int), SvgImageSource> Icons = new();
    public static Image Icon(string name, double size = 36)
    {
        int width = (int)(size * 2.5);
        if (!Icons.TryGetValue((name, width), out var source))
        {
            source = new SvgImageSource(new Uri($"ms-appx:///Assets/Icons/{name}.svg"))
                { RasterizePixelWidth = width, RasterizePixelHeight = width };
            Icons.Add((name, width), source);
        }
        return new Image { Width = size, Height = size, Stretch = Stretch.Uniform, Source = source };
    }
    public static Image Mark(ComponentInfo info, double size = 40) =>
        Icon(info.Id is "react" or "aspnet" or "sqlserver" or "winui" or "docker" or "iis" or "fastapi" or "nginx"
            ? "tech-" + info.Id : info.Icon, size);
    public static FontIcon Symbol(string glyph, double size = 16, uint color = White) =>
        new() { Glyph = glyph, FontSize = size, Foreground = Brush(color) };

    public static StackPanel Stack(double gap, params UIElement[] items)
    {
        var panel = new StackPanel { Spacing = gap };
        foreach (var item in items) panel.Children.Add(item);
        return panel;
    }
    public static StackPanel Row(double gap, params UIElement[] items)
    {
        var panel = Stack(gap, items); panel.Orientation = Orientation.Horizontal;
        panel.VerticalAlignment = VerticalAlignment.Center;
        return panel;
    }
    public static Grid Columns(double gap, params (double width, UIElement item)[] items)
    {
        var grid = new Grid { ColumnSpacing = gap };
        foreach (var (width, item) in items)
        {
            Grid.SetColumn((FrameworkElement)item, grid.ColumnDefinitions.Count);
            var length = width == 0 ? GridLength.Auto : width < 0 ? new GridLength(-width, GridUnitType.Star) : new GridLength(width);
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = length });
            grid.Children.Add(item);
        }
        return grid;
    }
    public static Grid Layout(UIElement header, UIElement body, UIElement? footer = null, double gap = 16)
    {
        var grid = new Grid { RowSpacing = gap };
        grid.RowDefinitions.Add(new() { Height = GridLength.Auto });
        grid.RowDefinitions.Add(new() { Height = new GridLength(1, GridUnitType.Star) });
        grid.Children.Add(header);
        Grid.SetRow((FrameworkElement)body, 1); grid.Children.Add(body);
        if (footer != null)
        {
            grid.RowDefinitions.Add(new() { Height = GridLength.Auto });
            Grid.SetRow((FrameworkElement)footer, 2); grid.Children.Add(footer);
        }
        return grid;
    }
    public static ScrollViewer Scroll(UIElement content) => new()
    {
        Content = content, HorizontalContentAlignment = HorizontalAlignment.Stretch,
        VerticalScrollBarVisibility = ScrollBarVisibility.Auto, HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
        HorizontalScrollMode = ScrollMode.Disabled, Padding = new Thickness(0, 0, 12, 2), Margin = new Thickness(0, 0, -12, 0)
    };
    public static Border Card(UIElement child, double pad = 14, double radius = 16, uint color = 0xdcffffff) => new()
    {
        Background = Brush(color), BorderThickness = new Thickness(1), BorderBrush = Brush(0xf4ffffff),
        CornerRadius = new CornerRadius(radius), Child = child, Padding = new Thickness(pad)
    };
    public static Border Chip(string label, uint color) =>
        new() { Background = Brush(0x1cffffff & (color | 0xff000000)), CornerRadius = new CornerRadius(9),
            Padding = new Thickness(8, 2.5, 8, 2.5), Child = Single(label, 11, color, true), HorizontalAlignment = HorizontalAlignment.Left,
            VerticalAlignment = VerticalAlignment.Center };
    public static Border Line() => new() { Background = Brush(0x21163868), Height = 1 };
    public static Button ActionButton(string label, Action fn, string? glyph = null, bool primary = false)
    {
        uint color = primary ? 0xffffffff : White;
        var content = Single(label, 12.5, color, true);
        var btn = new Button
        {
            Content = glyph is null ? content : Row(6, Symbol(glyph, 13, color), content),
            Background = Brush(primary ? 0xff0c70e6 : 0xb8ffffff), BorderBrush = Brush(primary ? 0x101255aeu : 0x24163868u),
            CornerRadius = new CornerRadius(12), Padding = new Thickness(11, 6, 11, 6), VerticalAlignment = VerticalAlignment.Center
        };
        if (primary)
        {
            btn.Resources["ButtonBackgroundPointerOver"] = Brush(0xff0059c3);
            btn.Resources["ButtonBackgroundPressed"] = Brush(0xff0051b6);
        }
        AutomationProperties.SetName(btn, label);
        btn.Click += (_, _) => fn();
        return btn;
    }
    public static Button Round(string glyph, string label, Action fn)
    {
        var b = ActionButton(label, fn);
        b.Content = Symbol(glyph, 13); b.Width = b.Height = 28; b.CornerRadius = new CornerRadius(14); b.Padding = new Thickness(0);
        ToolTipService.SetToolTip(b, label);
        return b;
    }
    public static HyperlinkButton Link(ComponentInfo info)
    {
        var link = new HyperlinkButton
        {
            Content = Txt(info.ArticleTitle + "\u00A0↗", 13, 0xff005abc, true), Padding = new Thickness(0, 3, 0, 3),
            HorizontalAlignment = HorizontalAlignment.Stretch, HorizontalContentAlignment = HorizontalAlignment.Left,
            Visibility = info.Url.Length == 0 ? Visibility.Collapsed : Visibility.Visible
        };
        if (info.Url.Length > 0) link.NavigateUri = new Uri(info.Url);
        AutomationProperties.SetName(link, Loc.Pick("查看原文 ", "Read original · ") + info.ArticleTitle);
        return link;
    }
    public static Brush Glass(bool clear, bool light = false) =>
        clear
            ? Brush(light ? 0xe0ffffffu : 0xecffffffu)
            : Brush(light ? 0xffeef4fcu : 0xfff8faffu);

    private static readonly Dictionary<uint, RadialGradientBrush> Auras = new();
    public static RadialGradientBrush Aura(uint center)
    {
        if (!Auras.TryGetValue(center, out var aura))
        {
            aura = new RadialGradientBrush
            {
                Center = new Point(.5, .5), GradientOrigin = new Point(.5, .5), RadiusX = .5, RadiusY = .5,
                GradientStops = { new GradientStop { Offset = 0, Color = Brush(center).Color },
                                  new GradientStop { Offset = 1, Color = Brush(center & 0xffffff).Color } }
            };
            Auras.Add(center, aura);
        }
        return aura;
    }
    public static bool Animate => Visuals.Motion && Visuals.System.AnimationsEnabled;
    public static void Shift(FrameworkElement e, float dx, float dy = 0)
    {
        if (!Animate || (dx == 0 && dy == 0)) return;
        ElementCompositionPreview.SetIsTranslationEnabled(e, true);
        var v = ElementCompositionPreview.GetElementVisual(e);
        var curve = v.Compositor.CreateCubicBezierEasingFunction(new(.16f,.78f),new(.24f,1f));
        var animation = v.Compositor.CreateVector3KeyFrameAnimation();
        animation.Duration = TimeSpan.FromMilliseconds(340);
        animation.InsertKeyFrame(0, new Vector3(dx,dy,0)); animation.InsertKeyFrame(1, Vector3.Zero, curve);
        v.StartAnimation("Translation", animation);
    }
}
