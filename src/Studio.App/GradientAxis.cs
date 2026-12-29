using System.Windows;

namespace Studio.App;

// Normalized square, clockwise angles in screen coordinates, matching LinearGradientBrush.
internal static class GradientAxis
{
    const double Radius = .36;
    const double DeadZone = .04;
    static readonly Point Center = new(.5, .5);

    internal static (Point Start, Point End) Endpoints(double angle)
    {
        double radians = angle * Math.PI / 180;
        var offset = new Vector(Math.Cos(radians), Math.Sin(radians)) * Radius;
        return (Center - offset, Center + offset);
    }

    internal static double AngleAt(Point normalized, double previous)
    {
        var offset = normalized - Center;
        double angle = offset.LengthSquared < DeadZone * DeadZone
            ? previous : Math.Atan2(offset.Y, offset.X) * 180 / Math.PI;
        return (angle % 360 + 360) % 360;
    }

    internal static double StopAt(Point normalized, double angle)
    {
        var (start, end) = Endpoints(angle);
        var axis = end - start;
        var offset = normalized - start;
        double t = (offset.X * axis.X + offset.Y * axis.Y) / axis.LengthSquared;
        return Math.Clamp(t, .01, .99);
    }
}
