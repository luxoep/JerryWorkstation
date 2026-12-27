using System.Numerics;
using Microsoft.UI.Composition;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Hosting;
using Microsoft.UI.Xaml.Media;
using Windows.UI.ViewManagement;

namespace JerryWorkstation.App.Services;

internal static class Visuals
{
    internal static readonly UISettings System = new();
    private static readonly Dictionary<uint, SolidColorBrush> Brushes = new();
    public static bool Motion { get; set; } = true;
    internal static bool Enabled => Motion && System.AnimationsEnabled;

    public static SolidColorBrush Brush(uint value)
    {
        if (!Brushes.TryGetValue(value, out var brush))
        {
            brush = new(Windows.UI.Color.FromArgb(
                (byte)(value >> 24), (byte)(value >> 16), (byte)(value >> 8), (byte)value));
            Brushes.Add(value, brush);
        }
        return brush;
    }

    // Apple-style fluid deceleration curve: rapid responsive start, cushioned velvety settle.
    internal static CubicBezierEasingFunction EaseOut(Compositor compositor) =>
        compositor.CreateCubicBezierEasingFunction(new Vector2(0.16f, 1.0f), new Vector2(0.30f, 1.0f));

    // Smooth symmetrical ease for exits and delicate hovers.
    internal static CubicBezierEasingFunction EaseInOut(Compositor compositor) =>
        compositor.CreateCubicBezierEasingFunction(new Vector2(0.40f, 0.0f), new Vector2(0.20f, 1.0f));

    private static void ResetVisual(UIElement element, float opacity = 1f)
    {
        ElementCompositionPreview.SetIsTranslationEnabled(element, true);
        var visual = ElementCompositionPreview.GetElementVisual(element);
        visual.StopAnimation("Opacity");
        visual.StopAnimation("Translation");
        visual.StopAnimation("Scale");
        visual.Opacity = opacity;
        visual.Properties.InsertVector3("Translation", Vector3.Zero);
        visual.Scale = Vector3.One;
    }

    // Cushioned entrance: fades 0 -> 1 while gliding smoothly from (offsetX, offsetY) -> (0, 0).
    public static void Reveal(UIElement element, float offsetX = 0f, float offsetY = 12f, int durationMs = 280, int delayMs = 0)
    {
        if (!Enabled)
        {
            ResetVisual(element, 1f);
            return;
        }
        ElementCompositionPreview.SetIsTranslationEnabled(element, true);
        var visual = ElementCompositionPreview.GetElementVisual(element);
        var compositor = visual.Compositor;
        var curve = EaseOut(compositor);

        visual.StopAnimation("Opacity");
        visual.StopAnimation("Translation");
        visual.Opacity = 0f;
        visual.Properties.InsertVector3("Translation", new Vector3(offsetX, offsetY, 0f));

        var fade = compositor.CreateScalarKeyFrameAnimation();
        fade.InsertKeyFrame(0f, 0f);
        fade.InsertKeyFrame(1f, 1f, curve);
        fade.Duration = TimeSpan.FromMilliseconds(Math.Max(160, durationMs - 30));
        if (delayMs > 0) fade.DelayTime = TimeSpan.FromMilliseconds(delayMs);
        visual.StartAnimation("Opacity", fade);

        var slide = compositor.CreateVector3KeyFrameAnimation();
        slide.InsertKeyFrame(0f, new Vector3(offsetX, offsetY, 0f));
        slide.InsertKeyFrame(1f, Vector3.Zero, curve);
        slide.Duration = TimeSpan.FromMilliseconds(durationMs);
        if (delayMs > 0) slide.DelayTime = TimeSpan.FromMilliseconds(delayMs);
        visual.StartAnimation("Translation", slide);
    }

    // Cushioned exit with CompositionScopedBatch completion callback (caller guards stale generations).
    public static void CrossFadeOut(UIElement element, float offsetX, float offsetY, int durationMs, Action onCompleted)
    {
        if (!Enabled)
        {
            ResetVisual(element, 1f);
            onCompleted();
            return;
        }
        ElementCompositionPreview.SetIsTranslationEnabled(element, true);
        var visual = ElementCompositionPreview.GetElementVisual(element);
        var compositor = visual.Compositor;
        var curve = EaseInOut(compositor);
        var batch = compositor.CreateScopedBatch(CompositionBatchTypes.Animation);

        var fade = compositor.CreateScalarKeyFrameAnimation();
        fade.InsertKeyFrame(1f, 0f, curve);
        fade.Duration = TimeSpan.FromMilliseconds(durationMs);
        visual.StartAnimation("Opacity", fade);

        if (Math.Abs(offsetX) > 0.1f || Math.Abs(offsetY) > 0.1f)
        {
            var slide = compositor.CreateVector3KeyFrameAnimation();
            slide.InsertKeyFrame(1f, new Vector3(offsetX, offsetY, 0f), curve);
            slide.Duration = TimeSpan.FromMilliseconds(durationMs);
            visual.StartAnimation("Translation", slide);
        }

        batch.Completed += (_, _) => onCompleted();
        batch.End();
    }

