using Avalonia;
using Avalonia.Controls;
using Avalonia.Data;
using Avalonia.Threading;
using System.Runtime.CompilerServices;
using System.Windows.Media.Animation;

namespace System.Windows.Media.Animation
{
    public enum FillBehavior { HoldEnd, Stop }
    public enum EasingMode { EaseIn, EaseOut, EaseInOut }
    public abstract class Ease
    {
        public EasingMode EasingMode { get; set; } = EasingMode.EaseOut;
        protected abstract double In(double t);
        internal double Progress(double t) => EasingMode switch
        {
            EasingMode.EaseIn => In(t),
            EasingMode.EaseInOut => t < .5 ? In(2 * t) / 2 : 1 - In(2 * (1 - t)) / 2,
            _ => 1 - In(1 - t)
        };
    }

    public sealed class QuadraticEase : Ease { protected override double In(double t) => t * t; }
    public sealed class CubicEase : Ease { protected override double In(double t) => t * t * t; }
    public sealed class BackEase : Ease
    {
        public double Amplitude { get; set; } = 1;
        protected override double In(double t) => t * t * t - t * Amplitude * Math.Sin(Math.PI * t);
    }

    public sealed class DoubleAnimation(double? from, double to, TimeSpan duration)
    {
        public DoubleAnimation(double to, TimeSpan duration) : this(null, to, duration) { }
        public double? From => from;
        public double To => to;
        public TimeSpan Duration => duration;
        public double DecelerationRatio { get; set; }
        public FillBehavior FillBehavior { get; set; }
        public TimeSpan? BeginTime { get; set; } = TimeSpan.Zero;
        public Ease? EasingFunction { get; set; }
        public event EventHandler? Completed;
        internal void Finish() => Completed?.Invoke(this, EventArgs.Empty);
        // Constant speed, then a linear slowdown: the WPF timing curve.
        internal double Progress(double t)
        {
            if (DecelerationRatio > 0)
            {
                double d = DecelerationRatio, speed = 2 / (2 - d);
                t = t <= 1 - d ? speed * t : 1 - speed * (1 - t) * (1 - t) / (2 * d);
            }
            return EasingFunction?.Progress(t) ?? t;
        }
    }

    // One timer for every running animation, and none while the window is still.
    static class Clock
    {
        sealed class Run(object owner, object key, DoubleAnimation animation, double from, Action<double> set, Action release)
        {
            public object Owner => owner;
            public object Key => key;
            readonly long start = Diagnostics.Stopwatch.GetTimestamp();
            public double Current { get; private set; } = from;
            public void Release() => release();
            public bool Tick()
            {
                double total = animation.Duration.TotalMilliseconds;
                var elapsed = Diagnostics.Stopwatch.GetElapsedTime(start) - animation.BeginTime.GetValueOrDefault();
                if (elapsed < TimeSpan.Zero) return false;
                double t = total <= 0 ? 1 : Math.Min(1, elapsed.TotalMilliseconds / total);
                set(Current = from + (animation.To - from) * animation.Progress(t));
                return t >= 1;
            }
            public void Finish() { if (animation.FillBehavior == FillBehavior.Stop) release(); animation.Finish(); }
        }
        static readonly List<Run> Active = [];
        static readonly ConditionalWeakTable<object, Dictionary<object, Run>> Held = new();
        static DispatcherTimer? timer;

        internal static void Start(object owner, object key, DoubleAnimation? animation, double current, Action<double> set, Action release)
        {
            var held = Held.GetOrCreateValue(owner);
            if (held.Remove(key, out var old))
            {
                Active.Remove(old);
                current = old.Current;
                if (animation == null || animation.FillBehavior == FillBehavior.Stop) old.Release();
            }
            if (animation == null) return;
            var run = new Run(owner, key, animation, animation.From ?? current, set, release);
            held[key] = run;
            Active.Add(run);
            run.Tick();
            timer ??= new DispatcherTimer(TimeSpan.FromMilliseconds(8), DispatcherPriority.Render, (_, _) => Tick());
            timer.Start();
        }
        static void Tick()
        {
            foreach (var run in Active.ToArray())
            {
                if (!Active.Contains(run) || !run.Tick()) continue;
                Active.Remove(run);
                run.Finish();
            }
            if (Active.Count == 0) timer!.Stop();
        }
    }
}

namespace System.Windows
{
    public sealed record TransformProperty(string Name, Func<Media.Transform, double> Get, Action<Media.Transform, double> Set);

    public static class AnimationExtensions
    {
        static readonly TransformProperty ScaleX = new("ScaleX", t => ((Media.ScaleTransform)t).ScaleX, (t, v) => ((Media.ScaleTransform)t).ScaleX = v);
        static readonly TransformProperty ScaleY = new("ScaleY", t => ((Media.ScaleTransform)t).ScaleY, (t, v) => ((Media.ScaleTransform)t).ScaleY = v);
        static readonly TransformProperty X = new("X", t => ((Media.TranslateTransform)t).X, (t, v) => ((Media.TranslateTransform)t).X = v);
        static readonly TransformProperty Y = new("Y", t => ((Media.TranslateTransform)t).Y, (t, v) => ((Media.TranslateTransform)t).Y = v);

        extension(Media.ScaleTransform) { public static TransformProperty ScaleXProperty => ScaleX; public static TransformProperty ScaleYProperty => ScaleY; }
        extension(Media.TranslateTransform) { public static TransformProperty XProperty => X; public static TransformProperty YProperty => Y; }
        extension(Media.Transform transform)
        {
            public void BeginAnimation(TransformProperty property, DoubleAnimation? animation)
            {
                double resting = property.Get(transform);
                Clock.Start(transform, property, animation, resting, v => property.Set(transform, v), () => property.Set(transform, resting));
            }
        }
        extension(Control element)
        {
            public void BeginAnimation(StyledProperty<double> property, DoubleAnimation? animation)
            {
                IDisposable? layer = null;
                Clock.Start(element, property, animation, element.GetValue(property),
                    v => { var next = element.SetValue(property, v, BindingPriority.Animation); layer?.Dispose(); layer = next; },
                    () => { layer?.Dispose(); layer = null; });
            }
        }
    }
}
