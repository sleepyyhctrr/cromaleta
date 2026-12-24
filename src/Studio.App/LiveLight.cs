using System.Diagnostics;
using System.Numerics;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using Studio.Art;
using Studio.Lumen;

namespace Studio.App;

/// <summary>Turns the piece and moves its light with the pointer. The frames are calculated away from the interface,
/// always for the latest position, and the full-quality picture returns as soon as everything rests.</summary>
internal sealed class LiveLight
{
    const int Pixels = 512;
    readonly Image art;
    readonly Func<Design?> current;
    readonly Func<int> resolution;
    readonly Action<Exception> failed;
    Design? built, refused;
    Stage? stage;
    bool busy, running;
    Vector2 target, at, speed;
    long last;
    Lamp? held;
    CancellationTokenSource? work;
    Design? working;

    internal int Frames { get; private set; }
    internal double WorstFrame { get; private set; }
    internal bool Resting => !running && !busy;

    internal LiveLight(FrameworkElement area, Image art, Func<Design?> current, Func<int> resolution, Action<Exception> failed)
    {
        this.art = art; this.current = current; this.resolution = resolution; this.failed = failed;
        area.MouseMove += (_, e) =>
        {
            // A pressed button belongs to the handles, the shape or the stickers.
            if (e.LeftButton == MouseButtonState.Pressed || area.ActualWidth < 1 || area.ActualHeight < 1) return;
            var p = e.GetPosition(area);
            Aim(new((float)(p.X / area.ActualWidth * 2 - 1), (float)(p.Y / area.ActualHeight * 2 - 1)));
        };
        area.MouseLeave += (_, _) => Aim(Vector2.Zero);
        // The arrows turn the piece when it has the focus. Escape or leaving puts it back.
        art.Focusable = true;
        art.KeyDown += (_, e) =>
        {
            Vector2? step = e.Key switch
            {
                Key.Left => new(-.25f, 0), Key.Right => new(.25f, 0), Key.Up => new(0, -.25f), Key.Down => new(0, .25f), _ => null
            };
            if (step == null && (e.Key != Key.Escape || target == Vector2.Zero)) return;
            Aim(step == null ? Vector2.Zero : target + step.Value, true);
            e.Handled = true;
        };
        art.LostKeyboardFocus += (_, _) => { if (target != Vector2.Zero) Aim(Vector2.Zero, true); };
        // The surfaces take tens of megabytes. They are measured again if the piece comes back.
        art.Unloaded += (_, _) => { Stop(); stage = null; built = null; };
    }

    /// <summary>From -1 to 1 on each axis. The centre is the pose that is exported.</summary>
    /// <param name="deliberate">Asked for with the keyboard. With reduced motion it jumps there instead of travelling.</param>
    internal void Aim(Vector2 point, bool deliberate = false)
    {
        if (!Motion.Enabled && !deliberate || current() is not { } design || !Relief.Handles(design) || ReferenceEquals(design, refused)) return;
        target = Vector2.Clamp(point, -Vector2.One, Vector2.One);
        if (!Motion.Enabled) { at = target; speed = Vector2.Zero; }
        if (running) return;
        running = true;
        last = Stopwatch.GetTimestamp();
        CompositionTarget.Rendering += Tick;
    }

    /// <summary>Follows a lamp that is being dragged, or null when it is let go and the design has its place.</summary>
    internal void Hold(Lamp? lamp)
    {
        held = lamp;
        if (current() is not { } design || !Relief.Handles(design) || ReferenceEquals(design, refused) || running) return;
        running = true;
        last = Stopwatch.GetTimestamp();
        CompositionTarget.Rendering += Tick;
    }

    void Stop()
    {
        work?.Cancel();
        if (!running) return;
        running = false;
        CompositionTarget.Rendering -= Tick;
    }

    static Pose PoseAt(Vector2 p, Pose rest)
    {
        return p == Vector2.Zero ? rest : new(Vector3.Normalize(new(rest.Light.X + p.X * .85f, rest.Light.Y + p.Y * .6f, rest.Light.Z)), p.X * .2f, -p.Y * .13f);
    }

