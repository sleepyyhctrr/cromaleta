using SkiaSharp;
using System.Windows.Media;

namespace System.Windows
{
    public abstract class Freezable
    {
        public bool IsFrozen { get; private set; }
        public bool CanFreeze => true;
        public void Freeze() => IsFrozen = true;
        /// <summary>Itself when it is frozen already, or else a frozen copy.</summary>
        public Freezable GetAsFrozen() { if (IsFrozen) return this; var copy = (Freezable)Copy(); copy.Freeze(); return copy; }
        protected void Write() { if (IsFrozen) throw new InvalidOperationException("Frozen " + GetType().Name); }
        protected object Copy() { var copy = (Freezable)MemberwiseClone(); copy.IsFrozen = false; return copy; }
    }

    public readonly record struct Int32Rect(int X, int Y, int Width, int Height);

    public static class ValueExtensions
    {
        extension(Rect rect)
        {
            public static Rect Empty => new(double.PositiveInfinity, double.PositiveInfinity, double.NegativeInfinity, double.NegativeInfinity);
            public bool IsEmpty => rect.Width < 0;
            public static Rect Transform(Rect value, Matrix matrix) => value.IsEmpty ? value : value.TransformToAABB(matrix);
            public static Rect Inflate(Rect value, double width, double height)
            {
                if (value.IsEmpty) return value;
                double w = value.Width + 2 * width, h = value.Height + 2 * height;
                return w < 0 || h < 0 ? Rect.Empty : new(value.X - width, value.Y - height, w, h);
            }
        }
        extension(ref Rect rect)
        {
            public void Offset(double offsetX, double offsetY)
            {
                if (!rect.IsEmpty) rect = new(rect.X + offsetX, rect.Y + offsetY, rect.Width, rect.Height);
            }
        }
    }
    public enum FlowDirection { LeftToRight, RightToLeft }
    public readonly record struct FontWeight(int Value)
    {
        public static implicit operator Avalonia.Media.FontWeight(FontWeight w) => (Avalonia.Media.FontWeight)w.Value;
        public static implicit operator FontWeight(Avalonia.Media.FontWeight w) => new((int)w);
    }
    public static class FontWeights
    {
        public static FontWeight Light => new(300);
        public static FontWeight Normal => new(400);
        public static FontWeight Regular => new(400);
        // Windows has no medium face here and shows the semibold one.
        public static FontWeight Medium => new(600);
        public static FontWeight SemiBold => new(600);
        public static FontWeight Bold => new(700);
    }
    public enum FontStyle { Normal, Italic }
    public static class FontStyles { public static FontStyle Normal => FontStyle.Normal; public static FontStyle Italic => FontStyle.Italic; }
    public enum FontStretch { Normal }
    public static class FontStretches { public static FontStretch Normal => FontStretch.Normal; }
}

namespace System.Windows.Media
{
    // Row vectors, as in WPF: every method appends unless it says otherwise.
    public struct Matrix(double m11, double m12, double m21, double m22, double offsetX, double offsetY) : IEquatable<Matrix>
    {
        public double M11 = m11, M12 = m12, M21 = m21, M22 = m22, OffsetX = offsetX, OffsetY = offsetY;
        public static Matrix Identity => new(1, 0, 0, 1, 0, 0);
        public readonly double Determinant => M11 * M22 - M12 * M21;
        public readonly bool HasInverse => Math.Abs(Determinant) > 1e-300;
        public readonly bool IsIdentity => Equals(Identity);
        public static Matrix operator *(Matrix a, Matrix b) => new(
            a.M11 * b.M11 + a.M12 * b.M21, a.M11 * b.M12 + a.M12 * b.M22,
            a.M21 * b.M11 + a.M22 * b.M21, a.M21 * b.M12 + a.M22 * b.M22,
            a.OffsetX * b.M11 + a.OffsetY * b.M21 + b.OffsetX, a.OffsetX * b.M12 + a.OffsetY * b.M22 + b.OffsetY);
        public void Append(Matrix m) => this *= m;
        public void Prepend(Matrix m) => this = m * this;
        public void Translate(double x, double y) { OffsetX += x; OffsetY += y; }
        public void Scale(double x, double y) => Append(new(x, 0, 0, y, 0, 0));
        public void Skew(double x, double y) => Append(new(1, Math.Tan(y * Math.PI / 180), Math.Tan(x * Math.PI / 180), 1, 0, 0));
        public void Rotate(double angle) => RotateAt(angle, 0, 0);
        public void RotateAt(double angle, double x, double y)
        {
            var (sin, cos) = Math.SinCos(angle % 360 * Math.PI / 180);
            Append(new(cos, sin, -sin, cos, x * (1 - cos) + y * sin, y * (1 - cos) - x * sin));
        }
        public void Invert()
        {
            double d = Determinant;
            if (!HasInverse) throw new InvalidOperationException("Singular matrix");
            this = new(M22 / d, -M12 / d, -M21 / d, M11 / d, (M21 * OffsetY - OffsetX * M22) / d, (OffsetX * M12 - M11 * OffsetY) / d);
        }
        public readonly Point Transform(Point p) => new(p.X * M11 + p.Y * M21 + OffsetX, p.X * M12 + p.Y * M22 + OffsetY);
        public readonly Vector Transform(Vector p) => new(p.X * M11 + p.Y * M21, p.X * M12 + p.Y * M22);
        public readonly bool Equals(Matrix m) => M11 == m.M11 && M12 == m.M12 && M21 == m.M21 && M22 == m.M22 && OffsetX == m.OffsetX && OffsetY == m.OffsetY;
        public override readonly bool Equals(object? o) => o is Matrix m && Equals(m);
        public override readonly int GetHashCode() => HashCode.Combine(M11, M12, M21, M22, OffsetX, OffsetY);
        public static bool operator ==(Matrix a, Matrix b) => a.Equals(b);
        public static bool operator !=(Matrix a, Matrix b) => !a.Equals(b);
        public static implicit operator Avalonia.Matrix(Matrix m) => new(m.M11, m.M12, m.M21, m.M22, m.OffsetX, m.OffsetY);
        public static implicit operator Matrix(Avalonia.Matrix m) => new(m.M11, m.M12, m.M21, m.M22, m.M31, m.M32);
        internal readonly SKMatrix Skia => new((float)M11, (float)M21, (float)OffsetX, (float)M12, (float)M22, (float)OffsetY, 0, 0, 1);
    }

