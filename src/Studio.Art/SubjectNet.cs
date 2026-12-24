using System.IO;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Runtime.Intrinsics;

namespace Studio.Art;

/// <summary>Runs the small network that finds the subject of a photo (U²-Net-p). It is made of convolutions, halvings, enlargements
/// and additions, so it needs nothing from outside. tools/subject/convert.py writes the file that it reads.</summary>
internal static class SubjectNet
{
    internal const int Side = 320;
    // Around each channel there are zeros, as wide as the farthest point that a convolution looks at.
    private const int Pad = 8;

    private readonly record struct Map(float[] Data, int Channels, int Side)
    {
        internal int Row => Side + 2 * Pad;
        internal int Plane => Row * Row;
        internal int At(int channel) => channel * Plane + Pad * Row + Pad;
    }

    /// <summary>From three channels of 320 × 320 to how much each point belongs to the subject, from 0 to 1.</summary>
    internal static float[] Run(float[] input)
    {
        var file = File();
        // The convolutions read without looking at the limits, so a file that is not the one of convert.py stops here.
        if (!file.AsSpan(0, 4).SequenceEqual("CMN1"u8)) throw new InvalidDataException("Subject.net");
        int at = 4;
        int Byte() => file[at++];
        int Short() { int v = BitConverter.ToUInt16(file, at); at += 2; return v; }
        float[] Floats(int count)
        {
            var halves = MemoryMarshal.Cast<byte, Half>(file.AsSpan(at, count * 2));
            var made = new float[count];
            for (int i = 0; i < count; i++) made[i] = (float)halves[i];
            at += count * 2;
            return made;
        }

        int steps = Short();
        var maps = new Map[Short()];
        var free = new Dictionary<int, Stack<float[]>>();
        var parallel = new ParallelOptions { MaxDegreeOfParallelism = Math.Max(1, Environment.ProcessorCount * 3 / 4) };
        Map New(int channels, int side)
        {
            var map = new Map([], channels, side);
            int length = channels * map.Plane;
            // The zeros around are never written, so another one of the same shape can use it.
            return map with { Data = free.TryGetValue(length, out var spare) && spare.TryPop(out var old) ? old : new float[length] };
        }

        maps[0] = New(3, Side);
        for (int c = 0; c < 3; c++)
            for (int y = 0; y < Side; y++)
                input.AsSpan((c * Side + y) * Side, Side).CopyTo(maps[0].Data.AsSpan(maps[0].At(c) + y * maps[0].Row));

        int final = 0;
        for (int step = 0; step < steps; step++)
        {
            int kind = Byte(), to = Short(), channels = Short(), side = Short();
            var from = new Map[Byte()];
            for (int i = 0; i < from.Length; i++) from[i] = maps[Short()];
            var done = new int[Byte()];
            for (int i = 0; i < done.Length; i++) done[i] = Short();
            var made = maps[to] = New(channels, side);
            switch (kind)
            {
                case 0:
                    int size = Byte(), far = Byte();
                    bool rectify = Byte() == 1;
                    var bias = Floats(channels);
                    var inputs = from.SelectMany(m => Enumerable.Range(0, m.Channels).Select(c => (m.Data, At: m.At(c)))).ToArray();
                    var weights = Floats(channels * inputs.Length * size * size);
                    Parallel.For(0, channels, parallel, c => Convolve(inputs, made, c, weights.AsSpan(c * inputs.Length * size * size, inputs.Length * size * size), bias[c], size, far, rectify));
                    break;
                case 1: Parallel.For(0, channels, parallel, c => Halve(from[0], made, c)); break;
                case 2: Parallel.For(0, channels, parallel, c => Enlarge(from[0], made, c)); break;
                default: for (int i = 0; i < made.Data.Length; i++) made.Data[i] = from[0].Data[i] + from[1].Data[i]; break;
            }
            foreach (int id in done)
            {
                int length = maps[id].Data.Length;
                if (!free.TryGetValue(length, out var spare)) free[length] = spare = new();
                spare.Push(maps[id].Data);
                maps[id] = default;
            }
            final = to;
        }

        var last = maps[final];
        var seen = new float[Side * Side];
        for (int y = 0; y < Side; y++)
            for (int x = 0; x < Side; x++)
                seen[y * Side + x] = 1 / (1 + MathF.Exp(-last.Data[last.At(0) + y * last.Row + x]));
        return seen;
    }

