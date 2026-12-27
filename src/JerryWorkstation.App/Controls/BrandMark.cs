using System.Numerics;
using Microsoft.UI.Composition;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Hosting;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Shapes;
using Windows.Foundation;
using Windows.UI;
using JerryWorkstation.App.Pages;
using JerryWorkstation.App.Services;
using Path = Microsoft.UI.Xaml.Shapes.Path;

namespace JerryWorkstation.App.Controls;

public enum BrandState { Ready, Dirty, Presenting }

public sealed class BrandMark : UserControl
{
    private readonly Rectangle _sheenRect;
    private readonly Canvas _sheenHost;
    private readonly Path _chevron;
    private readonly Ellipse _halo;
    private readonly Ellipse _orb;
    private readonly LinearGradientBrush _chevronBrush;
    private readonly RadialGradientBrush _haloBrush;
    private readonly SolidColorBrush _orbBrush;

    private BrandState _state = BrandState.Ready;
    private bool _activeMotion;
    private bool _isLoaded;
    private bool _animating;
    private bool _clipInitialized;

    public BrandMark() : this(30, true) { }

    public BrandMark(double size, bool animated = true)
    {
        Width = size;
        Height = size;
        _activeMotion = animated;

        var bgBrush = new LinearGradientBrush
        {
            StartPoint = new Point(0.12, 0.06),
            EndPoint = new Point(0.88, 0.94),
            GradientStops =
            {
                new GradientStop { Offset = 0.00, Color = ColorFromArgb(0xFF1E3C6B) },
                new GradientStop { Offset = 0.55, Color = ColorFromArgb(0xFF142848) },
                new GradientStop { Offset = 1.00, Color = ColorFromArgb(0xFF0E1D36) }
            }
        };

        var rimBrush = new LinearGradientBrush
        {
            StartPoint = new Point(0, 0),
            EndPoint = new Point(0, 1),
            GradientStops =
            {
                new GradientStop { Offset = 0.0, Color = ColorFromArgb(0x57FFFFFF) },
                new GradientStop { Offset = 1.0, Color = ColorFromArgb(0x0AFFFFFF) }
            }
        };

        var bgRect = new Rectangle
        {
            Width = 92,
            Height = 92,
            RadiusX = 26,
            RadiusY = 26,
            Fill = bgBrush
        };
        Canvas.SetLeft(bgRect, 2);
        Canvas.SetTop(bgRect, 2);

        var sheenBrush = new LinearGradientBrush
        {
            StartPoint = new Point(0, 0),
            EndPoint = new Point(1, 0),
            GradientStops =
            {
                new GradientStop { Offset = 0.0, Color = ColorFromArgb(0x00FFFFFF) },
                new GradientStop { Offset = 0.5, Color = ColorFromArgb(0x28FFFFFF) },
                new GradientStop { Offset = 1.0, Color = ColorFromArgb(0x00FFFFFF) }
            }
        };

        _sheenRect = new Rectangle
        {
            Width = 34,
            Height = 140,
            Fill = sheenBrush,
            RenderTransformOrigin = new Point(0.5, 0.5),
            RenderTransform = new RotateTransform { Angle = 24 },
            IsHitTestVisible = false
        };
        Canvas.SetLeft(_sheenRect, -45);
        Canvas.SetTop(_sheenRect, -24);

        _sheenHost = new Canvas
        {
            Width = 92,
            Height = 92,
            IsHitTestVisible = false
        };
        _sheenHost.Children.Add(_sheenRect);
        Canvas.SetLeft(_sheenHost, 2);
        Canvas.SetTop(_sheenHost, 2);

        var rimRect = new Rectangle
        {
            Width = 90,
            Height = 90,
            RadiusX = 25,
            RadiusY = 25,
            Stroke = rimBrush,
            StrokeThickness = 1.6,
            IsHitTestVisible = false
        };
        Canvas.SetLeft(rimRect, 3);
        Canvas.SetTop(rimRect, 3);

        _haloBrush = new RadialGradientBrush
        {
            Center = new Point(0.5, 0.5),
            GradientOrigin = new Point(0.5, 0.5),
            RadiusX = 0.5,
            RadiusY = 0.5
        };
        _halo = new Ellipse
        {
            Width = 28,
            Height = 28,
            Fill = _haloBrush,
            IsHitTestVisible = false
        };
        Canvas.SetLeft(_halo, 61);
        Canvas.SetTop(_halo, 9);

        var monogram = new Path
        {
            Fill = Visuals.Brush(0xFFFFFFFF),
            Data = BuildMonogramGeometry(),
            IsHitTestVisible = false
        };

        _chevronBrush = new LinearGradientBrush
        {
            StartPoint = new Point(0, 0),
            EndPoint = new Point(1, 1)
        };
        _chevron = new Path
        {
            Stroke = _chevronBrush,
            StrokeThickness = 5.2,
            StrokeStartLineCap = PenLineCap.Round,
            StrokeEndLineCap = PenLineCap.Round,
            StrokeLineJoin = PenLineJoin.Round,
            Data = BuildChevronGeometry(),
            IsHitTestVisible = false
        };

        _orbBrush = new SolidColorBrush();
        _orb = new Ellipse
        {
            Width = 10,
            Height = 10,
            Fill = _orbBrush,
            IsHitTestVisible = false
        };
        Canvas.SetLeft(_orb, 70);
        Canvas.SetTop(_orb, 18);

        var canvas = new Canvas
        {
            Width = 96,
            Height = 96
        };
        canvas.Children.Add(bgRect);
        canvas.Children.Add(_sheenHost);
        canvas.Children.Add(rimRect);
        canvas.Children.Add(_halo);
        canvas.Children.Add(monogram);
        canvas.Children.Add(_chevron);
        canvas.Children.Add(_orb);

        Content = new Viewbox
        {
            Stretch = Stretch.Uniform,
            Child = canvas
        };

        ElementCompositionPreview.SetIsTranslationEnabled(_sheenRect, true);
        ElementCompositionPreview.SetIsTranslationEnabled(_chevron, true);

        ApplyStateColors();
        ResetVisuals();

        Loaded += OnLoaded;
        Unloaded += OnUnloaded;
    }

