using System.Numerics;
using Microsoft.UI.Composition;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Hosting;
using Microsoft.UI.Xaml.Media;
using Windows.UI.ViewManagement;

namespace WidBarWidget1.ExtensionApp;

// One instance per surface; all animation completions are invalidated on state changes.
internal sealed class WidgetPreview : Grid
{
    private readonly TextBlock heart = new() { Text = "🩷", FontSize = 12, HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Top, Margin = new Thickness(0, -3, -5, 0), RenderTransformOrigin = new Windows.Foundation.Point(0, 1) };
    private readonly TextBlock words = new() { FontSize = 13, TextTrimming = TextTrimming.CharacterEllipsis, MaxLines = 1, VerticalAlignment = VerticalAlignment.Center };
    private readonly TextBlock mail = new() { Text = "✉️", FontSize = 18, HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Center, Visibility = Visibility.Collapsed };
    private readonly Canvas wordsHost = new() { Height = 20, VerticalAlignment = VerticalAlignment.Center };
    private readonly Grid textArea = new() { Margin = new Thickness(8, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center };
    private readonly UISettings ui = new();
    private readonly Action<string> log;
    private int generation;
    private string tier = "Show message", current = "";
    private bool unread, hideRead = true, pending, active = true, running, arriving, outgoingVisible;
    private double lastWidth;

    public WidgetPreview(string avatar, Action<string> log)
    {
        this.log = log;
        Padding = new Thickness(12, 0, 12, 0); VerticalAlignment = VerticalAlignment.Center;
        ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        var face = new Grid { Width = 32, Height = 32 };
        face.Children.Add(new TextBlock { Text = avatar, FontSize = 22, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center });
        face.Children.Add(heart); Children.Add(face);
        wordsHost.Children.Add(words); textArea.Children.Add(wordsHost); textArea.Children.Add(mail); SetColumn(textArea, 1); Children.Add(textArea);
        // Translation only exists on a visual after this; stopping it earlier throws.
        foreach (var element in new UIElement[] { heart, words, mail }) ElementCompositionPreview.SetIsTranslationEnabled(element, true);
        Loaded += (_, _) => Safe(() => { if (pending) Start(); else Render(); });
        Unloaded += (_, _) => Safe(() => { Cancel(); pending = false; });
        SizeChanged += (_, _) => Safe(() => { if (Math.Abs(lastWidth - ActualWidth) > .5) { lastWidth = ActualWidth; if (running) { var arrival = pending || arriving; Cancel(); if (arrival) { words.Text = ""; pending = active; if (pending) Start(); } else Render(); } else if (pending) Start(); } });
        wordsHost.SizeChanged += (_, e) => Safe(() => { if (words.TextTrimming != TextTrimming.None) words.Width = e.NewSize.Width; });
        PointerEntered += (_, _) => Safe(() => { if (!running) Scroll(); });
    }
    private void Safe(Action action) { try { action(); } catch (Exception e) { log($"error {e.GetType().Name}: {e.Message}"); } }
    public void SetWidth(double width) => Safe(() => Width = width);
    public void SetActive(bool value) => Safe(() => { active = value; if (!value) { Cancel(); pending = false; } else Render(); });
    public void SetState(string text, bool isUnread, string style, bool hide, bool arrival = false)
    {
        Safe(() => { if (!arrival && current == text && unread == isUnread && tier == style && hideRead == hide) return; var wasVisible = ShowText && textArea.Visibility == Visibility.Visible && words.Text == current; Cancel(); current = text; unread = isUnread; tier = style; hideRead = hide; pending = arrival && active; outgoingVisible = pending && wasVisible; if (pending) { words.Text = outgoingVisible ? words.Text : ""; textArea.Visibility = ShowText ? Visibility.Visible : Visibility.Collapsed; if (IsLoaded && ActualWidth > 0) Start(); } else Render(); });
    }
    private bool ShowText => tier == "Show message" && (unread || !hideRead) && current.Length > 0;
    private void Cancel()
    {
        if (running || pending) log("animation cancelled");
        generation++; running = false; arriving = false;
        foreach (var element in new UIElement[] { heart, words, mail }) { var v = ElementCompositionPreview.GetElementVisual(element); v.StopAnimation("Scale"); v.StopAnimation("Opacity"); v.StopAnimation("Translation.X"); if (v.Clip is InsetClip c) c.StopAnimation("RightInset"); v.Clip = null; v.Scale = Vector3.One; v.Opacity = 1; v.Properties.InsertVector3("Translation", Vector3.Zero); }
        var areaVisual = ElementCompositionPreview.GetElementVisual(textArea); areaVisual.Clip = null;
        FitWords();
        mail.Visibility = Visibility.Collapsed;
    }
    private void FitWords() { words.TextTrimming = TextTrimming.CharacterEllipsis; if (wordsHost.ActualWidth > 0) words.Width = wordsHost.ActualWidth; else words.ClearValue(WidthProperty); }
    private void Render()
    {
        heart.Visibility = unread && tier != "None" ? Visibility.Visible : Visibility.Collapsed;
        textArea.Visibility = ShowText ? Visibility.Visible : Visibility.Collapsed;
        words.Text = current; ElementCompositionPreview.GetElementVisual(words).Opacity = 1; mail.Visibility = Visibility.Collapsed; outgoingVisible = ShowText;
    }
    private async void Start()
    {
        try
        {
            if (!IsLoaded || ActualWidth <= 0 || !active) return;
            pending = false; running = true; arriving = true; log($"arrival started width={ActualWidth}"); int id = generation;
            heart.Visibility = unread && tier != "None" ? Visibility.Visible : Visibility.Collapsed;
            textArea.Visibility = ShowText ? Visibility.Visible : Visibility.Collapsed;
            if (!ui.AnimationsEnabled || tier == "None") { Render(); running = false; return; }
            var hv = ElementCompositionPreview.GetElementVisual(heart); var c = hv.Compositor;
            if (outgoingVisible && words.Text.Length > 0) { var oldVisual = ElementCompositionPreview.GetElementVisual(words); await Animate(oldVisual, "Opacity", 1, 0, 180); if (id != generation) return; oldVisual.StopAnimation("Opacity"); oldVisual.Opacity = 0; outgoingVisible = false; }
            words.Text = "";
            hv.CenterPoint = new Vector3(0, (float)Math.Max(heart.ActualHeight, 17), 0);
            var scale = c.CreateVector3KeyFrameAnimation(); scale.InsertKeyFrame(0, Vector3.Zero); scale.InsertKeyFrame(.7f, new Vector3(1.35f, 1.35f, 1)); scale.InsertKeyFrame(1, Vector3.One); scale.Duration = TimeSpan.FromMilliseconds(350);
            await Run(c, () => hv.StartAnimation("Scale", scale)); if (id != generation) return;
            if (ShowText)
            {
                var enter = ElementCompositionPreview.GetElementVisual(mail); mail.Visibility = Visibility.Visible; UpdateLayout(); float rest = -(float)mail.ActualWidth / 2; enter.Opacity = 0; enter.Properties.InsertVector3("Translation", new Vector3(rest - 24, 0, 0));
                var slide = c.CreateScalarKeyFrameAnimation(); slide.InsertKeyFrame(0, rest - 24); slide.InsertKeyFrame(1, rest); slide.Duration = TimeSpan.FromMilliseconds(250);
                var fade = c.CreateScalarKeyFrameAnimation(); fade.InsertKeyFrame(0, 0); fade.InsertKeyFrame(1, 1); fade.Duration = TimeSpan.FromMilliseconds(250);
                await Run(c, () => { ElementCompositionPreview.SetIsTranslationEnabled(mail, true); enter.StartAnimation("Translation.X", slide); enter.StartAnimation("Opacity", fade); }); if (id != generation) return;
                enter.StopAnimation("Translation.X"); enter.StopAnimation("Opacity"); enter.Properties.InsertVector3("Translation", new Vector3(rest, 0, 0)); enter.Opacity = 1;
                words.Text = current; ElementCompositionPreview.GetElementVisual(words).Opacity = 1; UpdateLayout(); float width = (float)wordsHost.ActualWidth;
                if (width > 0)
                {
                    words.Width = width;
                    var wv = ElementCompositionPreview.GetElementVisual(wordsHost); var mv = ElementCompositionPreview.GetElementVisual(mail);
                    var clip = c.CreateInsetClip(); wv.Clip = clip; clip.RightInset = width; mail.Visibility = Visibility.Visible;
                    float start = -(float)mail.ActualWidth / 2;
                    var easing = c.CreateCubicBezierEasingFunction(new Vector2(.65f, 0), new Vector2(.25f, 1));
                    var move = c.CreateScalarKeyFrameAnimation(); move.InsertKeyFrame(0, start); move.InsertKeyFrame(.08f, start - 3); move.InsertKeyFrame(1, start + width, easing); move.Duration = TimeSpan.FromMilliseconds(1350);
                    var reveal = c.CreateScalarKeyFrameAnimation(); reveal.InsertKeyFrame(0, width); reveal.InsertKeyFrame(.08f, width + 3); reveal.InsertKeyFrame(1, 0, easing); reveal.Duration = move.Duration;
                    await Run(c, () => { ElementCompositionPreview.SetIsTranslationEnabled(mail, true); mv.StartAnimation("Translation.X", move); clip.StartAnimation("RightInset", reveal); }); if (id != generation) return;
                    if (id != generation) return;
                    wv.Clip = null; await Animate(mv, "Opacity", 1, 0, 250); if (id != generation) return; mail.Visibility = Visibility.Collapsed; mv.StopAnimation("Opacity"); mv.Opacity = 1; mv.StopAnimation("Translation.X"); mv.Properties.InsertVector3("Translation", Vector3.Zero);
                    await ScrollAsync(id); if (id != generation) return;
                }
            }
            var pulse = c.CreateVector3KeyFrameAnimation(); pulse.InsertKeyFrame(0, Vector3.One); pulse.InsertKeyFrame(.5f, new Vector3(1.18f, 1.18f, 1)); pulse.InsertKeyFrame(1, Vector3.One); pulse.Duration = TimeSpan.FromMilliseconds(1200); pulse.IterationBehavior = AnimationIterationBehavior.Count; pulse.IterationCount = 5;
            await Run(c, () => hv.StartAnimation("Scale", pulse)); if (id == generation) { running = false; log("arrival finished"); Render(); }
        }
        catch (Exception e) { log($"error {e.GetType().Name}: {e.Message}"); running = false; Safe(Render); }
    }
    private static Task Run(Compositor c, Action start)
    {
        var done = new TaskCompletionSource(); var batch = c.CreateScopedBatch(CompositionBatchTypes.Animation);
        batch.Completed += (_, _) => { try { done.TrySetResult(); batch.Dispose(); } catch (Exception e) { System.Diagnostics.Debug.WriteLine(e); } };
        start(); batch.End(); return done.Task;
    }
    private static Task Animate(Visual v, string property, float from, float to, int ms)
    { var a = v.Compositor.CreateScalarKeyFrameAnimation(); a.InsertKeyFrame(0, from); a.InsertKeyFrame(1, to); a.Duration = TimeSpan.FromMilliseconds(ms); return Run(v.Compositor, () => v.StartAnimation(property, a)); }
    private async void Scroll() { try { if (ui.AnimationsEnabled && ShowText && !running) { running = true; var id = generation; await ScrollAsync(id); if (id == generation) running = false; } } catch (Exception e) { running = false; System.Diagnostics.Debug.WriteLine(e); } }
    private async Task ScrollAsync(int id)
    {
        if (!ui.AnimationsEnabled || !ShowText || wordsHost.ActualWidth <= 0) return;
        var measure = new TextBlock { Text = current, FontSize = words.FontSize }; measure.Measure(new Windows.Foundation.Size(double.PositiveInfinity, double.PositiveInfinity));
        float distance = (float)Math.Max(0, measure.DesiredSize.Width - wordsHost.ActualWidth); if (distance <= 0) return;
        words.TextTrimming = TextTrimming.None; words.Width = measure.DesiredSize.Width;
        var v = ElementCompositionPreview.GetElementVisual(words); var clip = ElementCompositionPreview.GetElementVisual(wordsHost); clip.Clip = clip.Compositor.CreateInsetClip();
        ElementCompositionPreview.SetIsTranslationEnabled(words, true);
        await Animate(v, "Translation.X", 0, -distance, (int)Math.Max(1400, distance * 35));
        if (id == generation) { v.StopAnimation("Translation.X"); v.Properties.InsertVector3("Translation", Vector3.Zero); FitWords(); clip.Clip = null; }
    }
}
