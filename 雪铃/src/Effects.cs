using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;

namespace Santa {
sealed class Paint : IDisposable {
    readonly Bitmap noseGlow = Art.Glow(64, 0xff5a66, 0xd40c24, .82, 2.8);
    readonly Bitmap bellGlow = Art.Glow(120, 0xfff5b8, 0xf2a51a, .78, 3.0);
    readonly Bitmap[] lights = new Bitmap[6];

    public void Dispose() {
        noseGlow.Dispose();
        bellGlow.Dispose();
        foreach (var b in lights) if (b != null) b.Dispose();
    }

    // Draws the long delicate snow + golden stardust trail in world space (offset by originX, originY)
    public void Trail(Graphics g, List<TrailDot> dots, float originX, float originY, double time) {
        for (int i = 0; i < dots.Count; i++) {
            var d = dots[i];
            float u = Art.Clamp(d.Life / d.MaxLife);
            // Smooth fade-in + long gentle quadratic fade-out; kept intentionally delicate so text stays 100% readable!
            float env = Art.Clamp(u / 0.10f) * (float)Math.Pow(1f - u, 1.55);
            float x = d.X - originX;
            float y = d.Y - originY;
            if (d.Gold) {
                float twinkle = 0.62f + 0.38f * Art.Sin(time * 13.0 + d.Phase);
                int a = (int)(122 * env * twinkle);
                if (a > 4) {
                    Art.Star(g, Art.C(0xffe680, a), x, y, d.Size * (1.25f - 0.3f * u));
                    Art.Oval(g, Art.C(0xfffbe0, a), x - d.Size * 0.28f, y - d.Size * 0.28f, d.Size * 0.56f, d.Size * 0.56f);
                }
            } else {
                int a = (int)(104 * env);
                if (a > 4) {
                    // Subtle frost rim + crisp snowflake crystal
                    Art.Snowflake(g, Art.C(0x284068, a / 3), x + 0.6f, y + 0.7f, d.Size * (1.05f - 0.2f * u), d.Spin);
                    Art.Snowflake(g, Art.C(0xf2f9ff, a), x, y, d.Size * (1.05f - 0.2f * u), d.Spin);
                }
            }
        }
    }

    public void Actor(Graphics g, Motion m, float x, float y, float t, float size) {
        var st = g.Save();
        g.TranslateTransform(x, y);
        g.ScaleTransform(m.Face * size, size);

        float heat = m.Heat;
        if (heat > 0) {
            float r = 48 + heat * 26 + Art.Sin(t * 24) * 3.5f;
            g.DrawImage(bellGlow, -10 - r, -16 - r, r * 2, r * 2);
            using (var pen = Art.Stroke(Art.C(0xffe074, (int)(155 * heat)), 2.0f))
                g.DrawArc(pen, -54, 4, 108, 18, (t * 220) % 360, 290);
        }

        Art.SantaSleigh(g, m.Body, t, noseGlow, bellGlow);

        if (heat > 0) DrawCharge(g, t, heat);
        g.Restore(st);
    }

    void DrawCharge(Graphics g, float t, float power) {
        // Festive crimson-gold progress bar beneath sleigh
        Art.Box(g, Art.C(0x1b1428, 225), -36, 22, 72, 7, 3.5f);
        float fill = 68 * power;
        Art.Box(g, Art.C(power >= .98f ? 0xfff08a : 0xf03848), -34, 24, fill, 3, 1.5f);
        Art.Star(g, Art.C(0xfff6be), -34 + fill, 25.5f, 4.5f);

        // Inward swirling snowflakes & warm golden sparks pulling toward the swelling gift sack!
        int n = (int)(16 + 26 * power);
        for (int i = 0; i < n; i++) {
            float k = (t * (1.25f + (i % 6) * .16f) + i * .618f) % 1f;
            float inv = 1f - k;
            float ang = i * 2.39996f + t * 2.8f;
            float dist = (18f + 44f * power) * inv;
            float px = -24 + Art.Cos(ang) * dist;
            float py = -16 + Art.Sin(ang) * dist * 0.78f;
            int a = (int)(225 * Art.Sin(k * Math.PI));
            if (i % 2 == 0) {
                Art.Star(g, Art.C(0xffe57a, a), px, py, 2.2f + 2.4f * power * inv);
            } else {
                Art.Snowflake(g, Art.C(0xeaf6ff, a), px, py, 2.4f + 2.2f * inv, t * 90 + i * 25);
            }
        }
    }

