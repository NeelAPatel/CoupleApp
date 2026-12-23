using System.Runtime.CompilerServices;
using Microsoft.UI.Dispatching;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Animation;
using Windows.Foundation;
using Windows.UI.ViewManagement;

namespace LittleHearts;

internal static class Motion
{
    private static readonly UISettings Settings = new();
    private static readonly ConditionalWeakTable<FrameworkElement, object> InteractiveElements = new();
    private static readonly Dictionary<FrameworkElement, Action> StopActions = new();

    public static bool Enabled => Settings.AnimationsEnabled;
    public const int DurationMilliseconds = 250;

    public static void Interactive(FrameworkElement element, double hover = 1.03)
    {
        if (InteractiveElements.TryGetValue(element, out _)) return;

        var transform = element.RenderTransform as ScaleTransform ?? new ScaleTransform();
        element.RenderTransform = transform;
        element.RenderTransformOrigin = new Point(0.5, 0.5);
        var pointerOver = false;
        var pressed = false;

        void Scale()
        {
            var value = !Enabled ? 1 : pressed ? 0.96 : pointerOver ? hover : 1;
            transform.ScaleX = transform.ScaleY = value;
        }

        element.PointerEntered += (_, _) => { pointerOver = true; Scale(); };
        element.PointerExited += (_, _) => { pointerOver = false; pressed = false; Scale(); };
        element.PointerPressed += (_, _) => { pressed = true; Scale(); };
        element.PointerReleased += (_, args) =>
        {
            pressed = false;
            var position = args.GetCurrentPoint(element).Position;
            pointerOver = position.X >= 0 && position.Y >= 0 && position.X <= element.ActualWidth && position.Y <= element.ActualHeight;
            Scale();
        };
        element.PointerCanceled += (_, _) => { pointerOver = false; pressed = false; Scale(); };
        element.PointerCaptureLost += (_, _) => { pressed = false; Scale(); };
        element.Unloaded += (_, _) => { pointerOver = false; pressed = false; Scale(); };
        InteractiveElements.Add(element, new object());
    }

    public static void InteractiveControls(FrameworkElement root)
    {
        void Scan(DependencyObject parent)
        {
            if (parent is FrameworkElement element && (element is Button || element is GridViewItem))
                Interactive(element);

            var count = VisualTreeHelper.GetChildrenCount(parent);
            for (var index = 0; index < count; index++) Scan(VisualTreeHelper.GetChild(parent, index));
        }

        void ScanTree() => Scan(root);
        root.Loaded += (_, _) => ScanTree();
        root.LayoutUpdated += (_, _) => ScanTree();
        ScanTree();
    }

    public static void Pop(FrameworkElement element)
    {
        Stop(element);
        if (!Enabled)
        {
            element.Opacity = 1;
            return;
        }

        var transform = new ScaleTransform { ScaleX = 0.72, ScaleY = 0.72 };
        element.RenderTransform = transform;
        element.RenderTransformOrigin = new Point(0.5, 0.5);
        element.Opacity = 0;
        var storyboard = new Storyboard();
        AddScalePop(storyboard, transform, "ScaleX");
        AddScalePop(storyboard, transform, "ScaleY");
        Add(storyboard, element, "Opacity", 0, 1, true, DurationMilliseconds);
        Run(element, storyboard, () =>
        {
            if (ReferenceEquals(element.RenderTransform, transform)) element.RenderTransform = null;
            element.Opacity = 1;
        }, null);
    }

    public static Storyboard? Animate(FrameworkElement element, double fromX, double toX, double fromOpacity, double toOpacity, bool entering, Action? completed, bool vertical = false, int durationMilliseconds = DurationMilliseconds)
    {
        Stop(element);
        if (!Enabled)
        {
            element.RenderTransform = null;
            element.Opacity = 1;
            completed?.Invoke();
            return null;
        }

        var transform = new TranslateTransform { X = vertical ? 0 : fromX, Y = vertical ? fromX : 0 };
        element.RenderTransform = transform;
        element.Opacity = fromOpacity;
        var storyboard = new Storyboard();
        var duration = Math.Clamp(durationMilliseconds, 167, 333);
        Add(storyboard, transform, vertical ? "Y" : "X", fromX, toX, entering, duration);
        Add(storyboard, element, "Opacity", fromOpacity, toOpacity, entering, duration);
        Run(element, storyboard, () =>
        {
            if (ReferenceEquals(element.RenderTransform, transform)) element.RenderTransform = null;
            element.Opacity = 1;
        }, completed);
        return storyboard;
    }

    public static void Fly(FrameworkElement element, Point from, Point to, Action? completed = null, int durationMilliseconds = DurationMilliseconds)
    {
        Stop(element);
        if (!Enabled)
        {
            element.RenderTransform = null;
            element.Opacity = 1;
            completed?.Invoke();
            return;
        }

        var transform = new TranslateTransform { X = from.X, Y = from.Y };
        element.RenderTransform = transform;
        element.Opacity = 1;
        var storyboard = new Storyboard();
        var duration = Math.Clamp(durationMilliseconds, 167, 333);
        Add(storyboard, transform, "X", from.X, to.X, false, duration);
        Add(storyboard, transform, "Y", from.Y, to.Y, false, duration);
        Add(storyboard, element, "Opacity", 1, 0, false, duration);
        Run(element, storyboard, () =>
        {
            if (ReferenceEquals(element.RenderTransform, transform)) element.RenderTransform = null;
            element.Opacity = 1;
        }, completed);
    }

