using System.Buffers;
using System.Numerics;

namespace Studio.Lumen;

/// <summary>One solid piece. Pieces are listed from back to front.</summary>
/// <param name="Z">Height of its base above the back piece, in design units.</param>
public sealed record Piece(Outline? Outline, Matter Matter, Vector3 Top, Vector3 Bottom, float Z, float Bevel, float Thickness)
{
    /// <summary>Direction of the colour ramp in degrees, 90 being downwards.</summary>
    public float Angle { get; init; } = 90;
    /// <summary>Takes both shape and colour from a drawing instead of an outline.</summary>
    public Sheet? Sheet { get; init; }
    /// <summary>Artwork inlaid in the surface, slightly raised.</summary>
    public Sheet? Inlay { get; init; }
}

/// <summary>Where the light is and how the piece is turned towards the viewer.</summary>
public readonly record struct Pose(Vector3 Light, float Yaw = 0, float Pitch = 0)
{
    public static Pose Default => new(Vector3.Normalize(new(-.46f, -.66f, .6f)));
}

/// <summary>Surfaces measured once in object space. Moving the light or the piece only repeats the lighting.</summary>
public sealed class Stage
{
    private sealed class Baked
    {
        internal required Piece Piece;
        internal required Field Field;
        internal required int N;
        internal required Vector3[] Normal, Albedo;
        internal required Vector3[]? Glow;
        internal required Vector4[] Traits; // height, roughness, metal, occlusion
    }

    private readonly Baked[] layers;
    public int Size { get; }
    private readonly int scale;
    private readonly float small;

    private static float Decode(float c) => c <= .04045f ? c / 12.92f : MathF.Pow((MathF.Min(c, 1) + .055f) / 1.055f, 2.4f);
    public static Vector3 Linear(byte r, byte g, byte b) => new(Decode(r / 255f), Decode(g / 255f), Decode(b / 255f));
    public static Vector3 Linear(string hex) => Linear(Convert.ToByte(hex[1..3], 16), Convert.ToByte(hex[3..5], 16), Convert.ToByte(hex[5..7], 16));

    public Stage(IReadOnlyList<Piece> pieces, int size, CancellationToken cancel = default)
    {
        if (size is < 8 or > 1024) throw new ArgumentOutOfRangeException(nameof(size));
        if (pieces.Count is 0 or > 16) throw new ArgumentException("Piece count", nameof(pieces));
        Size = size;
        scale = size <= 48 ? 4 : size <= 128 ? 3 : size <= 512 ? 2 : 1;
        // Small icons lose their grain first, and gain a wider bevel so that the edge still covers a whole pixel.
        float detail = Noise.Step(30, 110, size);
        small = 1 - detail;
        float pixel = 256f / size;
        // Icon sizes are measured finer than they are shown. A large picture needs about one sample for each pixel,
        // and every extra one costs 40 bytes in each layer.
        int n = size <= 256 ? Math.Max(160, (int)(size * scale * Field.Span / 256)) : Math.Min(912, (int)(size * 1.5f * Field.Span / 256));
        layers = [.. pieces.Select(p => { cancel.ThrowIfCancellationRequested(); return Bake(p, n, detail, pixel); })];
    }