    private static byte[] File()
    {
        using var from = typeof(SubjectNet).Assembly.GetManifestResourceStream("Subject.net")!;
        var bytes = new byte[from.Length];
        from.ReadExactly(bytes);
        return bytes;
    }

    private static void Convolve((float[] Data, int At)[] inputs, Map made, int channel, ReadOnlySpan<float> weights, float bias, int size, int far, bool rectify)
    {
        int side = made.Side, row = made.Row, taps = size * size;
        Span<int> look = stackalloc int[taps];
        for (int i = 0; i < taps; i++) look[i] = size == 1 ? 0 : (i / 3 - 1) * far * row + (i % 3 - 1) * far;
        ref float w = ref MemoryMarshal.GetReference(weights);
        for (int y = 0; y < side; y++)
        {
            var line = made.Data.AsSpan(made.At(channel) + y * row, side);
            int x = 0;
            for (; x + 32 <= side; x += 32)
            {
                Vector256<float> a = Vector256.Create(bias), b = a, c = a, d = a;
                for (int i = 0; i < inputs.Length; i++)
                {
                    ref float from = ref Unsafe.Add(ref MemoryMarshal.GetArrayDataReference(inputs[i].Data), inputs[i].At + y * row + x);
                    for (int t = 0; t < taps; t++)
                    {
                        var k = Vector256.Create(Unsafe.Add(ref w, i * taps + t));
                        ref float p = ref Unsafe.Add(ref from, look[t]);
                        a = Vector256.MultiplyAddEstimate(k, Vector256.LoadUnsafe(ref p), a);
                        b = Vector256.MultiplyAddEstimate(k, Vector256.LoadUnsafe(ref p, 8), b);
                        c = Vector256.MultiplyAddEstimate(k, Vector256.LoadUnsafe(ref p, 16), c);
                        d = Vector256.MultiplyAddEstimate(k, Vector256.LoadUnsafe(ref p, 24), d);
                    }
                }
                if (rectify) { a = Vector256.Max(a, default); b = Vector256.Max(b, default); c = Vector256.Max(c, default); d = Vector256.Max(d, default); }
                a.CopyTo(line[x..]); b.CopyTo(line[(x + 8)..]); c.CopyTo(line[(x + 16)..]); d.CopyTo(line[(x + 24)..]);
            }
            for (; x < side; x++)
            {
                float sum = bias;
                for (int i = 0; i < inputs.Length; i++)
                {
                    var (data, at) = inputs[i];
                    at += y * row + x;
                    for (int t = 0; t < taps; t++) sum += weights[i * taps + t] * data[at + look[t]];
                }
                line[x] = rectify ? Math.Max(sum, 0) : sum;
            }
        }
    }

    private static void Halve(Map from, Map made, int channel)
    {
        for (int y = 0; y < made.Side; y++)
            for (int x = 0; x < made.Side; x++)
            {
                int right = Math.Min(2 * x + 1, from.Side - 1), low = Math.Min(2 * y + 1, from.Side - 1), top = from.At(channel) + 2 * y * from.Row, under = from.At(channel) + low * from.Row;
                made.Data[made.At(channel) + y * made.Row + x] = Math.Max(Math.Max(from.Data[top + 2 * x], from.Data[top + right]), Math.Max(from.Data[under + 2 * x], from.Data[under + right]));
            }
    }

    private static void Enlarge(Map from, Map made, int channel)
    {
        float scale = (float)from.Side / made.Side;
        for (int y = 0; y < made.Side; y++)
        {
            float sy = Math.Clamp((y + .5f) * scale - .5f, 0, from.Side - 1);
            int y0 = (int)sy, y1 = Math.Min(y0 + 1, from.Side - 1), top = from.At(channel) + y0 * from.Row, low = from.At(channel) + y1 * from.Row;
            float fy = sy - y0;
            for (int x = 0; x < made.Side; x++)
            {
                float sx = Math.Clamp((x + .5f) * scale - .5f, 0, from.Side - 1);
                int x0 = (int)sx, x1 = Math.Min(x0 + 1, from.Side - 1);
                float fx = sx - x0;
                made.Data[made.At(channel) + y * made.Row + x] = (from.Data[top + x0] * (1 - fx) + from.Data[top + x1] * fx) * (1 - fy) + (from.Data[low + x0] * (1 - fx) + from.Data[low + x1] * fx) * fy;
            }
        }
    }
}
