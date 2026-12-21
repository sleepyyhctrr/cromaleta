using System.Windows;
using Studio.App;
using Xunit;

namespace Studio.Core.Tests;

public sealed class GradientAxisTests
{
    static void Near(double expected, double actual) =>
        Assert.InRange(actual, expected - 1e-9, expected + 1e-9);

    [Theory]
    [InlineData(0, .14, .5, .86, .5)]
    [InlineData(90, .5, .14, .5, .86)]
    [InlineData(180, .86, .5, .14, .5)]
    [InlineData(270, .5, .86, .5, .14)]
    public void EndpointsAtCardinals(double angle, double sx, double sy, double ex, double ey)
    {
        var (start, end) = GradientAxis.Endpoints(angle);
        Near(sx, start.X); Near(sy, start.Y);
        Near(ex, end.X); Near(ey, end.Y);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(45)]
    [InlineData(90)]
    [InlineData(180)]
    [InlineData(225)]
    [InlineData(270)]
    [InlineData(315)]
    public void DirectionAndOppositeRoundTrip(double degrees)
    {
        var (start, end) = GradientAxis.Endpoints(degrees);
        var (backStart, backEnd) = GradientAxis.Endpoints(degrees + 180);
        Near(end.X, backStart.X); Near(end.Y, backStart.Y);
        Near(start.X, backEnd.X); Near(start.Y, backEnd.Y);
        Near(degrees, GradientAxis.AngleAt(end, 12));
        Near(.5, GradientAxis.StopAt(new Point(.5, .5), degrees));
    }

    [Fact]
    public void AngleAtKeepsPreviousInDeadZone()
    {
        Near(123.5, GradientAxis.AngleAt(new Point(.5, .5), 123.5));
        Near(250.25, GradientAxis.AngleAt(new Point(.52, .51), 250.25));
        Near(90, GradientAxis.AngleAt(new Point(.5, .55), 123.5));
    }

    [Fact]
    public void StopAtProjectsLaterallyOntoAxis()
    {
        Near(.25, GradientAxis.StopAt(new Point(.32, .85), 0));
        Near(.75, GradientAxis.StopAt(new Point(.32, .1), 180));
        Near(.25, GradientAxis.StopAt(new Point(.15, .32), 90));
    }

    [Fact]
    public void StopAtClampsToAllowedLimits()
    {
        Near(.01, GradientAxis.StopAt(new Point(.14, .5), 0));
        Near(.99, GradientAxis.StopAt(new Point(.86, .5), 362));
        Near(.01, GradientAxis.StopAt(new Point(0, .5), 0));
        Near(.99, GradientAxis.StopAt(new Point(1, .5), 0));
    }
}