    private static Baked Bake(Piece piece, int n, float detail, float pixel)
    {
        var field = piece.Sheet != null ? new Field(piece.Sheet) : new Field(piece.Outline ?? throw new ArgumentException("A piece needs a shape"), Math.Min(n, 640));
        float bevel = MathF.Max(piece.Bevel, pixel * 1.15f), rise = piece.Bevel * .8f + (bevel - piece.Bevel) * .4f;
        float crown = piece.Matter is Matter.Steel ? .13f : piece.Matter is Matter.Glass or Matter.Porcelain ? .1f : .07f;
        var albedo = new Vector3[n * n]; var glow = piece.Matter == Matter.Magma ? new Vector3[n * n] : null; var traits = new Vector4[n * n]; var normal = new Vector3[n * n];
        float step = Field.Span / (n - 1);
        float radians = piece.Angle * MathF.PI / 180;
        var axis = new Vector2(MathF.Cos(radians), MathF.Sin(radians));
        Parallel.For(0, n, y =>
        {
            float py = Field.Min + y * step;
            for (int x = 0; x < n; x++)
            {
                float px = Field.Min + x * step;
                int i = y * n + x;
                float d = field.At(px, py);
                if (d < -3 * MathF.Max(step, pixel)) continue;
                float t = Math.Clamp(.5f + (Vector2.Dot(new Vector2(px - 128, py - 140), axis)) / 190, 0, 1);
                var s = Matters.At(piece.Matter, px, py, d, field.AlongAt(px, py), Matters.Mix(piece.Top, piece.Bottom, t), detail);
                if ((piece.Sheet ?? piece.Inlay)?.At(px, py) is { W: > .004f } ink)
                {
                    var tint = new Vector3(Decode(ink.X / ink.W), Decode(ink.Y / ink.W), Decode(ink.Z / ink.W));
                    // Faint veils in the 1.x artwork are painted light. The real light replaces them.
                    float k = piece.Sheet != null ? 1 : ink.W * (piece.Matter == Matter.Magma ? Noise.Step(.5f, .85f, ink.W) : .5f + .5f * Noise.Step(.2f, .55f, ink.W));
                    s.Albedo = Matters.Mix(s.Albedo, tint, k); s.Glow *= 1 - k;
                    s.Metal *= 1 - k; s.Rough += (.4f - s.Rough) * k * (piece.Sheet != null ? 0 : 1);
                    s.Height = s.Height * (1 - k) + (piece.Sheet != null ? 0 : 1.5f * k);
                    s.Occlusion += (1 - s.Occlusion) * k;
                }
                float e = Math.Clamp(1 - d / bevel, 0, 1);
                float round = MathF.Sqrt(MathF.Max(0, 1 - e * e));
                float height = rise * round + s.Height * MathF.Min(1, MathF.Max(0, d) / (bevel * .8f) + .15f);
                albedo[i] = s.Albedo; if (glow != null) glow[i] = s.Glow;
                traits[i] = new(height, s.Rough, s.Metal, s.Occlusion);
            }
        });
        Parallel.For(1, n - 1, y =>
        {
            for (int x = 1; x < n - 1; x++)
            {
                int i = y * n + x;
                float dx = (traits[i + 1].X - traits[i - 1].X) / (2 * step), dy = (traits[i + n].X - traits[i - n].X) / (2 * step);
                // A very slight crown, so that a flat face still gathers a sweep of light.
                float cx = (Field.Min + x * step - 128) / 128, cy = (Field.Min + y * step - 140) / 128;
                normal[i] = Vector3.Normalize(new(-dx + cx * crown, -dy + cy * crown, 1));
            }
        });
        return new() { Piece = piece, Field = field, N = n, Normal = normal, Albedo = albedo, Glow = glow, Traits = traits };
    }

    /// <summary>A darker last pixel keeps the silhouette apart from a background of a similar tone.</summary>
    private float Rim(float d) => 1 - .34f * small * MathF.Exp(-MathF.Max(0, d) * Size / 256f * 1.1f);

