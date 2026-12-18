using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;

namespace Santa {
static partial class Art {
    public static float Clamp(float v, float a = 0, float b = 1) { return v < a ? a : v > b ? b : v; }
    public static float Mix(float a, float b, float t) { return a + (b - a) * t; }
    public static float Ease(float t) { t = Clamp(t); return t * t * (3 - 2 * t); }
    public static float Sin(double a) { return (float)Math.Sin(a); }
    public static float Cos(double a) { return (float)Math.Cos(a); }

    public static Color C(int rgb, int alpha = 255) {
        alpha = alpha < 0 ? 0 : alpha > 255 ? 255 : alpha;
        return Color.FromArgb(alpha, (rgb >> 16) & 255, (rgb >> 8) & 255, rgb & 255);
    }

    public static Bitmap Canvas(int w, int h) { return new Bitmap(w, h, PixelFormat.Format32bppPArgb); }

    public static void Quality(Graphics g) {
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.InterpolationMode = InterpolationMode.HighQualityBilinear;
        g.PixelOffsetMode = PixelOffsetMode.HighQuality;
        g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
    }

    public static GraphicsPath Round(float x, float y, float w, float h, float r) {
        var p = new GraphicsPath();
        float d = Math.Min(r * 2, Math.Min(w, h));
        if (d <= 0.1f) { p.AddRectangle(new RectangleF(x, y, w, h)); return p; }
        p.AddArc(x, y, d, d, 180, 90);
        p.AddArc(x + w - d, y, d, d, 270, 90);
        p.AddArc(x + w - d, y + h - d, d, d, 0, 90);
        p.AddArc(x, y + h - d, d, d, 90, 90);
        p.CloseFigure();
        return p;
    }

    public static void Box(Graphics g, Color color, float x, float y, float w, float h, float r) {
        using (var b = new SolidBrush(color))
        using (var p = Round(x, y, w, h, r))
            g.FillPath(b, p);
    }

    public static void Oval(Graphics g, Color color, float x, float y, float w, float h) {
        using (var b = new SolidBrush(color)) g.FillEllipse(b, x, y, w, h);
    }

    public static Pen Stroke(Color c, float width) {
        return new Pen(c, width) { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round };
    }

    public static void Line(Graphics g, Color c, float width, float x, float y, float xx, float yy) {
        using (var p = Stroke(c, width)) g.DrawLine(p, x, y, xx, yy);
    }

    public static void Curve(Graphics g, Color c, float width, float x1, float y1, float cx1, float cy1, float cx2, float cy2, float x2, float y2) {
        using (var p = Stroke(c, width)) g.DrawBezier(p, x1, y1, cx1, cy1, cx2, cy2, x2, y2);
    }

    public static void Poly(Graphics g, Color fill, Color edge, float edgeWidth, params float[] xy) {
        var pts = new PointF[xy.Length / 2];
        for (int i = 0; i < pts.Length; i++) pts[i] = new PointF(xy[i * 2], xy[i * 2 + 1]);
        if (fill.A > 0) using (var b = new SolidBrush(fill)) g.FillPolygon(b, pts);
        if (edge.A > 0 && edgeWidth > 0) using (var p = Stroke(edge, edgeWidth)) g.DrawPolygon(p, pts);
    }

    public static void Star(Graphics g, Color c, float x, float y, float r) {
        if (r <= 0.3f || c.A <= 0) return;
        using (var b = new SolidBrush(c))
            g.FillPolygon(b, new PointF[] {
                new PointF(x, y - r), new PointF(x + r * .24f, y - r * .24f),
                new PointF(x + r * .88f, y), new PointF(x + r * .24f, y + r * .24f),
                new PointF(x, y + r), new PointF(x - r * .24f, y + r * .24f),
                new PointF(x - r * .88f, y), new PointF(x - r * .24f, y - r * .24f)
            });
    }

    public static void Star5(Graphics g, Color c, float x, float y, float r, float inner = 0.44f) {
        if (r <= 0.3f || c.A <= 0) return;
        var pts = new PointF[10];
        for (int i = 0; i < 10; i++) {
            double a = -Math.PI / 2 + i * Math.PI / 5;
            float rad = (i % 2 == 0) ? r : r * inner;
            pts[i] = new PointF(x + rad * (float)Math.Cos(a), y + rad * (float)Math.Sin(a));
        }
        using (var b = new SolidBrush(c)) g.FillPolygon(b, pts);
    }

    public static void Snowflake(Graphics g, Color c, float x, float y, float r, float angle) {
        if (r <= 0.6f || c.A <= 0) return;
        if (r < 2.2f) {
            Oval(g, c, x - r, y - r, r * 2, r * 2);
            return;
        }
        var st = g.Save();
        g.TranslateTransform(x, y);
        g.RotateTransform(angle);
        float w = Math.Max(0.85f, r * 0.22f);
        using (var pen = Stroke(c, w)) {
            for (int i = 0; i < 3; i++) {
                double a = i * Math.PI / 3.0;
                float dx = (float)Math.Cos(a) * r, dy = (float)Math.Sin(a) * r;
                g.DrawLine(pen, -dx, -dy, dx, dy);
                if (r >= 3.4f) {
                    float bx = dx * 0.62f, by = dy * 0.62f;
                    float px = -(float)Math.Sin(a) * r * 0.28f, py = (float)Math.Cos(a) * r * 0.28f;
                    float tx = dx * 0.90f, ty = dy * 0.90f;
                    g.DrawLine(pen, bx, by, tx + px, ty + py);
                    g.DrawLine(pen, bx, by, tx - px, ty - py);
                    g.DrawLine(pen, -bx, -by, -tx + px, -ty + py);
                    g.DrawLine(pen, -bx, -by, -tx - px, -ty - py);
                }
            }
        }
        g.Restore(st);
    }