    // Mini wrapped gift box helper
    static void DrawGiftBox(Graphics g, float x, float y, float sz, float rot, int boxRgb, int ribRgb, int alpha) {
        if (alpha <= 4 || sz <= 1) return;
        var st = g.Save();
        g.TranslateTransform(x, y);
        g.RotateTransform(rot);
        float h = sz * 0.5f;
        Art.Box(g, Art.C(0x261524, alpha), -h - 1.3f, -h - 1.3f, sz + 2.6f, sz + 2.6f, 3);
        Art.Box(g, Art.C(boxRgb, alpha), -h, -h, sz, sz, 2.2f);
        // Cross ribbon
        Art.Line(g, Art.C(ribRgb, alpha), Math.Max(2f, sz * 0.17f), 0, -h, 0, h);
        Art.Line(g, Art.C(ribRgb, alpha), Math.Max(2f, sz * 0.17f), -h, 0, h, 0);
        // Top bow loops
        using (var pen = Art.Stroke(Art.C(ribRgb, alpha), Math.Max(1.8f, sz * 0.14f))) {
            g.DrawEllipse(pen, -h * 0.65f, -h - sz * 0.28f, h * 0.62f, sz * 0.30f);
            g.DrawEllipse(pen, h * 0.03f, -h - sz * 0.28f, h * 0.62f, sz * 0.30f);
        }
        g.Restore(st);
    }

    // Peppermint candy cane helper
    static void DrawCandyCane(Graphics g, float x, float y, float len, float rot, int alpha) {
        if (alpha <= 4) return;
        var st = g.Save();
        g.TranslateTransform(x, y);
        g.RotateTransform(rot);
        float s = len / 26f;
        g.ScaleTransform(s, s);
        Art.Curve(g, Art.C(0x261524, alpha), 7.2f, 0, 12, 0, -6, 0, -13, 8, -13);
        Art.Curve(g, Art.C(0x261524, alpha), 7.2f, 8, -13, 13, -13, 13, -6, 9, -5);
        Art.Curve(g, Art.C(0xffffff, alpha), 4.6f, 0, 12, 0, -6, 0, -13, 8, -13);
        Art.Curve(g, Art.C(0xffffff, alpha), 4.6f, 8, -13, 13, -13, 13, -6, 9, -5);
        // Red diagonal peppermint stripes
        for (int i = 0; i < 4; i++) {
            float sy = 9 - i * 5.2f;
            Art.Line(g, Art.C(0xe6293a, alpha), 2.3f, -2.1f, sy, 2.1f, sy - 2.2f);
        }
        Art.Line(g, Art.C(0xe6293a, alpha), 2.2f, 6, -14.8f, 9, -11.2f);
        Art.Line(g, Art.C(0xe6293a, alpha), 2.2f, 10.2f, -10.5f, 12.6f, -7.2f);
        g.Restore(st);
    }

    // Golden bell helper
    static void DrawBell(Graphics g, float x, float y, float sc, float rot, int alpha) {
        if (alpha <= 4) return;
        var st = g.Save();
        g.TranslateTransform(x, y);
        g.RotateTransform(rot);
        g.ScaleTransform(sc, sc);
        Art.Poly(g, Art.C(0xffdb5c, alpha), Art.C(0x52300b, alpha), 1.8f,
            0, -12, 7, -7, 11, 7, -11, 7, -7, -7);
        Art.Line(g, Art.C(0xfff6c4, alpha), 2.2f, -4, -5, -6.5f, 4);
        Art.Oval(g, Art.C(0xc98216, alpha), -3.2f, 5.2f, 6.4f, 4.8f);
        g.Restore(st);
    }

