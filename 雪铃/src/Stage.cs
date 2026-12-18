using System;
using System.Drawing;
using System.Drawing.Drawing2D;

namespace Santa {
static class Stage {
    public static Bitmap Create(int width, int height) {
        var bm = Art.Canvas(width, height);
        using (var g = Graphics.FromImage(bm)) {
            Art.Quality(g);
            g.ScaleTransform(width / 480f, height / 224f);

            // Deep starry Christmas night sky
            using (var sky = new LinearGradientBrush(new Point(0, 0), new Point(0, 224), Color.Black, Color.White)) {
                sky.InterpolationColors = new ColorBlend {
                    Positions = new[] { 0f, .42f, .76f, 1f },
                    Colors = new[] { Art.C(0x0b122b), Art.C(0x14264d), Art.C(0x1f3d66), Art.C(0x121c33) }
                };
                g.FillRectangle(sky, 0, 0, 480, 224);
            }

            // Soft northern aurora ribbon
            for (int i = 0; i < 3; i++) {
                float y0 = 28 + i * 16;
                Art.Curve(g, Art.C(i == 1 ? 0x52e6b8 : 0x4ca8f5, 22), 26 - i * 4,
                    -20, y0 + 25, 130, y0 - 24, 310, y0 + 34, 500, y0 - 12);
            }

            // Twinkling stars
            var rng = new Random(1225);
            for (int i = 0; i < 110; i++) {
                float sx = rng.Next(480), sy = rng.Next(135);
                int sa = rng.Next(45, 220);
                if (i % 9 == 0) Art.Star(g, Art.C(0xfff1bf, sa), sx, sy, 2.5f + (i % 3));
                else Art.Oval(g, Art.C(0xe6f2ff, sa), sx, sy, 1.4f, 1.4f);
            }

            // Warm winter full moon
            using (var glow = Art.Glow(240, 0xfff0be, 0x5da4e8, .52, 2.6))
                g.DrawImage(glow, 265, -52, 240, 240);
            Art.Oval(g, Art.C(0xffe9a8), 354, 34, 62, 62);
            Art.Oval(g, Art.C(0xfff6d6), 356, 35, 58, 58);

            // Distant snowy mountain layers
            int[] mColors = { 0x203b63, 0x1a3154, 0x152745 };
            for (int i = 0; i < 3; i++) {
                float v = 0;
                var pts = new PointF[64];
                for (int j = 0; j < 61; j++) {
                    v = v * .76f + rng.Next(-4, 5);
                    float h = (i == 0 ? 34 : 20) * (float)Math.Abs(Math.Cos(j * .075 + 1.1 * i));
                    pts[j] = new PointF(j * 8, 128 + 16 * i - h + v);
                }
                pts[61] = new PointF(480, 185);
                pts[62] = new PointF(0, 185);
                pts[63] = pts[0];
                using (var b = new SolidBrush(Art.C(mColors[i]))) g.FillPolygon(b, pts);
            }

            // Snow-covered pine trees silhouette along horizon
            for (int j = 0; j < 78; j++) {
                float x = rng.Next(480), h = rng.Next(10, 34);
                Art.Poly(g, Art.C(0x10243d), Color.Transparent, 0, x, 174 - h, x + 5.5f, 174, x - 5.5f, 174);
                if (j % 3 == 0)
                    Art.Poly(g, Art.C(0xdaf0ff, 110), Color.Transparent, 0, x, 174 - h, x + 2.6f, 174 - h * .55f, x - 2.6f, 174 - h * .55f);
            }

            // Cozy warm-lit wooden cabin on left with snow roof & glowing windows
            float cx = 56, cy = 148;
            Art.Box(g, Art.C(0x4a2920), cx, cy, 46, 26, 2);
            // Chimney + gentle smoke
            Art.Box(g, Art.C(0x7c2d26), cx + 33, cy - 16, 8, 16, 1);
            Art.Oval(g, Art.C(0xeaf5ff, 80), cx + 35, cy - 26, 10, 8);
            Art.Oval(g, Art.C(0xeaf5ff, 50), cx + 41, cy - 36, 13, 9);
            // Roof + thick snow cap
            Art.Poly(g, Art.C(0x2c1a24), Color.Transparent, 0, cx - 7, cy + 2, cx + 23, cy - 17, cx + 53, cy + 2);
            Art.Poly(g, Art.C(0xf0f8ff), Color.Transparent, 0, cx - 6, cy + 1, cx + 23, cy - 17, cx + 52, cy + 1, cx + 47, cy + 3, cx + 23, cy - 12, cx - 1, cy + 3);
            // Glowing golden windows
            using (var wg = Art.Glow(60, 0xffd770, 0xff922b, .55, 2.5))
                g.DrawImage(wg, cx - 2, cy - 6, 52, 42);
            Art.Box(g, Art.C(0xffe07d), cx + 8, cy + 7, 11, 11, 1.2f);
            Art.Box(g, Art.C(0xffe07d), cx + 26, cy + 7, 11, 11, 1.2f);
            Art.Line(g, Art.C(0x4a2920), 1.2f, cx + 13.5f, cy + 7, cx + 13.5f, cy + 18);
            Art.Line(g, Art.C(0x4a2920), 1.2f, cx + 8, cy + 12.5f, cx + 19, cy + 12.5f);
            Art.Line(g, Art.C(0x4a2920), 1.2f, cx + 31.5f, cy + 7, cx + 31.5f, cy + 18);
            Art.Line(g, Art.C(0x4a2920), 1.2f, cx + 26, cy + 12.5f, cx + 37, cy + 12.5f);

            // Soft snowy ground hill
            using (var gr = new LinearGradientBrush(new Point(0, 170), new Point(0, 224), Art.C(0xc9e3fa), Art.C(0x15233d)))
                g.FillRectangle(gr, 0, 172, 480, 52);
            Art.Curve(g, Art.C(0xf2f9ff, 210), 4, -10, 174, 150, 166, 330, 178, 490, 170);
        }
        return bm;
    }

    public static void Snow(Graphics g, float t, float width, float height) {
        var st = g.Save();
        g.ScaleTransform(width / 480f, height / 224f);
        for (int i = 0; i < 36; i++) {
            float k = t * (12 + i % 7) + i * 37;
            float x = (i * 83 + t * 10 + 12 * Art.Sin(k * .05)) % 490;
            float y = k % 208;
            float r = 1.1f + (i % 3) * 0.7f;
            Art.Oval(g, Art.C(i % 4 == 0 ? 0xffeeb0 : 0xf0f8ff, 145), x - r, y - r, r * 2, r * 2);
        }
        g.Restore(st);
    }
}
}
