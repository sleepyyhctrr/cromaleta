using System.Diagnostics;
using System.IO;
using System.Numerics;
using Studio.Lumen;

// Contact sheets and timings for the material engine. Writes only to the folder given.
var output = Directory.CreateDirectory(args.Length > 0 ? args[0] : "artifacts/lab").FullName;
if (args.Length > 1 && args[1] == "designs") { Designs.Run(output); return; }
if (args.Length > 1 && args[1] == "cases") { Cases.Run(output); return; }
if (args.Length > 1 && args[1] == "lamps") { Lamps.Run(output); return; }
var back = Outline.Parse("M5 42 Q5 24 24 24 H90 Q98 24 105 31 L126 51 H232 Q251 51 251 69 V212 Q251 231 233 231 H23 Q5 231 5 212 Z");
var paper = Outline.Parse("M24 50 Q24 42 32 42 H224 Q232 42 232 50 V200 H24 Z");
var front = Outline.Parse("M4 100 Q4 82 22 82 H234 Q252 82 252 100 V214 Q252 232 234 232 H22 Q4 232 4 214 Z");
var mark = Outline.Parse("M128 124 Q134 151 161 157 Q134 163 128 190 Q122 163 95 157 Q122 151 128 124 Z");
var looks = new (string Name, Matter Matter, string Top, string Bottom, string Mark, Matter MarkMatter)[]
{
    ("glass", Matter.Glass, "#7FE3D0", "#2FA7B8", "#FFFFFF", Matter.Porcelain), ("steel", Matter.Steel, "#C9CDD4", "#9BA3AF", "#E8A33D", Matter.Porcelain),
    ("leather", Matter.Leather, "#A9592F", "#7E3B1E", "#E3B565", Matter.Steel), ("magma", Matter.Magma, "#FF5A1F", "#FF3B12", "#2A2224", Matter.Porcelain),
    ("wax", Matter.Wax, "#F2B65C", "#E58A3A", "#FFF1D6", Matter.Wax), ("wood", Matter.Wood, "#C98F56", "#A86F3C", "#F4E9D8", Matter.Porcelain),
    ("porcelain", Matter.Porcelain, "#F3F1EC", "#DCD9D2", "#2D55C8", Matter.Porcelain), ("satin", Matter.Satin, "#9A86F5", "#6A4FD8", "#FFFFFF", Matter.Satin)
};
Piece[] Build((string Name, Matter Matter, string Top, string Bottom, string Mark, Matter MarkMatter) look)
{
    Vector3 top = Stage.Linear(look.Top), bottom = Stage.Linear(look.Bottom);
    float deep = look.Matter is Matter.Glass or Matter.Porcelain or Matter.Steel ? .62f : .7f;
    return [new(back, look.Matter == Matter.Glass ? Matter.Satin : look.Matter, top * deep, bottom * deep, -15, 4, 5),
        new(paper, Matter.Paper, Stage.Linear("#FBFAF6"), Stage.Linear("#ECE9E2"), -9, 1, 1),
        new(front, look.Matter, top, bottom, 0, 7, 9), new(mark, look.MarkMatter, Stage.Linear(look.Mark), Stage.Linear(look.Mark), 1.5f, 5, 4)];
}
new Stage(Build(looks[0]), 64).Render(Pose.Default); // warm up
foreach (var look in looks)
{
    var clock = Stopwatch.StartNew();
    var stage = new Stage(Build(look), 256);
    double bake = clock.Elapsed.TotalMilliseconds;
    clock.Restart();
    var pixels = stage.Render(Pose.Default);
    double light = clock.Elapsed.TotalMilliseconds;
    File.WriteAllBytes(Path.Combine(output, $"{look.Name}-256.png"), PngFile.Encode(pixels, 256, 256));
    var turned = stage.Render(new(Vector3.Normalize(new(.6f, -.35f, .55f)), .34f, -.12f));
    File.WriteAllBytes(Path.Combine(output, $"{look.Name}-turn.png"), PngFile.Encode(turned, 256, 256));
    foreach (int size in new[] { 16, 24, 32, 48 })
        File.WriteAllBytes(Path.Combine(output, $"{look.Name}-{size}.png"), PngFile.Encode(new Stage(Build(look), size).Render(Pose.Default), size, size));
    bool same = stage.Render(Pose.Default).AsSpan().SequenceEqual(pixels);
    Console.WriteLine(FormattableString.Invariant($"{look.Name,-10} bake {bake,6:F1} ms  light {light,6:F1} ms  repeatable {same}"));
}
if (args.Length > 1 && args[1] == "vision")
{
    // Real pieces for the interface studies.
    var chip = Outline.Parse("M20 52 Q20 20 52 20 H204 Q236 20 236 52 V204 Q236 236 204 236 H52 Q20 236 20 204 Z");
    var warm = new Pose(Vector3.Normalize(new(-.55f, -.6f, .55f)), -.2f, .07f);
    foreach (var look in looks)
    {
        var tile = new Stage([new(chip, look.Matter, Stage.Linear(look.Top), Stage.Linear(look.Bottom), 0, 11, 12)], 144);
        File.WriteAllBytes(Path.Combine(output, $"chip-{look.Name}.png"), PngFile.Encode(tile.Render(warm with { Yaw = 0, Pitch = 0 }, .4f), 144, 144));
        File.WriteAllBytes(Path.Combine(output, $"shelf-{look.Name}.png"), PngFile.Encode(new Stage(Build(look), 160).Render(Pose.Default), 160, 160));
    }
    foreach (var name in new[] { "leather", "steel" })
        File.WriteAllBytes(Path.Combine(output, $"hero-{name}.png"), PngFile.Encode(new Stage(Build(looks.First(l => l.Name == name)), 720).Render(warm, 0), 720, 720));
}