    // Centered scale + fade entrance for overlays, windows, side drawers, and modal cards.
    public static void ZoomReveal(UIElement element, float fromScale = 0.965f, float offsetX = 0f, float offsetY = 0f, int durationMs = 300)
    {
        if (!Enabled)
        {
            ResetVisual(element, 1f);
            return;
        }
        ElementCompositionPreview.SetIsTranslationEnabled(element, true);
        var visual = ElementCompositionPreview.GetElementVisual(element);
        var compositor = visual.Compositor;
        var curve = EaseOut(compositor);

        if (element is FrameworkElement fe && fe.ActualWidth > 1 && fe.ActualHeight > 1)
            visual.CenterPoint = new Vector3((float)(fe.ActualWidth / 2), (float)(fe.ActualHeight / 2), 0f);

        visual.StopAnimation("Opacity");
        visual.StopAnimation("Scale");
        visual.StopAnimation("Translation");
        visual.Opacity = 0f;
        visual.Scale = new Vector3(fromScale, fromScale, 1f);
        visual.Properties.InsertVector3("Translation", new Vector3(offsetX, offsetY, 0f));

        var fade = compositor.CreateScalarKeyFrameAnimation();
        fade.InsertKeyFrame(0f, 0f);
        fade.InsertKeyFrame(1f, 1f, curve);
        fade.Duration = TimeSpan.FromMilliseconds(Math.Max(180, durationMs - 30));
        visual.StartAnimation("Opacity", fade);

        var scale = compositor.CreateVector3KeyFrameAnimation();
        scale.InsertKeyFrame(0f, new Vector3(fromScale, fromScale, 1f));
        scale.InsertKeyFrame(1f, Vector3.One, curve);
        scale.Duration = TimeSpan.FromMilliseconds(durationMs);
        visual.StartAnimation("Scale", scale);

        if (Math.Abs(offsetX) > 0.1f || Math.Abs(offsetY) > 0.1f)
        {
            var slide = compositor.CreateVector3KeyFrameAnimation();
            slide.InsertKeyFrame(0f, new Vector3(offsetX, offsetY, 0f));
            slide.InsertKeyFrame(1f, Vector3.Zero, curve);
            slide.Duration = TimeSpan.FromMilliseconds(durationMs);
            visual.StartAnimation("Translation", slide);
        }
    }

    // Centered scale + fade exit for overlays and drawers.
    public static void ZoomHide(UIElement element, float toScale, float offsetX, float offsetY, int durationMs, Action onCompleted)
    {
        if (!Enabled)
        {
            ResetVisual(element, 1f);
            onCompleted();
            return;
        }
        ElementCompositionPreview.SetIsTranslationEnabled(element, true);
        var visual = ElementCompositionPreview.GetElementVisual(element);
        var compositor = visual.Compositor;
        var curve = EaseInOut(compositor);

        if (element is FrameworkElement fe && fe.ActualWidth > 1 && fe.ActualHeight > 1)
            visual.CenterPoint = new Vector3((float)(fe.ActualWidth / 2), (float)(fe.ActualHeight / 2), 0f);

        var batch = compositor.CreateScopedBatch(CompositionBatchTypes.Animation);

        var fade = compositor.CreateScalarKeyFrameAnimation();
        fade.InsertKeyFrame(1f, 0f, curve);
        fade.Duration = TimeSpan.FromMilliseconds(durationMs);
        visual.StartAnimation("Opacity", fade);

        var scale = compositor.CreateVector3KeyFrameAnimation();
        scale.InsertKeyFrame(1f, new Vector3(toScale, toScale, 1f), curve);
        scale.Duration = TimeSpan.FromMilliseconds(durationMs);
        visual.StartAnimation("Scale", scale);

        if (Math.Abs(offsetX) > 0.1f || Math.Abs(offsetY) > 0.1f)
        {
            var slide = compositor.CreateVector3KeyFrameAnimation();
            slide.InsertKeyFrame(1f, new Vector3(offsetX, offsetY, 0f), curve);
            slide.Duration = TimeSpan.FromMilliseconds(durationMs);
            visual.StartAnimation("Translation", slide);
        }

        batch.Completed += (_, _) => onCompleted();
        batch.End();
    }

    // Interruptible 2D translation glide (starts smoothly from current mid-flight value).
    public static void GlideTo(UIElement element, float targetX, float targetY, int durationMs = 280, bool animate = true)
    {
        ElementCompositionPreview.SetIsTranslationEnabled(element, true);
        var visual = ElementCompositionPreview.GetElementVisual(element);
        var target = new Vector3(targetX, targetY, 0f);
        if (!animate || !Enabled)
        {
            visual.StopAnimation("Translation");
            visual.Properties.InsertVector3("Translation", target);
            return;
        }
        var compositor = visual.Compositor;
        var anim = compositor.CreateVector3KeyFrameAnimation();
        anim.InsertKeyFrame(1f, target, EaseOut(compositor));
        anim.Duration = TimeSpan.FromMilliseconds(durationMs);
        visual.StartAnimation("Translation", anim);
    }