    public abstract class GeneralTransform : Freezable
    {
        public abstract bool TryTransform(Point inPoint, out Point result);
        public Point Transform(Point point) => TryTransform(point, out var result) ? result : throw new InvalidOperationException("Transform failed");
        public abstract Rect TransformBounds(Rect rect);
        public abstract GeneralTransform? Inverse { get; }
    }

    // Also valid as a RenderTransform: Avalonia redraws the element whenever Changed is raised.
    public abstract class Transform : GeneralTransform, Avalonia.Media.IMutableTransform
    {
        public abstract Matrix Value { get; }
        public static Transform Identity { get; } = new MatrixTransform(Matrix.Identity);
        public override bool TryTransform(Point inPoint, out Point result) { result = Value.Transform(inPoint); return true; }
        public override Rect TransformBounds(Rect rect) => Rect.Transform(rect, Value);
        public override GeneralTransform? Inverse
        {
            get
            {
                var m = Value;
                if (!m.HasInverse) return null;
                m.Invert();
                return new MatrixTransform(m);
            }
        }
        Avalonia.Matrix Avalonia.Media.ITransform.Value => Value;
        public event EventHandler? Changed;
        protected void Set(ref double field, double value)
        {
            Write();
            if (field == value) return;
            field = value; Raise();
        }
        protected void Raise() => Changed?.Invoke(this, EventArgs.Empty);
    }
    public sealed class MatrixTransform(Matrix matrix) : Transform
    {
        public MatrixTransform(double a, double b, double c, double d, double x, double y) : this(new Matrix(a, b, c, d, x, y)) { }
        public Matrix Matrix { get; } = matrix;
        public override Matrix Value => Matrix;
    }
    public sealed class TranslateTransform(double x = 0, double y = 0) : Transform
    {
        double x = x, y = y;
        public double X { get => x; set => Set(ref x, value); }
        public double Y { get => y; set => Set(ref y, value); }
        public override Matrix Value => new(1, 0, 0, 1, x, y);
    }
    public sealed class ScaleTransform(double scaleX = 1, double scaleY = 1, double centerX = 0, double centerY = 0) : Transform
    {
        double sx = scaleX, sy = scaleY;
        public double ScaleX { get => sx; set => Set(ref sx, value); }
        public double ScaleY { get => sy; set => Set(ref sy, value); }
        public override Matrix Value => new(sx, 0, 0, sy, centerX * (1 - sx), centerY * (1 - sy));
    }
    public sealed class RotateTransform(double angle = 0, double centerX = 0, double centerY = 0) : Transform
    {
        double angle = angle;
        public double Angle { get => angle; set => Set(ref angle, value); }
        public override Matrix Value { get { var m = Matrix.Identity; m.RotateAt(angle, centerX, centerY); return m; } }
    }
    public sealed class SkewTransform(double angleX, double angleY, double centerX = 0, double centerY = 0) : Transform
    {
        public override Matrix Value
        {
            get { var m = Matrix.Identity; m.Translate(-centerX, -centerY); m.Skew(angleX, angleY); m.Translate(centerX, centerY); return m; }
        }
    }
    public sealed class TransformGroup : Transform
    {
        public TransformGroup() => Children = new(this);
        public TransformCollection Children { get; }
        public override Matrix Value { get { var m = Matrix.Identity; foreach (var t in Children) m.Append(t.Value); return m; } }
        public sealed class TransformCollection(TransformGroup owner) : System.Collections.ObjectModel.Collection<Transform>
        {
            protected override void InsertItem(int index, Transform item) { base.InsertItem(index, item); item.Changed += (_, _) => owner.Raise(); owner.Raise(); }
        }
    }
}