    // Pop-up glowing mini Christmas tree (*4 combo!)
    static void DrawMiniTree(Graphics g, float pop, float t, int alpha) {
        if (alpha <= 4 || pop <= 0.05f) return;
        var st = g.Save();
        g.TranslateTransform(0, 14);
        g.ScaleTransform(pop, pop);
        Color ink = Art.C(0x18281c, alpha);
        // Trunk
        Art.Box(g, Art.C(0x6e4120, alpha), -4.5f, -4, 9, 10, 1.5f);
        // Three lush evergreen tiers
        Art.Poly(g, Art.C(0x1c7d42, alpha), ink, 1.8f, 0, -24, 24, -2, -24, -2);
        Art.Poly(g, Art.C(0x259b52, alpha), ink, 1.8f, 0, -37, 19, -14, -19, -14);
        Art.Poly(g, Art.C(0x32b864, alpha), ink, 1.8f, 0, -49, 13, -27, -13, -27);
        // Snow frost accents on boughs
        Art.Line(g, Art.C(0xf0f8ff, (int)(alpha * 0.85f)), 2.1f, -11, -27, -6, -26);
        Art.Line(g, Art.C(0xf0f8ff, (int)(alpha * 0.85f)), 2.1f, 7, -14, 15, -14);
        Art.Line(g, Art.C(0xf0f8ff, (int)(alpha * 0.85f)), 2.1f, -18, -2, -10, -2);
        // Twinkling ornaments
        int[] cols = { 0xff4050, 0xffe058, 0x6ce8ff, 0xff7ad9, 0xffe058, 0xff4050 };
        float[] ox = { -6, 6, -11, 2, 11, -3 };
        float[] oy = { -31, -22, -9, -15, -7, -6 };
        for (int i = 0; i < cols.Length; i++) {
            float tw = 0.72f + 0.28f * Art.Sin(t * 16 + i * 1.8f);
            int oa = (int)(alpha * tw);
            Art.Oval(g, Art.C(cols[i], oa), ox[i] - 2.6f, oy[i] - 2.6f, 5.2f, 5.2f);
            Art.Oval(g, Art.C(0xffffff, oa), ox[i] - 1.2f, oy[i] - 1.5f, 1.6f, 1.6f);
        }
        // Glowing golden star topper
        Art.Star5(g, Art.C(0xffe96b, alpha), 0, -52, 8.5f);
        Art.Star(g, Art.C(0xffffff, alpha), 0, -52, 5.2f);
        g.Restore(st);
    }