    /// <summary>A photographer's set: a large window that follows the light, a tall strip on the opposite side and a warm floor.</summary>
    private readonly struct Lights
    {
        private readonly Vector3 light, side, up, pane, px, py, strip, across;
        internal Lights(Vector3 light)
        {
            this.light = light;
            side = Vector3.Normalize(Vector3.Cross(new(0, 1, 0), light));
            up = Vector3.Cross(light, side);
            // A second, larger pane close to the viewer. Its edge is what sweeps across a flat polished face.
            pane = Vector3.Normalize(new(light.X * .62f, light.Y * .62f, 1));
            px = Vector3.Normalize(Vector3.Cross(new(.42f, 1, 0), pane)); py = Vector3.Cross(pane, px);
            strip = Vector3.Normalize(new(-light.X * 1.5f + .25f, .12f, .34f));
            across = Vector3.Normalize(Vector3.Cross(strip, new(0, 1, 0)));
        }

        internal Vector3 Seen(Vector3 r, float rough)
        {
            float sky = .5f - .5f * r.Y;
            var c = Matters.Mix(new(.2f, .17f, .15f), new(.5f, .55f, .64f), Noise.Step(.25f - rough * .3f, .75f + rough * .3f, sky));
            c *= 1 - .45f * (1 - rough) * Noise.Step(.16f, 0, MathF.Abs(r.Y - .02f));
            float w = Vector3.Dot(r, light), blur = .035f + rough * .85f;
            if (w > 0)
            {
                float box = Noise.Step(.44f + blur, .44f - blur, MathF.Abs(Vector3.Dot(r, side) / w));
                if (box > 0) box *= Noise.Step(.31f + blur, .31f - blur, MathF.Abs(Vector3.Dot(r, up) / w));
                if (box > 0) c += new Vector3(1f, .975f, .93f) * (box * w * 4.4f / (1 + rough * 5.5f));
            }
            float pw = Vector3.Dot(r, pane);
            if (pw > 0)
            {
                float v = Vector3.Dot(r, py) / pw, soft = .012f + rough * .55f;
                float shape = Noise.Step(.3f + soft, .3f - soft, MathF.Abs(v));
                if (shape > 0) shape *= Noise.Step(.62f + soft, .62f - soft, MathF.Abs(Vector3.Dot(r, px) / pw));
                if (shape > 0)
                {
                    float bar = 1 - (1 - Noise.Step(0, .2f, rough)) * Noise.Step(.022f, .012f, MathF.Abs(v - .1f));
                    c += new Vector3(.96f, .98f, 1f) * (shape * bar * 1.15f / (1 + rough * 2.2f));
                }
            }
            float sw = Vector3.Dot(r, strip);
            if (sw > 0)
            {
                float u = MathF.Abs(Vector3.Dot(r, across) / sw);
                c += new Vector3(.7f, .84f, 1f) * (Noise.Step(.13f + blur, .13f - blur, u) * sw * 1.9f / (1 + rough * 5));
            }
            return c;
        }
    }

    private static Vector3 Bilinear(Vector3[] map, int n, float fx, float fy)
    {
        int x = Math.Clamp((int)fx, 0, n - 2), y = Math.Clamp((int)fy, 0, n - 2);
        fx -= x; fy -= y; int i = y * n + x;
        return Vector3.Lerp(Vector3.Lerp(map[i], map[i + 1], fx), Vector3.Lerp(map[i + n], map[i + n + 1], fx), fy);
    }