    void Tick(object? sender, EventArgs e)
    {
        long now = Stopwatch.GetTimestamp();
        float dt = MathF.Min(.04f, (float)Stopwatch.GetElapsedTime(last, now).TotalSeconds);
        last = now;
        // A spring close to critical damping: it follows, leans a little and never wobbles.
        speed += ((target - at) * 150 - speed * 21) * dt;
        at += speed * dt;
        bool still = (target - at).LengthSquared() < 1e-5f && speed.LengthSquared() < 1e-4f;
        if (still) at = target;
        if (current() is not { } design || !Relief.Handles(design)) { Stop(); at = target = speed = Vector2.Zero; return; }
        if (busy)
        {
            // Nobody will see the picture of a design that has already changed.
            if (!ReferenceEquals(working, design)) work?.Cancel();
            return;
        }
        bool rest = still;
        busy = true;
        _ = Next(design, PoseAt(at, held == null ? Relief.Rest(design) : Relief.At(held)), rest && held == null, rest && held == null && target == Vector2.Zero ? resolution() : 0);
    }

    /// <param name="exact">Size of the exported picture to come back to, or 0 while the piece is turned.</param>
    async Task Next(Design design, Pose pose, bool rest, int exact)
    {
        var mine = work = new CancellationTokenSource();
        var token = mine.Token;
        working = design;
        try
        {
            long start = Stopwatch.GetTimestamp();
            // Moving the lamp changes the light, not the surfaces.
            var known = built != null && built with { Lamp = design.Lamp } == design ? stage : null;
            var (made, picture) = await Task.Run(() =>
            {
                if (exact > 0) return (known, Painter.Draw(design, exact));
                var ready = known ?? Relief.Build(design, Pixels, token);
                token.ThrowIfCancellationRequested();
                return (ready, Relief.Picture(ready.Render(pose, (float)design.Shadow, !rest), Pixels, design));
            }, token);
            if (token.IsCancellationRequested) return;
            if (known != null && !rest) WorstFrame = Math.Max(WorstFrame, Stopwatch.GetElapsedTime(start).TotalMilliseconds);
            if (made != null) { stage = made; built = design; }
            // An edit made meanwhile has already painted something newer.
            if (!running || !ReferenceEquals(current(), design)) return;
            art.Source = picture;
            Frames++;
            // The pointer may have moved again while the last picture was being finished.
            if (rest && at == target) Stop();
        }
        catch (OperationCanceledException) when (token.IsCancellationRequested) { }
        catch (Exception ex)
        {
            // Keep the last good picture and wait for another design. Trying again would only fail again.
            // A design that arrived meanwhile still gets its turn.
            if (ReferenceEquals(current(), design)) Stop();
            refused = design;
            failed(ex);
        }
        finally { busy = false; work = null; working = null; }
    }
}

internal partial class MainWindow
{
    internal LiveLight? liveLight;

    internal string MatterName(Matter? matter) => MatterNames.Of(matter, (es, en, zh) => L(es, en, zh));

    FrameworkElement MatterPicker()
    {
        var grid = new System.Windows.Controls.Primitives.UniformGrid { Columns = 5 };
        Matter?[] choices = [null, .. Enum.GetValues<Matter>()];
        foreach (var matter in choices)
        {
            var sample = D with { Matter = matter, FullImage = false, Image = null, Label = "", Badge = "", Stickers = [],
                Positions = [new(Visible: false), new(), new(), new()] };
            bool on = D.Matter == matter;
            string name = MatterName(matter);
            var pick = B(Pic(Painter.Draw(sample, 96), 46), () => Edit(D with { Matter = matter }), name, on ? "Tint" : null);
            pick.Padding = new Thickness(1);
            pick.BorderBrush = on ? C("Accent") : Brushes.Transparent;
            System.Windows.Automation.AutomationProperties.SetName(pick, name);
            System.Windows.Automation.AutomationProperties.SetAutomationId(pick, "Matter-" + (matter?.ToString() ?? "Classic"));
            grid.Children.Add(Gap(pick, 1, 1, 1, 1));
        }
        return grid;
    }
}