    // Mini snow-capped red brick chimney (Right Click!)
    static void DrawChimney(Graphics g, float u, float fade, int alpha) {
        if (alpha <= 4) return;
        float pop = Art.Ease(Art.Clamp(u / 0.22f));
        var st = g.Save();
        g.TranslateTransform(0, 18);
        g.ScaleTransform(pop, pop);

        Color ink = Art.C(0x2c1518, alpha);
        // Brick stack
        Art.Box(g, Art.C(0xb8382c, alpha), -18, -26, 36, 28, 2.5f);
        using (var pen = Art.Stroke(ink, 1.8f))
            g.DrawRectangle(pen, -18, -26, 36, 28);
        // Brick mortar lines
        Art.Line(g, Art.C(0xecd6c8, (int)(alpha * 0.65f)), 1.3f, -17, -17, 17, -17);
        Art.Line(g, Art.C(0xecd6c8, (int)(alpha * 0.65f)), 1.3f, -17, -8, 17, -8);
        Art.Line(g, Art.C(0xecd6c8, (int)(alpha * 0.65f)), 1.3f, -6, -26, -6, -17);
        Art.Line(g, Art.C(0xecd6c8, (int)(alpha * 0.65f)), 1.3f, 7, -26, 7, -17);
        Art.Line(g, Art.C(0xecd6c8, (int)(alpha * 0.65f)), 1.3f, 0, -17, 0, -8);
        Art.Line(g, Art.C(0xecd6c8, (int)(alpha * 0.65f)), 1.3f, -9, -8, -9, 1);
        Art.Line(g, Art.C(0xecd6c8, (int)(alpha * 0.65f)), 1.3f, 9, -8, 9, 1);
        // Chimney rim + snow cap
        Art.Box(g, Art.C(0x8e241c, alpha), -22, -31, 44, 7, 2.5f);
        Art.Box(g, Art.C(0xf5faff, alpha), -21, -33.5f, 42, 5.5f, 2.8f);
        Art.Oval(g, Art.C(0xf5faff, alpha), -15, -30, 8, 6);
        Art.Oval(g, Art.C(0xf5faff, alpha), 6, -30, 10, 6.5f);

        // Little Santa hat diving into chimney during first half!
        if (u < 0.45f) {
            float dive = Art.Ease(u / 0.45f);
            float hy = -48 + dive * 24f;
            int ha = (int)(alpha * (1f - dive * 0.85f));
            Art.Poly(g, Art.C(0xe6293a, ha), Art.C(0x3a0c12, ha), 1.4f, -8, hy + 7, 8, hy + 7, 2, hy - 7);
            Art.Oval(g, Art.C(0xffffff, ha), 0, hy - 10, 5, 5);
            Art.Box(g, Art.C(0xffffff, ha), -9, hy + 5, 18, 4, 2);
        }

        // Cozy warm white smoke puffs & golden stars bursting out the chimney top!
        for (int i = 0; i < 6; i++) {
            float pk = Art.Clamp((u - i * 0.04f) / 0.72f);
            if (pk <= 0 || pk >= 1) continue;
            float sx = Art.Sin(i * 2.1 + pk * 3) * (10 + pk * 18);
            float sy = -34 - pk * (30 + (i % 3) * 12);
            float sr = (6 + pk * 9) * (1f - pk * 0.35f);
            int sa = (int)(alpha * 0.75f * (1f - pk * pk));
            Art.Oval(g, Art.C(0xfff7ee, sa), sx - sr, sy - sr, sr * 2, sr * 2);
            if (i % 2 == 0) Art.Star(g, Art.C(0xffe16b, sa), sx + 6, sy - 4, 5.5f * (1f - pk));
        }

        g.Restore(st);
    }