    public static Bitmap Glow(int side, int hot, int cool, double strength, double power) {
        Bitmap bm = Canvas(side, side);
        int[] data = new int[side * side];
        for (int y = 0; y < side; y++) for (int x = 0; x < side; x++) {
            double dx = (2 * x + 1.0) / side - 1, dy = (2 * y + 1.0) / side - 1;
            double t = Math.Min(1, Math.Sqrt(dx * dx + dy * dy));
            double a = strength * Math.Pow(1 - t * t, power);
            int v = (int)(255 * a) << 24;
            for (int shift = 0; shift <= 16; shift += 8)
                v |= (int)(a * (((hot >> shift) & 255) * (1 - t) + ((cool >> shift) & 255) * t)) << shift;
            data[y * side + x] = v;
        }
        BitmapData d = bm.LockBits(new Rectangle(0, 0, side, side), ImageLockMode.WriteOnly, PixelFormat.Format32bppPArgb);
        Marshal.Copy(data, 0, d.Scan0, data.Length);
        bm.UnlockBits(d);
        return bm;
    }

    public static void Pointer(Graphics g, float x, float y, float scale) {
        var s = g.Save();
        g.TranslateTransform(x, y);
        g.ScaleTransform(scale, scale);
        var points = new PointF[] {
            new PointF(0, 0), new PointF(.5f, 20), new PointF(5.5f, 15),
            new PointF(9.7f, 24), new PointF(14, 22), new PointF(9.8f, 13.6f), new PointF(17, 13.6f)
        };
        using (var edge = Stroke(C(0x151522), 3)) g.DrawPolygon(edge, points);
        g.FillPolygon(Brushes.White, points);
        g.Restore(s);
    }

    // Crisp Santa-hat + golden-bell emblem for panel header & tray icon generation
    public static Bitmap Emblem(int side = 96) {
        var bm = Canvas(side, side);
        using (var g = Graphics.FromImage(bm)) {
            Quality(g);
            g.ScaleTransform(side / 64f, side / 64f);
            // Soft winter badge circle
            using (var bg = new LinearGradientBrush(new PointF(4, 4), new PointF(60, 60), C(0x1d2c54), C(0x111933)))
                g.FillEllipse(bg, 4, 4, 56, 56);
            using (var rim = Stroke(C(0xf2c95d, 190), 2.2f))
                g.DrawEllipse(rim, 5, 5, 54, 54);
            // Tiny snowflakes inside badge
            Snowflake(g, C(0xe6f4ff, 150), 17, 18, 3.6f, 15);
            Star(g, C(0xffe791, 210), 47, 17, 3.8f);
            // Santa hat
            using (var hatPath = new GraphicsPath()) {
                hatPath.AddBezier(14, 40, 18, 18, 35, 13, 47, 23);
                hatPath.AddBezier(47, 23, 52, 27, 52, 34, 49, 36);
                hatPath.AddBezier(49, 36, 44, 34, 42, 30, 39, 38);
                hatPath.CloseFigure();
                using (var br = new LinearGradientBrush(new PointF(14, 15), new PointF(46, 42), C(0xe6293a), C(0xa31120)))
                    g.FillPath(br, hatPath);
                using (var pen = Stroke(C(0x520b14), 1.6f))
                    g.DrawPath(pen, hatPath);
            }
            // Fluffy pom-pom
            Oval(g, C(0x1a1526, 90), 44.5f, 31.5f, 12, 12);
            Oval(g, C(0xfffaf2), 44, 30.5f, 11.5f, 11.5f);
            // Fluffy hat brim
            Box(g, C(0x1a1526, 80), 11, 36.5f, 34, 10.5f, 5.2f);
            Box(g, C(0xfffaf2), 11, 35.5f, 34, 10, 5);
            // Golden jingle bell hanging at bottom-center
            Oval(g, C(0x804c0a), 25.5f, 44, 13, 13);
            using (var bell = new LinearGradientBrush(new PointF(26, 44), new PointF(38, 56), C(0xfff1a6), C(0xd9921e)))
                g.FillEllipse(bell, 26, 44.5f, 12, 12);
            Line(g, C(0x6b3d06), 1.4f, 28.5f, 52.5f, 35.5f, 52.5f);
            Oval(g, C(0x6b3d06), 31, 51.3f, 2.2f, 2.2f);
            Oval(g, C(0xffffff, 200), 28.5f, 46.8f, 3.2f, 2.4f);
        }
        return bm;
    }
}
}