    /// <summary>Lights the pieces. Returns straight-alpha BGRA rows, identical for the screen and for the exported icon.</summary>
    public byte[] Render(Pose pose, float shadow = .5f, bool draft = false)
    {
        // A moving piece needs its next frame more than its smoothest edge.
        int scale = draft ? 1 : this.scale;
        int r = Size * scale;
        float unit = 256f / r;
        var turn = Matrix4x4.CreateRotationX(pose.Pitch) * Matrix4x4.CreateRotationY(pose.Yaw);
        Matrix4x4.Invert(turn, out var back);
        const float Distance = 980;
        var centre = new Vector3(128, 136, 0);
        var eye = Vector3.TransformNormal(new(0, 0, Distance), back);
        var light = Vector3.Normalize(pose.Light);
        var objectLight = Vector3.TransformNormal(light, back);
        var studio = new Lights(light);
        // The lamp is near: the side of the piece next to it is brighter and warmer than the far one.
        var toLamp = new Vector2(objectLight.X, objectLight.Y) * (.62f - .3f * small);
        // Frames of a moving piece follow each other quickly, so they share their buffers.
        Vector4[] Buffer() => draft ? ArrayPool<Vector4>.Shared.Rent(r * r) : new Vector4[r * r];
        var image = Buffer();
        if (draft) Array.Clear(image, 0, r * r);
        Vector4[]? behind = null;
        // Contact shadow on whatever the desktop shows behind the icon.
        if (Size > 24 && shadow > 0)
            Parallel.For(0, r, y =>
            {
                float py = (y + .5f) * unit;
                for (int x = 0; x < r; x++)
                {
                    float px = (x + .5f) * unit, dx = (px - 128 + light.X * 9) / 119, dy = (py - 226) / 17;
                    float q = dx * dx + dy * dy;
                    if (q < 1) image[y * r + x] = new(0, 0, 0, shadow * .85f * MathF.Pow(1 - q, 1.6f));
                }
            });
        for (int l = 0; l < layers.Length; l++)
        {
            var layer = layers[l];
            var piece = layer.Piece;
            Baked? above = l + 1 < layers.Length ? layers[l + 1] : null, higher = l + 2 < layers.Length ? layers[l + 2] : null;
            bool glass = piece.Matter == Matter.Glass;
            var under = image;
            if (glass) { under = behind ??= Buffer(); Array.Copy(image, under, r * r); }
            float mapScale = (layer.N - 1) / Field.Span;
            Parallel.For(0, r, y =>
            {
                for (int x = 0; x < r; x++)
                {
                    var ray = Vector3.TransformNormal(new Vector3((x + .5f) * unit, (y + .5f) * unit, 0) - centre, back) - eye;
                    float t = (piece.Z - eye.Z) / ray.Z;
                    var o = eye + ray * t;
                    float ox = o.X + 128, oy = o.Y + 136;
                    float d = layer.Field.At(ox, oy);
                    float cover = Math.Clamp(d / unit + .5f, 0, 1);
                    if (cover <= 0) continue;
                    if (piece.Sheet != null && (cover *= piece.Sheet.FadeNear(ox, oy)) <= 0) continue;
                    if (Hidden(l, eye, ray, unit)) continue;
                    float mx = (ox - Field.Min) * mapScale, my = (oy - Field.Min) * mapScale;
                    int nearest = Math.Clamp((int)(my + .5f), 0, layer.N - 1) * layer.N + Math.Clamp((int)(mx + .5f), 0, layer.N - 1);
                    var traits = layer.Traits[nearest];
                    var normal = Bilinear(layer.Normal, layer.N, mx, my);
                    if (normal.Z < .01f) normal = Vector3.UnitZ;
                    normal = Vector3.Normalize(normal);
                    var view = Vector3.Normalize(-ray);
                    var albedo = Bilinear(layer.Albedo, layer.N, mx, my);

                    // The pieces in front cast a soft shadow through their distance fields, and close the gap beneath them.
                    float lit = 1, open = traits.W;
                    void Block(Baked? other)
                    {
                        if (other == null) return;
                        float gap = MathF.Max(1.5f, other.Piece.Z - piece.Z + other.Piece.Thickness * .5f);
                        float s = other.Field.At(ox + objectLight.X / objectLight.Z * gap, oy + objectLight.Y / objectLight.Z * gap);
                        float soft = 2.2f + gap * .55f, pass = other.Piece.Matter == Matter.Glass ? .62f : 0;
                        if (other.Piece.Sheet is { } faint) pass = 1 - (1 - pass) * faint.FadeNear(ox, oy);
                        lit *= 1 - (1 - pass) * Noise.Step(-soft, soft, s);
                        open *= 1 - (1 - pass) * .55f * Noise.Step(-gap * 1.6f, gap * .4f, other.Field.At(ox, oy));
                    }
                    Block(above); Block(higher);

                    // At icon sizes a reflection covers whole pixels and washes the colour out.
                    float gloss = 1 - .72f * small;
                    float nl = Vector3.Dot(normal, objectLight), nv = MathF.Max(.05f, Vector3.Dot(normal, view));
                    float rough = traits.Y, metal = traits.Z;
                    float coat = piece.Matter switch { Matter.Porcelain => .13f, Matter.Glass => .12f, Matter.Wax => .06f, _ => .045f };
                    // Glossy black must stay black: over dark inks the coat only shows at the edges.
                    coat *= .3f + .7f * Noise.Step(.01f, .2f, Vector3.Dot(albedo, new(.21f, .72f, .07f)));
                    var f0 = Vector3.Lerp(new Vector3(coat), albedo, metal);
                    float grazing = MathF.Pow(1 - nv, 5);
                    var fresnel = f0 + (Vector3.Max(new Vector3(1 - rough), f0) - f0) * grazing;
                    var worldNormal = Vector3.TransformNormal(normal, turn);

                    Vector3 mirror;
                    if (piece.Matter == Matter.Steel)
                    {
                        // Brushing runs along x, so the highlight is smeared across y.
                        mirror = Vector3.Zero;
                        for (int k = -4; k <= 4; k++)
                        {
                            var bent = Vector3.Normalize(normal + new Vector3(0, k * .085f, 0));
                            var m = Vector3.TransformNormal(Vector3.Reflect(-view, bent), turn);
                            mirror += studio.Seen(m, rough) * (5 - Math.Abs(k));
                        }
                        mirror /= 25;
                    }
                    else mirror = studio.Seen(Vector3.TransformNormal(Vector3.Reflect(-view, normal), turn), rough);

                    float wrap = piece.Matter == Matter.Wax ? .5f : 0;
                    float near = Math.Clamp(1 + Vector2.Dot(new Vector2(ox - 128, oy - 136) / 118, toLamp), .42f, 1.62f);
                    float direct = MathF.Max(0, (nl + wrap) / (1 + wrap)) * (wrap > 0 ? .35f + .65f * lit : lit) * near;
                    mirror *= .55f + .45f * near;
                    var ambient = Matters.Mix(new(.3f, .26f, .23f), new(.52f, .55f, .61f), .5f - .5f * worldNormal.Y) * open;
                    var colour = albedo * (1 - metal) * (ambient + Vector3.Lerp(new(.98f, .97f, .95f), new(1.12f, .97f, .8f), (near - .42f) / 1.2f) * (direct * .97f));
                    colour += mirror * fresnel * (open * (.4f + .6f * lit) * (metal > .5f ? 1 - .2f * small : gloss));

                    if (piece.Matter == Matter.Wax)
                    {
                        // Light enters near the rim and comes out coloured. The far side from the lamp glows most.
                        float thin = MathF.Exp(-d / 21f), away = .55f - .45f * nl;
                        colour += albedo * albedo * new Vector3(1.35f, 1.05f, .9f) * (thin * away * 1.05f + .05f);
                    }
                    if (glass)
                    {
                        // Refraction bends what is already painted behind, a little more for blue than for red.
                        float thick = piece.Thickness;
                        var rim = Vector2.Zero;
                        var bend = Vector3.TransformNormal(normal, turn);
                        rim = new Vector2(-bend.X, -bend.Y) * (thick * 3.1f / unit);
                        Vector4 Behind(float strength)
                        {
                            float sx = Math.Clamp(x + rim.X * strength, 0, r - 2), sy = Math.Clamp(y + rim.Y * strength, 0, r - 2);
                            int ix = (int)sx, iy = (int)sy; sx -= ix; sy -= iy; int k = iy * r + ix;
                            return Vector4.Lerp(Vector4.Lerp(under[k], under[k + 1], sx), Vector4.Lerp(under[k + r], under[k + r + 1], sx), sy);
                        }
                        Vector4 red = Behind(.9f), green = Behind(1), blue = Behind(1.13f);
                        var seen = new Vector3(red.X, green.Y, blue.Z);
                        float edge = MathF.Exp(-d / 6.5f);
                        float path = .34f + 1.5f * edge;
                        var absorb = new Vector3(MathF.Pow(MathF.Max(albedo.X, .02f), path), MathF.Pow(MathF.Max(albedo.Y, .02f), path), MathF.Pow(MathF.Max(albedo.Z, .02f), path));
                        // Light focused by the slab gathers on the side opposite to the lamp.
                        float focus = MathF.Max(0, -Vector2.Dot(new(normal.X, normal.Y), new(objectLight.X, objectLight.Y)));
                        // At a few pixels the depth reads as dirt, so a small slab is paler and scatters more of its own colour.
                        colour = seen * Vector3.Lerp(absorb, Vector3.One, small * .22f) * 1.1f + albedo * (.045f + .34f * small + 2.3f * focus * edge + .4f * focus);
                        // The cut edge: a dark line where light escapes, and a bright one just inside it.
                        colour *= 1 - .42f * MathF.Exp(-(d - 5.2f) * (d - 5.2f) / 2.6f);
                        colour += (albedo * .55f + new Vector3(.3f)) * (.5f * MathF.Exp(-(d - 1.6f) * (d - 1.6f) / 1.1f) * open);
                        colour += mirror * (fresnel * 1.15f + new Vector3(.028f)) * gloss;
                        colour *= Rim(d);
                        float alpha = MathF.Max(green.W, .62f + .38f * MathF.Max(edge, MathF.Min(1, fresnel.Y * 3)));
                        Blend(ref image[y * r + x], colour, cover * alpha, cover);
                        continue;
                    }
                    colour *= Rim(d);
                    if (layer.Glow != null) colour += Bilinear(layer.Glow, layer.N, mx, my);
                    // Hot rock lights what touches it: the contents above its lip and the foot of the marks.
                    if (above != null && above.Piece.Matter == Matter.Magma && piece.Matter != Matter.Magma)
                        colour += albedo * Matters.Ember(above.Piece.Top) * (.95f * MathF.Exp(MathF.Min(0, above.Field.At(ox, oy)) / 11));
                    if (l > 0 && piece.Matter != Matter.Magma && layers[l - 1].Piece.Matter == Matter.Magma && piece.Z > layers[l - 1].Piece.Z)
                        colour += (albedo * .7f + new Vector3(.06f)) * Matters.Ember(layers[l - 1].Piece.Top) * (.9f * MathF.Exp(-d / 3.2f) * (1.1f - normal.Z * .6f));
                    Blend(ref image[y * r + x], colour, cover, cover);
                }
            });
        }
        var output = Develop(image, r, scale);
        if (draft)
        {
            ArrayPool<Vector4>.Shared.Return(image);
            if (behind != null) ArrayPool<Vector4>.Shared.Return(behind);
        }
        return output;
    }

