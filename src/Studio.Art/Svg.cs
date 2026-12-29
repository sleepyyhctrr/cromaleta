using System.Globalization;
using System.IO;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Xml;
using System.Xml.Linq;

namespace Studio.Art;

// An allow-list of literal drawing operations. No browser, resource loader or XAML parser.
public static partial class SafeImage
{
    static InvalidDataException BadSvg() => new("SVG · static shapes, local gradients and 2D transforms only");
    static double Number(string s) => double.TryParse(s, NumberStyles.AllowDecimalPoint | NumberStyles.AllowLeadingSign,
        CultureInfo.InvariantCulture, out double n) && Math.Abs(n) <= 8192 ? n : throw BadSvg();
    static double[] Numbers(string text) => text.Split([' ', ',', '\r', '\n', '\t'], StringSplitOptions.RemoveEmptyEntries).Select(Number).ToArray();
    static double Unit(string text)
    {
        double n = text.EndsWith('%') ? Number(text[..^1]) / 100 : Number(text);
        return n is >= 0 and <= 1 ? n : throw BadSvg();
    }
    static Color Literal(string s)
    {
        if (s == "white") return Colors.White;
        if (s is "black" or "currentColor") return Colors.Black;
        if (s.Length == 4 && s.StartsWith('#')) s = "#" + string.Concat(s.Skip(1).Select(c => new string(c, 2)));
        return ColorsEx.Parse(s);
    }

    [GeneratedRegex(@"^(?:[a-zA-Z_][a-zA-Z_0-9.-]{0,63})\z", RegexOptions.NonBacktracking)]
    private static partial Regex LocalId();
    [GeneratedRegex(@"\G[\s,]*(translate|scale|rotate|matrix|skewX|skewY)\s*\(([-+0-9.,\s]+)\)")]
    private static partial Regex Operation();
    static Matrix LocalTransform(string text)
    {
        if (text.Length > 512) throw BadSvg();
        Matrix total = Matrix.Identity;
        int offset = 0, count = 0;
        text = text.Trim();
        while (offset < text.Length)
        {
            var match = Operation().Match(text, offset);
            if (!match.Success || ++count > 12) throw BadSvg();
            offset += match.Length;
            var v = Numbers(match.Groups[2].Value);
            Matrix part = Matrix.Identity;
            switch (match.Groups[1].Value)
            {
                case "translate" when v.Length is 1 or 2: part.Translate(v[0], v.Length == 1 ? 0 : v[1]); break;
                case "scale" when v.Length is 1 or 2: part.Scale(v[0], v[^1]); break;
                case "rotate" when v.Length == 1: part.Rotate(v[0]); break;
                case "rotate" when v.Length == 3: part.RotateAt(v[0], v[1], v[2]); break;
                case "matrix" when v.Length == 6: part = new Matrix(v[0], v[1], v[2], v[3], v[4], v[5]); break;
                case "skewX" when v.Length == 1: part.Skew(v[0], 0); break;
                case "skewY" when v.Length == 1: part.Skew(0, v[0]); break;
                default: throw BadSvg();
            }
            total.Prepend(part);
            CheckMatrix(total);
        }
        return total;
    }
    static void CheckMatrix(Matrix m)
    {
        if (!m.HasInverse || Math.Abs(m.M11) > 128 || Math.Abs(m.M12) > 128 || Math.Abs(m.M21) > 128 ||
            Math.Abs(m.M22) > 128 || Math.Abs(m.OffsetX) > 16384 || Math.Abs(m.OffsetY) > 16384) throw BadSvg();
    }
    static Brush Gradient(XElement el)
    {
        bool absolute = el.Attribute("gradientUnits")?.Value switch
        {
            "userSpaceOnUse" => true, "objectBoundingBox" or null => false, _ => throw BadSvg()
        };
        double N(string name, string fallback)
        {
            string s = el.Attribute(name)?.Value ?? fallback;
            return absolute ? Number(s) : Unit(s);
        }
        GradientBrush brush;
        if (el.Name.LocalName == "linearGradient")
            brush = new LinearGradientBrush { StartPoint = new(N("x1", "0"), N("y1", "0")), EndPoint = new(N("x2", "1"), N("y2", "0")) };
        else
        {
            var center = new Point(N("cx", ".5"), N("cy", ".5"));
            double radius = N("r", ".5");
            if (radius <= 0) throw BadSvg();
            brush = new RadialGradientBrush { Center = center, GradientOrigin = center, RadiusX = radius, RadiusY = radius };
        }
        if (absolute) brush.MappingMode = BrushMappingMode.Absolute;
        if (el.Attribute("gradientTransform") is { } attr)
        {
            var transform = new MatrixTransform(LocalTransform(attr.Value));
            if (absolute) brush.Transform = transform;
            else brush.RelativeTransform = transform;
        }
        double last = 0;
        foreach (var stop in el.Elements())
        {
            if (stop.Name.LocalName != "stop" || brush.GradientStops.Count >= 32) throw BadSvg();
            var color = Literal(stop.Attribute("stop-color")?.Value ?? "#000");
            color = Color.FromArgb((byte)Math.Round(255 * Unit(stop.Attribute("stop-opacity")?.Value ?? "1")), color.R, color.G, color.B);
            last = Math.Max(last, Unit(stop.Attribute("offset")?.Value ?? "0"));
            brush.GradientStops.Add(new(color, last));
        }
        if (brush.GradientStops.Count < 2) throw BadSvg();
        brush.Freeze();
        return brush;
    }