    public static void CrossFade(FrameworkElement element, Action swap, int durationMilliseconds = DurationMilliseconds)
    {
        Stop(element);
        if (!Enabled)
        {
            swap();
            element.Opacity = 1;
            return;
        }

        var duration = Math.Clamp(durationMilliseconds, 167, 333);
        var started = DateTime.UtcNow;
        var swapped = false;
        var timer = DispatcherQueue.GetForCurrentThread().CreateTimer();
        timer.Interval = TimeSpan.FromMilliseconds(16);
        element.Opacity = 1;

        void StopFade()
        {
            timer.Stop();
            StopActions.Remove(element);
            element.Opacity = 1;
        }

        StopActions[element] = StopFade;
        timer.Tick += (_, _) =>
        {
            var progress = Math.Min(1, (DateTime.UtcNow - started).TotalMilliseconds / duration);
            if (!swapped && progress >= 0.5)
            {
                swapped = true;
                swap();
            }

            var phase = progress < 0.5 ? progress * 2 : (progress - 0.5) * 2;
            var eased = 1 - Math.Pow(1 - phase, 3);
            element.Opacity = progress < 0.5 ? 1 - eased : eased;
            if (progress < 1) return;

            timer.Stop();
            if (StopActions.TryGetValue(element, out var current) && current == StopFade)
                StopActions.Remove(element);
            element.Opacity = 1;
        };
        timer.Start();
    }

    public static void CollapseUp(FrameworkElement element, IEnumerable<FrameworkElement> following, Action? completed = null, int durationMilliseconds = DurationMilliseconds)
    {
        Stop(element);
        var trailing = following.ToArray();
        if (!Enabled)
        {
            completed?.Invoke();
            return;
        }

        var height = Math.Max(1, element.ActualHeight);
        var originals = trailing.ToDictionary(item => item, item => item.RenderTransform);
        var storyboard = new Storyboard();
        var duration = Math.Clamp(durationMilliseconds, 167, 333);
        Add(storyboard, element, "Opacity", 1, 0, false, duration);
        foreach (var item in trailing)
        {
            var transform = new TranslateTransform();
            item.RenderTransform = transform;
            Add(storyboard, transform, "Y", 0, -height, false, duration);
        }

        Run(element, storyboard, () =>
        {
            foreach (var (item, transform) in originals) item.RenderTransform = transform;
            element.Opacity = 1;
        }, completed);
    }

    public static void Stop(FrameworkElement element)
    {
        if (StopActions.TryGetValue(element, out var stop)) stop();
    }

    public static DispatcherQueueTimer? AnimateValue(double from, double to, Action<double> update, Action? completed = null, int durationMilliseconds = DurationMilliseconds)
    {
        if (!Enabled || from == to)
        {
            update(to);
            completed?.Invoke();
            return null;
        }

        var duration = Math.Clamp(durationMilliseconds, 167, 333);
        var started = DateTime.UtcNow;
        var timer = DispatcherQueue.GetForCurrentThread().CreateTimer();
        timer.Interval = TimeSpan.FromMilliseconds(16);
        timer.Tick += (_, _) =>
        {
            var progress = Math.Min(1, (DateTime.UtcNow - started).TotalMilliseconds / duration);
            var eased = 1 - Math.Pow(1 - progress, 3);
            update(from + (to - from) * eased);
            if (progress >= 1)
            {
                timer.Stop();
                completed?.Invoke();
            }
        };
        timer.Start();
        return timer;
    }

    private static void Run(FrameworkElement element, Storyboard storyboard, Action cleanup, Action? completed)
    {
        void StopRun()
        {
            storyboard.Stop();
            if (StopActions.TryGetValue(element, out var current) && current == StopRun)
                StopActions.Remove(element);
            cleanup();
        }

        StopActions[element] = StopRun;
        storyboard.Completed += (_, _) =>
        {
            if (!StopActions.TryGetValue(element, out var current) || current != StopRun) return;
            StopActions.Remove(element);
            cleanup();
            completed?.Invoke();
        };
        storyboard.Begin();
    }

    private static void AddScalePop(Storyboard storyboard, DependencyObject target, string property)
    {
        var animation = new DoubleAnimationUsingKeyFrames();
        animation.KeyFrames.Add(new LinearDoubleKeyFrame { KeyTime = KeyTime.FromTimeSpan(TimeSpan.Zero), Value = 0.72 });
        animation.KeyFrames.Add(new SplineDoubleKeyFrame
        {
            KeyTime = KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(150)),
            Value = 1.12,
            KeySpline = new KeySpline { ControlPoint1 = new Point(0, 0), ControlPoint2 = new Point(0.2, 1) }
        });
        animation.KeyFrames.Add(new SplineDoubleKeyFrame
        {
            KeyTime = KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(DurationMilliseconds)),
            Value = 1,
            KeySpline = new KeySpline { ControlPoint1 = new Point(0.2, 0), ControlPoint2 = new Point(1, 1) }
        });
        Storyboard.SetTarget(animation, target);
        Storyboard.SetTargetProperty(animation, property);
        storyboard.Children.Add(animation);
    }

    private static void Add(Storyboard storyboard, DependencyObject target, string property, double from, double to, bool entering, int durationMilliseconds)
    {
        var animation = new DoubleAnimationUsingKeyFrames();
        animation.KeyFrames.Add(new LinearDoubleKeyFrame { KeyTime = KeyTime.FromTimeSpan(TimeSpan.Zero), Value = from });
        animation.KeyFrames.Add(new SplineDoubleKeyFrame
        {
            KeyTime = KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(durationMilliseconds)), Value = to,
            KeySpline = new KeySpline { ControlPoint1 = entering ? new Point(0, 0) : new Point(1, 0), ControlPoint2 = entering ? new Point(0, 1) : new Point(1, 1) }
        });
        Storyboard.SetTarget(animation, target);
        Storyboard.SetTargetProperty(animation, property);
        storyboard.Children.Add(animation);
    }
}