    void Impact(Graphics g, Strike hit, float t, float totalAge) {
        int index = (int)hit.Kind;
        int color = hit.Color;

        // Pre-impact projectile flight from Santa's sleigh to click target!
        if (t < 0 && hit.Impact > 0.01f) {
            float u = Art.Clamp(totalAge / hit.Impact);
            float fx = (hit.From.X - hit.Target.X) / Math.Max(0.4f, hit.Scale);
            float fy = (hit.From.Y - hit.Target.Y) / Math.Max(0.4f, hit.Scale);
            float px = Art.Mix(fx, 0, u);
            float py = Art.Mix(fy, 0, u) - 26f * 4f * u * (1f - u);
            if (hit.Kind == Move.Candy) {
                DrawCandyCane(g, px, py, 20, u * 420f, 240);
            } else if (hit.Kind == Move.Bell) {
                DrawBell(g, px, py, 0.85f, Art.Sin(u * 18) * 28f, 240);
            } else {
                DrawGiftBox(g, px, py, 16, u * 300f, 0xe62b3d, 0xffe066, 245);
            }
            return;
        }

        float dur = hit.Kind == Move.Burst ? 0.78f : hit.Kind == Move.Tree || hit.Kind == Move.Chimney ? 0.72f : 0.56f;
        float k = Art.Clamp(t / dur);
        if (k >= 1f) return;
        float fade = 1f - Art.Ease(Art.Clamp((k - 0.35f) / 0.65f));
        int a = (int)(250 * fade);

        // Soft festive glow halo
        if (lights[index] == null) lights[index] = Art.Glow(160, 0xfff8dc, color, .82, 3.0);
        float halo = (hit.Kind == Move.Burst ? 82f : 56f) * (0.45f + 0.55f * (1f - k));
        g.DrawImage(lights[index], -halo, -halo, halo * 2, halo * 2);

        // Per-move centerpiece animation
        if (hit.Kind == Move.Gift) {
            float bounce = (float)Math.Sin(Art.Clamp(k / 0.35f) * Math.PI) * 12f;
            float sc = 18f * (0.75f + 0.35f * (1f - k));
            DrawGiftBox(g, 0, -bounce, sc, Art.Sin(k * 9) * 14f, 0xe6293b, 0xffdf66, a);
            float ring = 14 + 44 * k;
            using (var pen = Art.Stroke(Art.C(0xffd966, (int)(a * 0.8f)), 2.2f * (1f - k)))
                g.DrawEllipse(pen, -ring, -ring, ring * 2, ring * 2);
        } else if (hit.Kind == Move.Candy) {
            float spin = k * 340f;
            float spread = 10f + 22f * Art.Ease(k);
            DrawCandyCane(g, -spread, -6 * (1 - k), 24, -35 - spin, a);
            DrawCandyCane(g, spread, -6 * (1 - k), 24, 35 + spin, a);
            Art.Star(g, Art.C(0x78ffd2, a), 0, 0, 18 * (1f - k));
        } else if (hit.Kind == Move.Bell) {
            float shake = Art.Sin(t * 42) * 24f * (1f - k);
            DrawBell(g, -11, -4, 1.0f, -18 + shake, a);
            DrawBell(g, 11, -4, 1.0f, 18 - shake, a);
            for (int r = 0; r < 2; r++) {
                float rk = Art.Clamp((k - r * 0.14f) / 0.72f);
                if (rk <= 0 || rk >= 1) continue;
                float rad = 16 + 56 * rk;
                using (var pen = Art.Stroke(Art.C(0xffe26e, (int)(220 * (1f - rk))), 2.6f * (1f - rk)))
                    g.DrawEllipse(pen, -rad, -rad, rad * 2, rad * 2);
            }
        } else if (hit.Kind == Move.Tree) {
            float pop = Art.Ease(Art.Clamp(k / 0.24f));
            DrawMiniTree(g, pop, t, a);
            float ring = 18 + 48 * k;
            using (var pen = Art.Stroke(Art.C(0x76f09a, (int)(a * 0.75f)), 2.2f * (1f - k)))
                g.DrawEllipse(pen, -ring, -ring * 0.35f + 14, ring * 2, ring * 0.7f);
        } else if (hit.Kind == Move.Chimney) {
            DrawChimney(g, k, fade, a);
        } else if (hit.Kind == Move.Burst) {
            // BIG CHARGE RELEASE: wide celebratory shower of mini gift boxes + candy canes + golden shockwave + snow!
            float popOut = 1f - (1f - k) * (1f - k);
            float ring = 22 + 94 * popOut;
            using (var pen = Art.Stroke(Art.C(0xffd452, (int)(235 * (1f - k))), 3.4f * (1f - k)))
                g.DrawEllipse(pen, -ring, -ring, ring * 2, ring * 2);
            int[] boxCols = { 0xe6293a, 0x26a85a, 0x3b86eb, 0xf29f24, 0xd945a2, 0xe6293a, 0x26a85a };
            for (int i = 0; i < 8; i++) {
                float ang = i * (float)(Math.PI * 2 / 8) - 0.35f;
                float dist = (56 + (i % 3) * 20) * popOut;
                float bx = Art.Cos(ang) * dist;
                float by = Art.Sin(ang) * dist - 26f * popOut + 42f * k * k;
                if (i % 3 == 2) DrawCandyCane(g, bx, by, 19, ang * 57 + k * 280, a);
                else DrawGiftBox(g, bx, by, 14.5f, ang * 57 + k * 300, boxCols[i % boxCols.Length], 0xffe46e, a);
            }
            Art.Star5(g, Art.C(0xfff6b0, a), 0, 0, 24 * (1f - k));
        }

        // Festive snow & golden confetti burst particles for every click!
        int count = hit.Kind == Move.Burst ? 30 : 16;
        for (int i = 0; i < count; i++) {
            float life = 0.38f + 0.05f * (i % 6);
            float pu = t / life;
            if (pu <= 0 || pu >= 1f) continue;
            float theta = i * 2.39996f + hit.Count * 0.7f;
            float d = (34 + 30 * Math.Abs(Art.Sin(i * 3.1)) + (hit.Kind == Move.Burst ? 28 : 0));
            float dx = Art.Cos(theta) * d;
            float dy = Art.Sin(theta) * d - 14f;
            float pos = pu * (2f - pu);
            float px = dx * pos;
            float py = dy * pos + 36f * pu * pu;
            int pa = (int)(235 * (1f - pu * pu));
            if (i % 3 == 0) {
                Art.Snowflake(g, Art.C(0xf2f9ff, pa), px, py, 3.8f * (1f - pu * 0.4f), pu * 140 + i * 22);
            } else if (i % 3 == 1) {
                Art.Star(g, Art.C(0xffe272, pa), px, py, 4.4f * (1f - pu * 0.3f));
            } else {
                Art.Oval(g, Art.C(color, pa), px - 2.1f, py - 2.1f, 4.2f * (1f - pu * 0.4f), 4.2f * (1f - pu * 0.4f));
            }
        }
    }