    // Interruptible opacity transition.
    public static void AnimateOpacity(UIElement element, float targetOpacity, int durationMs = 220, bool animate = true)
    {
        var visual = ElementCompositionPreview.GetElementVisual(element);
        if (!animate || !Enabled)
        {
            visual.StopAnimation("Opacity");
            visual.Opacity = targetOpacity;
            return;
        }
        var compositor = visual.Compositor;
        var anim = compositor.CreateScalarKeyFrameAnimation();
        anim.InsertKeyFrame(1f, targetOpacity, EaseOut(compositor));
        anim.Duration = TimeSpan.FromMilliseconds(durationMs);
        visual.StartAnimation("Opacity", anim);
    }

    // Interruptible centered scale transition.
    public static void AnimateScale(UIElement element, float targetScale, float centerX, float centerY, int durationMs = 240, bool animate = true)
    {
        var visual = ElementCompositionPreview.GetElementVisual(element);
        visual.CenterPoint = new Vector3(centerX, centerY, 0f);
        var target = new Vector3(targetScale, targetScale, 1f);
        if (!animate || !Enabled)
        {
            visual.StopAnimation("Scale");
            visual.Scale = target;
            return;
        }
        var compositor = visual.Compositor;
        var anim = compositor.CreateVector3KeyFrameAnimation();
        anim.InsertKeyFrame(1f, target, EaseOut(compositor));
        anim.Duration = TimeSpan.FromMilliseconds(durationMs);
        visual.StartAnimation("Scale", anim);
    }

    // Interruptible combined translation + scale transition (ideal for hover lift & skill tree orbs).
    public static void AnimateTransform(UIElement element, float targetX, float targetY, float targetScale, float centerX, float centerY, int durationMs = 260, bool animate = true)
    {
        ElementCompositionPreview.SetIsTranslationEnabled(element, true);
        var visual = ElementCompositionPreview.GetElementVisual(element);
        visual.CenterPoint = new Vector3(centerX, centerY, 0f);
        var targetPos = new Vector3(targetX, targetY, 0f);
        var targetScl = new Vector3(targetScale, targetScale, 1f);
        if (!animate || !Enabled)
        {
            visual.StopAnimation("Translation");
            visual.StopAnimation("Scale");
            visual.Properties.InsertVector3("Translation", targetPos);
            visual.Scale = targetScl;
            return;
        }
        var compositor = visual.Compositor;
        var curve = EaseOut(compositor);

        var move = compositor.CreateVector3KeyFrameAnimation();
        move.InsertKeyFrame(1f, targetPos, curve);
        move.Duration = TimeSpan.FromMilliseconds(durationMs);
        visual.StartAnimation("Translation", move);

        var scale = compositor.CreateVector3KeyFrameAnimation();
        scale.InsertKeyFrame(1f, targetScl, curve);
        scale.Duration = TimeSpan.FromMilliseconds(durationMs);
        visual.StartAnimation("Scale", scale);
    }

    // Micro-wave entrance for skill tree group cycles (zero XAML teardown).
    public static void WaveIn(UIElement element, float fromOffsetX, float fromScale, float fromOpacity, float centerX, float centerY, int durationMs, int delayMs)
    {
        ElementCompositionPreview.SetIsTranslationEnabled(element, true);
        var visual = ElementCompositionPreview.GetElementVisual(element);
        visual.CenterPoint = new Vector3(centerX, centerY, 0f);
        if (!Enabled)
        {
            visual.StopAnimation("Opacity");
            visual.StopAnimation("Translation");
            visual.StopAnimation("Scale");
            visual.Opacity = 1f;
            visual.Properties.InsertVector3("Translation", Vector3.Zero);
            visual.Scale = Vector3.One;
            return;
        }
        var compositor = visual.Compositor;
        var curve = EaseOut(compositor);

        var fade = compositor.CreateScalarKeyFrameAnimation();
        fade.InsertKeyFrame(0f, fromOpacity);
        fade.InsertKeyFrame(1f, 1f, curve);
        fade.Duration = TimeSpan.FromMilliseconds(durationMs);
        if (delayMs > 0) fade.DelayTime = TimeSpan.FromMilliseconds(delayMs);
        visual.StartAnimation("Opacity", fade);

        var move = compositor.CreateVector3KeyFrameAnimation();
        move.InsertKeyFrame(0f, new Vector3(fromOffsetX, 0f, 0f));
        move.InsertKeyFrame(1f, Vector3.Zero, curve);
        move.Duration = TimeSpan.FromMilliseconds(durationMs);
        if (delayMs > 0) move.DelayTime = TimeSpan.FromMilliseconds(delayMs);
        visual.StartAnimation("Translation", move);

        var scale = compositor.CreateVector3KeyFrameAnimation();
        scale.InsertKeyFrame(0f, new Vector3(fromScale, fromScale, 1f));
        scale.InsertKeyFrame(1f, Vector3.One, curve);
        scale.Duration = TimeSpan.FromMilliseconds(durationMs);
        if (delayMs > 0) scale.DelayTime = TimeSpan.FromMilliseconds(delayMs);
        visual.StartAnimation("Scale", scale);
    }
}