    public BrandState State
    {
        get => _state;
        set
        {
            if (_state == value) return;
            _state = value;
            ApplyStateColors();
        }
    }

    public bool ActiveMotion
    {
        get => _activeMotion;
        set
        {
            if (_activeMotion == value) return;
            _activeMotion = value;
            ApplyMotion();
        }
    }

    public void SetState(BrandState state, bool activeMotion)
    {
        bool stateChanged = _state != state;
        bool motionChanged = _activeMotion != activeMotion;
        _state = state;
        _activeMotion = activeMotion;
        if (stateChanged) ApplyStateColors();
        if (motionChanged || stateChanged) ApplyMotion();
    }

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        _isLoaded = true;
        EnsureSheenClip();
        ApplyMotion();
    }

    private void OnUnloaded(object sender, RoutedEventArgs e)
    {
        _isLoaded = false;
        StopAnimations();
    }

    private void EnsureSheenClip()
    {
        if (_clipInitialized || IsCompactMark) return;
        _clipInitialized = true;
        var hostVisual = ElementCompositionPreview.GetElementVisual(_sheenHost);
        var compositor = hostVisual.Compositor;
        var rounded = compositor.CreateRoundedRectangleGeometry();
        rounded.Size = new Vector2(92f, 92f);
        rounded.CornerRadius = new Vector2(26f, 26f);
        hostVisual.Clip = compositor.CreateGeometricClip(rounded);
    }

    private bool IsCompactMark => !double.IsNaN(Width) && Width <= 22;

    private void ApplyStateColors()
    {
        var (dotArgb, haloArgb, chevronStartArgb, chevronEndArgb) = _state switch
        {
            BrandState.Dirty => (0xFFFFC55Au, 0xD1F5A623u, 0xFFFFD17Au, 0xFFF59E0Bu),
            BrandState.Presenting => (0xFF60C5FFu, 0xDB38BDF8u, 0xFF7DD3FCu, 0xFF38BDF8u),
            _ => (0xFF6BF3E3u, 0x9468F4E4u, 0xFF76F4E5u, 0xFF38C9E8u)
        };

        _orbBrush.Color = ColorFromArgb(dotArgb);

        _haloBrush.GradientStops.Clear();
        _haloBrush.GradientStops.Add(new GradientStop { Offset = 0.0, Color = ColorFromArgb(haloArgb) });
        _haloBrush.GradientStops.Add(new GradientStop { Offset = 1.0, Color = ColorFromArgb(haloArgb & 0x00FFFFFFu) });

        _chevronBrush.GradientStops.Clear();
        _chevronBrush.GradientStops.Add(new GradientStop { Offset = 0.0, Color = ColorFromArgb(chevronStartArgb) });
        _chevronBrush.GradientStops.Add(new GradientStop { Offset = 1.0, Color = ColorFromArgb(chevronEndArgb) });
    }

    private void ApplyMotion()
    {
        if (!_isLoaded || !_activeMotion || !Ui.Animate)
        {
            StopAnimations();
            return;
        }
        StartAnimations();
    }

    private void StartAnimations()
    {
        if (_animating) return;
        _animating = true;

        var haloVisual = ElementCompositionPreview.GetElementVisual(_halo);
        var compositor = haloVisual.Compositor;
        var breathEase = compositor.CreateCubicBezierEasingFunction(new Vector2(0.45f, 0f), new Vector2(0.55f, 1f));

        if (!IsCompactMark)
        {
            // 1. Diagonal frosted glass sheen sweep (~3.8s)
            var sheenVisual = ElementCompositionPreview.GetElementVisual(_sheenRect);
            var sheenEase = compositor.CreateCubicBezierEasingFunction(new Vector2(0.22f, 0.8f), new Vector2(0.24f, 1.0f));
            sheenVisual.Opacity = 1f;
            var sheenSweep = compositor.CreateVector3KeyFrameAnimation();
            sheenSweep.InsertKeyFrame(0.00f, Vector3.Zero);
            sheenSweep.InsertKeyFrame(0.42f, new Vector3(165f, 0f, 0f), sheenEase);
            sheenSweep.InsertKeyFrame(1.00f, new Vector3(165f, 0f, 0f));
            sheenSweep.Duration = TimeSpan.FromMilliseconds(3800);
            sheenSweep.IterationBehavior = AnimationIterationBehavior.Forever;
            sheenVisual.StartAnimation("Translation", sheenSweep);

            // 2. Chevron gentle breathing (0 -> +2.2 -> 0, 2600ms)
            var chevronVisual = ElementCompositionPreview.GetElementVisual(_chevron);
            var chevronBreath = compositor.CreateVector3KeyFrameAnimation();
            chevronBreath.InsertKeyFrame(0.0f, Vector3.Zero);
            chevronBreath.InsertKeyFrame(0.5f, new Vector3(2.2f, 0f, 0f), breathEase);
            chevronBreath.InsertKeyFrame(1.0f, Vector3.Zero, breathEase);
            chevronBreath.Duration = TimeSpan.FromMilliseconds(2600);
            chevronBreath.IterationBehavior = AnimationIterationBehavior.Forever;
            chevronVisual.StartAnimation("Translation", chevronBreath);
        }

        // 3. Beacon orb + halo pulse (2200ms)
        StartPulseAnimation(_halo, new Vector3(14f, 14f, 0f), 0.86f, 1.18f, 0.68f, 1.0f, compositor, breathEase);
        StartPulseAnimation(_orb, new Vector3(5f, 5f, 0f), 0.92f, 1.10f, 0.84f, 1.0f, compositor, breathEase);
    }

    private static void StartPulseAnimation(
        UIElement target,
        Vector3 centerPoint,
        float minScale,
        float maxScale,
        float minOpacity,
        float maxOpacity,
        Compositor compositor,
        CompositionEasingFunction ease)
    {
        var visual = ElementCompositionPreview.GetElementVisual(target);
        visual.CenterPoint = centerPoint;

        var scale = compositor.CreateVector3KeyFrameAnimation();
        scale.InsertKeyFrame(0.0f, new Vector3(minScale, minScale, 1f));
        scale.InsertKeyFrame(0.5f, new Vector3(maxScale, maxScale, 1f), ease);
        scale.InsertKeyFrame(1.0f, new Vector3(minScale, minScale, 1f), ease);
        scale.Duration = TimeSpan.FromMilliseconds(2200);
        scale.IterationBehavior = AnimationIterationBehavior.Forever;
        visual.StartAnimation("Scale", scale);

        var opacity = compositor.CreateScalarKeyFrameAnimation();
        opacity.InsertKeyFrame(0.0f, minOpacity);
        opacity.InsertKeyFrame(0.5f, maxOpacity, ease);
        opacity.InsertKeyFrame(1.0f, minOpacity, ease);
        opacity.Duration = TimeSpan.FromMilliseconds(2200);
        opacity.IterationBehavior = AnimationIterationBehavior.Forever;
        visual.StartAnimation("Opacity", opacity);
    }

    private void StopAnimations()
    {
        if (!_animating)
        {
            ResetVisuals();
            return;
        }
        _animating = false;
        ResetVisuals();
    }

    private void ResetVisuals()
    {
        var sheenVisual = ElementCompositionPreview.GetElementVisual(_sheenRect);
        sheenVisual.StopAnimation("Translation");
        sheenVisual.Properties.InsertVector3("Translation", Vector3.Zero);
        sheenVisual.Opacity = 0f;

        var chevronVisual = ElementCompositionPreview.GetElementVisual(_chevron);
        chevronVisual.StopAnimation("Translation");
        chevronVisual.Properties.InsertVector3("Translation", Vector3.Zero);

        var haloVisual = ElementCompositionPreview.GetElementVisual(_halo);
        haloVisual.StopAnimation("Scale");
        haloVisual.StopAnimation("Opacity");
        haloVisual.Scale = Vector3.One;
        haloVisual.Opacity = 1f;

        var orbVisual = ElementCompositionPreview.GetElementVisual(_orb);
        orbVisual.StopAnimation("Scale");
        orbVisual.StopAnimation("Opacity");
        orbVisual.Scale = Vector3.One;
        orbVisual.Opacity = 1f;
    }

    private static Color ColorFromArgb(uint argb) => Color.FromArgb(
        (byte)(argb >> 24),
        (byte)(argb >> 16),
        (byte)(argb >> 8),
        (byte)argb);

    private static PathGeometry BuildMonogramGeometry()
    {
        // M28 23h41v11H58v28c0 10-8 18-19 18-7 0-13-3-18-9l8-8c3 4 6 6 10 6 5 0 8-4 8-9V34H28Z
        var figure = new PathFigure
        {
            StartPoint = new Point(28, 23),
            IsClosed = true,
            IsFilled = true,
            Segments =
            {
                new LineSegment { Point = new Point(69, 23) },
                new LineSegment { Point = new Point(69, 34) },
                new LineSegment { Point = new Point(58, 34) },
                new LineSegment { Point = new Point(58, 62) },
                new BezierSegment
                {
                    Point1 = new Point(58, 72),
                    Point2 = new Point(50, 80),
                    Point3 = new Point(39, 80)
                },
                new BezierSegment
                {
                    Point1 = new Point(32, 80),
                    Point2 = new Point(26, 77),
                    Point3 = new Point(21, 71)
                },
                new LineSegment { Point = new Point(29, 63) },
                new BezierSegment
                {
                    Point1 = new Point(32, 67),
                    Point2 = new Point(35, 69),
                    Point3 = new Point(39, 69)
                },
                new BezierSegment
                {
                    Point1 = new Point(44, 69),
                    Point2 = new Point(47, 65),
                    Point3 = new Point(47, 60)
                },
                new LineSegment { Point = new Point(47, 34) },
                new LineSegment { Point = new Point(28, 34) }
            }
        };

        var geometry = new PathGeometry();
        geometry.Figures.Add(figure);
        return geometry;
    }

    private static PathGeometry BuildChevronGeometry()
    {
        var figure = new PathFigure
        {
            StartPoint = new Point(72, 47),
            IsClosed = false,
            IsFilled = false,
            Segments =
            {
                new LineSegment { Point = new Point(82, 57) },
                new LineSegment { Point = new Point(72, 67) }
            }
        };

        var geometry = new PathGeometry();
        geometry.Figures.Add(figure);
        return geometry;
    }
}