    static void Badge(Graphics g, string text, float x, float y, int color, float pop, int alpha) {
        if (alpha <= 4) return;
        var st = g.Save();
        g.TranslateTransform(x, y);
        g.ScaleTransform(pop, pop);
        g.RotateTransform(-5);
        float w = text.Length > 2 ? 35 : 26;
        Art.Box(g, Art.C(0x16172a, alpha), -w, -15, w * 2, 30, 10);
        using (var pen = Art.Stroke(Art.C(color, alpha), 2.0f))
        using (var rp = Art.Round(-w, -15, w * 2, 30, 10))
            g.DrawPath(pen, rp);
        // Tiny snowflake accent on badge corner
        Art.Star(g, Art.C(0xffe985, alpha), w - 2, -13, 4.5f);

        bool number = text[0] == '*';
        using (var font = new FontFamily(number ? "Segoe UI" : "Microsoft YaHei"))
        using (var path = new GraphicsPath())
        using (var b = new SolidBrush(Art.C(color, alpha))) {
            path.AddString(number ? text.Substring(1) : text, font, (int)FontStyle.Bold, number ? 26 : 20, PointF.Empty, StringFormat.GenericTypographic);
            var rect = path.GetBounds();
            if (number) {
                float sx = -rect.Width * .5f - 2;
                for (int i = 0; i < 3; i++) {
                    float dx = 5.5f * Art.Sin(i * Math.PI / 3), dy = 5.5f * Art.Cos(i * Math.PI / 3);
                    Art.Line(g, Art.C(color, alpha), 2.5f, sx - dx, -1 - dy, sx + dx, -1 + dy);
                }
            }
            g.TranslateTransform(-rect.X - rect.Width * .5f + (number ? 7.5f : 0), -rect.Y - rect.Height * .5f);
            g.FillPath(b, path);
        }
        g.Restore(st);
    }

    public void Hit(Graphics g, Strike h, float x, float y, double t, Settings pref, float size) {
        var st = g.Save();
        g.TranslateTransform(x, y);
        g.ScaleTransform(size, size);
        float age = (float)(t - h.Start), u = age - h.Impact;
        if (u < 0.80f) Impact(g, h, u, age);
        if (h.Text && pref.Labels && u >= 0 && u < 1.05f) {
            float edge = (h.Screen.Right - h.Target.X) / h.Scale;
            float left = (h.Target.X - h.Screen.Left) / h.Scale;
            float bx = Art.Clamp(28 * h.Face, 48 - left, edge - 48);
            float by = 56 + 22 * Art.Clamp(u / .65f);
            float top = (h.Target.Y - h.Screen.Top) / h.Scale, bottom = (h.Screen.Bottom - h.Target.Y) / h.Scale;
            by = top > 100 || top > bottom ? -Math.Min(by, top - 28) : Math.Min(by, bottom - 28);
            float pop = 1 + .22f * Art.Sin(Art.Clamp(u / .22f) * Math.PI);
            Badge(g, h.Label, bx, by, h.Color, pop, (int)(250 * (1 - Art.Ease((u - .75f) / .30f))));
        }
        g.Restore(st);
    }

    public void Frame(Graphics g, Motion m, double t) {
        Trail(g, m.Trail, 0, 0, t);
        Actor(g, m, m.Pos.X, m.Pos.Y, (float)t, m.Scale);
        foreach (var h in m.Hits) Hit(g, h, h.Target.X, h.Target.Y, t, m.Pref, h.Scale);
    }
}
}