    /// <summary>Whether a piece in front paints over this point completely. Glass shows what is behind it, so nothing below it is hidden.</summary>
    private bool Hidden(int layer, Vector3 eye, Vector3 ray, float unit)
    {
        for (int l = layer + 1; l < layers.Length; l++)
        {
            var piece = layers[l].Piece;
            if (piece.Matter == Matter.Glass) return false;
            var o = eye + ray * ((piece.Z - eye.Z) / ray.Z);
            float x = o.X + 128, y = o.Y + 136;
            if (layers[l].Field.At(x, y) / unit + .5f >= 1 && (piece.Sheet == null || piece.Sheet.FadeNear(x, y) >= 1)) return true;
        }
        return false;
    }

    private static void Blend(ref Vector4 at, Vector3 colour, float alpha, float cover)
    {
        // Premultiplied. A glass pixel replaces what it covers, because it has already drawn it refracted.
        at = new Vector4(colour * alpha, alpha) + at * (1 - cover);
    }

    private byte[] Develop(Vector4[] image, int r, int scale)
    {
        var output = new byte[Size * Size * 4];
        // A little extra punch keeps tiny icons readable next to flat system icons.
        float punch = Size <= 24 ? 1.14f : Size <= 48 ? 1.07f : 1;
        Parallel.For(0, Size, y =>
        {
            for (int x = 0; x < Size; x++)
            {
                var sum = Vector4.Zero;
                for (int j = 0; j < scale; j++)
                    for (int i = 0; i < scale; i++)
                    {
                        var p = image[(y * scale + j) * r + x * scale + i];
                        if (p.W <= 0) continue;
                        // Tone before averaging, so that a bright glint cannot leave a jagged edge.
                        sum += new Vector4(Tone(new Vector3(p.X, p.Y, p.Z) / p.W) * p.W, p.W);
                    }
                sum /= scale * scale;
                if (sum.W <= .002f) continue;
                float grey = sum.X * .2126f + sum.Y * .7152f + sum.Z * .0722f;
                sum = new(new Vector3(grey) + (new Vector3(sum.X, sum.Y, sum.Z) - new Vector3(grey)) * (1 + .1f * small), sum.W);
                int o = (y * Size + x) * 4;
                byte Encode(float v)
                {
                    v = Math.Clamp(v / sum.W, 0, 1);
                    v = v <= .0031308f ? v * 12.92f : 1.055f * MathF.Pow(v, 1 / 2.4f) - .055f;
                    v = Math.Clamp((v - .5f) * punch + .5f, 0, 1);
                    return (byte)(v * 255 + .5f);
                }
                output[o] = Encode(sum.Z); output[o + 1] = Encode(sum.Y); output[o + 2] = Encode(sum.X);
                output[o + 3] = (byte)(Math.Clamp(sum.W, 0, 1) * 255 + .5f);
            }
        });
        return output;
    }

    /// <summary>Keeps the chosen colours as they are and rolls off only what is brighter than the paper.</summary>
    private static Vector3 Tone(Vector3 c)
    {
        static float F(float v) => v <= .7f ? v : .7f + .3f * (1 - MathF.Exp(-(v - .7f) / .3f));
        float peak = MathF.Max(c.X, MathF.Max(c.Y, c.Z));
        if (peak > 1) c = Vector3.Lerp(c, new Vector3(peak), MathF.Min(.55f, (peak - 1) * .16f)); // hot light turns pale, never neon
        return new(F(c.X), F(c.Y), F(c.Z));
    }
}