    static BitmapSource Svg(Stream stream)
    {
        using var reader = XmlReader.Create(stream, new()
        {
            XmlResolver = null, DtdProcessing = DtdProcessing.Prohibit,
            MaxCharactersInDocument = 128_000, IgnoreComments = true
        });
        var doc = XDocument.Load(reader);
        var root = doc.Root!;
        if (root.Name.LocalName != "svg" || doc.Descendants().Take(201).Count() > 200 ||
            doc.DescendantNodes().Any(n => n is XProcessingInstruction || n is XText t && !string.IsNullOrWhiteSpace(t.Value))) throw BadSvg();
        Dictionary<string, Brush> gradients = new(StringComparer.Ordinal);
        HashSet<string> ids = new(StringComparer.Ordinal);
        foreach (var el in doc.Descendants())
        {
            string tag = el.Name.LocalName;
            if (el.Name.NamespaceName is not ("" or "http://www.w3.org/2000/svg") ||
                tag is not ("svg" or "g" or "path" or "rect" or "circle" or "line" or "ellipse" or "defs" or
                    "linearGradient" or "radialGradient" or "stop" or "polygon" or "polyline") ||
                el.Ancestors().Take(13).Count() > 12 || tag == "svg" && el != root) throw BadSvg();
            foreach (var attr in el.Attributes())
            {
                if (attr.IsNamespaceDeclaration && attr.Value == "http://www.w3.org/2000/svg") continue;
                if (attr.Name.NamespaceName != "" || attr.Name.LocalName is not ("viewBox" or "width" or "height" or "d" or "x" or "y" or
                    "x1" or "x2" or "y1" or "y2" or "cx" or "cy" or "r" or "rx" or "ry" or "fill" or "stroke" or "stroke-width" or
                    "stroke-linecap" or "stroke-linejoin" or "fill-rule" or "id" or "transform" or "points" or "gradientUnits" or
                    "gradientTransform" or "offset" or "stop-color" or "stop-opacity" or "opacity" or "fill-opacity" or "stroke-opacity"))
                    throw BadSvg();
                if (attr.Value.Contains("url(", StringComparison.OrdinalIgnoreCase) && !(attr.Name.LocalName is ("fill" or "stroke")
                    && attr.Value.StartsWith("url(#", StringComparison.Ordinal) && attr.Value.EndsWith(')') && LocalId().IsMatch(attr.Value[5..^1])))
                    throw BadSvg();
            }
            if (el.Attribute("id") is { } id && (!LocalId().IsMatch(id.Value) || !ids.Add(id.Value))) throw BadSvg();
            if (tag is "linearGradient" or "radialGradient")
                gradients.Add(el.Attribute("id")?.Value ?? throw BadSvg(), Gradient(el));
        }
        var box = Numbers(root.Attribute("viewBox")?.Value ?? $"0 0 {root.Attribute("width")?.Value ?? "256"} {root.Attribute("height")?.Value ?? "256"}");
        if (box.Length != 4 || box[2] < 1 || box[3] < 1) throw BadSvg();
        double k = 512 / Math.Max(box[2], box[3]);
        return Rasterize(dc =>
        {
            dc.PushTransform(new MatrixTransform(k, 0, 0, k, (512 - box[2] * k) / 2 - box[0] * k, (512 - box[3] * k) / 2 - box[1] * k));
            foreach (var el in root.Descendants())
            {
                if (el.AncestorsAndSelf().Any(x => x.Name.LocalName is "defs" or "radialGradient" or "linearGradient")) continue;
                double N(string name) => Number(el.Attribute(name)?.Value ?? "0");
                double Side(string name) => N(name) is >= 0 and var side ? side : throw BadSvg();
                string Inherit(string name, string def) => el.AncestorsAndSelf().Select(p => p.Attribute(name)?.Value).FirstOrDefault(s => s != null) ?? def;
                Brush? Paint(string name, string def)
                {
                    var value = Inherit(name, def);
                    if (value == "none") return null;
                    Brush paint = value.StartsWith("url(#", StringComparison.Ordinal)
                        ? gradients.TryGetValue(value[5..^1], out var brush) ? brush : throw BadSvg()
                        : new SolidColorBrush(Literal(value));
                    double opacity = Unit(Inherit(name + "-opacity", "1"));
                    if (opacity == 1) return paint;
                    paint = paint.Clone(); paint.Opacity = opacity;
                    return paint;
                }
                Geometry? geo = el.Name.LocalName switch
                {
                    "path" => PathGeometry(el.Attribute("d")?.Value ?? ""),
                    "polygon" or "polyline" => PathGeometry("M" + el.Attribute("points")?.Value + (el.Name.LocalName == "polygon" ? "Z" : "")),
                    "rect" => new RectangleGeometry(new Rect(N("x"), N("y"), Side("width"), Side("height")), N("rx"), N("ry")),
                    "circle" => new EllipseGeometry(new Point(N("cx"), N("cy")), N("r"), N("r")),
                    "ellipse" => new EllipseGeometry(new Point(N("cx"), N("cy")), N("rx"), N("ry")),
                    "line" => new LineGeometry(new Point(N("x1"), N("y1")), new Point(N("x2"), N("y2"))),
                    _ => null
                };
                if (geo == null) continue;
                Matrix matrix = Matrix.Identity;
                double alpha = 1;
                foreach (var p in el.AncestorsAndSelf())
                {
                    if (p.Attribute("opacity") is { } opacity) alpha *= Unit(opacity.Value);
                    if (p.Attribute("transform") is not { } transform) continue;
                    matrix.Append(LocalTransform(transform.Value));
                    CheckMatrix(matrix);
                }
                var bounds = Rect.Transform(geo.Bounds, matrix);
                if (bounds.Width * k > 65536 || bounds.Height * k > 65536 || Math.Abs(bounds.X) > 32768 || Math.Abs(bounds.Y) > 32768) throw BadSvg();
                var stroke = Paint("stroke", "none");
                double width = Number(Inherit("stroke-width", "1"));
                if (width is < 0 or > 256) throw BadSvg();
                dc.PushTransform(new MatrixTransform(matrix));
                dc.PushOpacity(alpha);
                dc.DrawGeometry(Paint("fill", "#000000"), stroke == null ? null : new Pen(stroke, width)
                { StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round, LineJoin = PenLineJoin.Round }, geo);
                dc.Pop(); dc.Pop();
            }
            dc.Pop();
        }, 512);
    }
}
