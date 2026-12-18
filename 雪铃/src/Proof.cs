#if TEST
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;

namespace Santa {
static class Proof {
    public static void Run(string cmd) {
        Directory.CreateDirectory("build");
        if (cmd == "icon") {
            WriteIcon("src/santa.ico");
            Console.WriteLine("Wrote src/santa.ico");
            return;
        }
        if (cmd == "preview") {
            RenderPanel();
            RenderShowcase();
            RenderLightBgCheck();
            Console.WriteLine("Rendered build/panel.png, 动作一览.png, build/light_bg.png");
            return;
        }
        if (cmd == "frames") {
            RenderFrames("build/frames");
            Console.WriteLine("Rendered demo frames to build/frames");
            return;
        }
        Console.WriteLine("Unknown test command: " + cmd);
    }

    // Writes a genuine multi-resolution Windows ICO (16, 32, 48, 64, 128, 256) with PNG payloads
    static void WriteIcon(string path) {
        int[] sizes = { 16, 32, 48, 64, 128, 256 };
        var pngs = new List<byte[]>();
        foreach (int sz in sizes) {
            using (var bm = Art.Emblem(sz))
            using (var ms = new MemoryStream()) {
                bm.Save(ms, ImageFormat.Png);
                pngs.Add(ms.ToArray());
            }
        }
        using (var fs = File.Create(path))
        using (var bw = new BinaryWriter(fs)) {
            bw.Write((short)0);
            bw.Write((short)1);
            bw.Write((short)sizes.Length);
            int offset = 6 + sizes.Length * 16;
            for (int i = 0; i < sizes.Length; i++) {
                int sz = sizes[i];
                bw.Write((byte)(sz >= 256 ? 0 : sz));
                bw.Write((byte)(sz >= 256 ? 0 : sz));
                bw.Write((byte)0);
                bw.Write((byte)0);
                bw.Write((short)1);
                bw.Write((short)32);
                bw.Write(pngs[i].Length);
                bw.Write(offset);
                offset += pngs[i].Length;
            }
            foreach (var p in pngs) bw.Write(p);
        }
    }

    static void RenderPanel() {
        using (var panel = new Panel(true))
        using (var bm = Art.Canvas(Panel.W, Panel.H))
        using (var g = Graphics.FromImage(bm)) {
            for (int i = 0; i <= 110; i++) { g.ResetTransform(); panel.Render(g, i / 60.0); }
            bm.Save("build/panel.png", ImageFormat.Png);
        }
    }

    static void DrawTile(Graphics g, Bitmap bg, Paint paint, Motion m, double time, Point cur, int col, int row, string title) {
        int tw = 380, th = 220, pad = 16;
        int ox = pad + col * (tw + pad), oy = pad + row * (th + pad);
        var st = g.Save();
        g.TranslateTransform(ox, oy);
        using (var clip = Art.Round(0, 0, tw, th, 14)) g.SetClip(clip);
        g.DrawImage(bg, 0, 0, tw, th);
        Stage.Snow(g, (float)time, tw, th);
        paint.Frame(g, m, time);
        Art.Pointer(g, cur.X, cur.Y, 1.0f);
        Art.Box(g, Art.C(0x0b1022, 185), 10, 10, 152, 26, 8);
        using (var f = new Font("Microsoft YaHei UI", 12.5f, FontStyle.Bold, GraphicsUnit.Pixel))
        using (var b = new SolidBrush(Art.C(0xfff5dc)))
            g.DrawString(title, f, b, 18, 15);
        g.Restore(st);
    }

    // 6-panel showcase poster showing every signature Santa action!
    static void RenderShowcase() {
        int tw = 380, th = 220, pad = 16;
        int W = pad * 4 + tw * 3, H = pad * 3 + th * 2;
        var area = new Rectangle(0, 0, tw, th);
        using (var bg = Stage.Create(tw * 2, th * 2))
        using (var paint = new Paint())
        using (var bm = Art.Canvas(W, H))
        using (var g = Graphics.FromImage(bm)) {
            Art.Quality(g);
            g.Clear(Art.C(0x0d1324));

            // 1. Fast Glide + Wind-Blown Beard/Hat + Long Snow & Stardust Trail
            {
                var m = new Motion(new Settings { Trail = 140 });
                double t = 0;
                Point cur = new Point(125, 138);
                for (int i = 0; i < 60; i++) {
                    t = i / 60.0;
                    float u = i / 59f;
                    cur = new Point((int)(125 + 225 * u), (int)(138 - 42 * Art.Sin(u * Math.PI * 1.15f)));
                    m.Step(cur, t, area, 1);
                }
                DrawTile(g, bg, paint, m, t, cur, 0, 0, "疾驰雪橇 · 长雪花星尘拖尾");
            }

            // 2. Left Click *1 Gift + *2 Candy Canes
            {
                var m = new Motion(new Settings());
                Point cur = new Point(255, 112);
                double t = 0;
                for (int i = 0; i < 20; i++) { t = i / 60.0; m.Step(cur, t, area, 1); }
                m.Down(new Point(200, 118), t); m.Up(new Point(200, 118), t + 0.05, area, 1);
                for (int i = 20; i < 38; i++) { t = i / 60.0; m.Step(cur, t, area, 1); }
                m.Down(cur, t); m.Up(cur, t + 0.05, area, 1);
                for (int i = 38; i < 52; i++) { t = i / 60.0; m.Step(cur, t, area, 1); }
                DrawTile(g, bg, paint, m, t, cur, 1, 0, "左键连击 · 礼盒与拐杖糖 *2");
            }

            // 3. *4 Combo Mini Christmas Tree!
            {
                var m = new Motion(new Settings());
                Point cur = new Point(250, 118);
                double t = 0;
                for (int i = 0; i < 15; i++) { t = i / 60.0; m.Step(cur, t, area, 1); }
                for (int c = 0; c < 4; c++) {
                    m.Down(cur, t); m.Up(cur, t + 0.04, area, 1);
                    for (int k = 0; k < 10; k++) { t += 1 / 60.0; m.Step(cur, t, area, 1); }
                }
                for (int k = 0; k < 10; k++) { t += 1 / 60.0; m.Step(cur, t, area, 1); }
                DrawTile(g, bg, paint, m, t, cur, 2, 0, "四连击 · 闪光迷你圣诞树 *4");
            }

            // 4. Charge Hold (Bell Shake + Swelling Sack) -> Burst Gift Rain!
            {
                var m = new Motion(new Settings());
                Point cur = new Point(255, 112);
                double t = 0;
                for (int i = 0; i < 15; i++) { t = i / 60.0; m.Step(cur, t, area, 1); }
                m.Down(cur, t);
                for (int i = 0; i < 55; i++) { t += 1 / 60.0; m.Step(cur, t, area, 1); }
                m.Up(cur, t, area, 1);
                for (int i = 0; i < 16; i++) { t += 1 / 60.0; m.Step(cur, t, area, 1); }
                DrawTile(g, bg, paint, m, t, cur, 0, 1, "长按蓄力松手 · 漫天礼盒雨");
            }

            // 5. Right Click Mini Snow-Capped Red-Brick Chimney!
            {
                var m = new Motion(new Settings());
                Point cur = new Point(250, 118);
                double t = 0;
                for (int i = 0; i < 20; i++) { t = i / 60.0; m.Step(cur, t, area, 1); }
                m.Right(cur, t, area, 1);
                for (int i = 0; i < 22; i++) { t += 1 / 60.0; m.Step(cur, t, area, 1); }
                DrawTile(g, bg, paint, m, t, cur, 1, 1, "右键单击 · 红砖雪顶烟囱");
            }

            // 6. Idle Cute Mode: Nibbling Gingerbread / Snoozing Zzz
            {
                var m = new Motion(new Settings());
                Point cur = new Point(255, 120);
                double t = 0;
                for (int i = 0; i < 25; i++) { t = i / 60.0; m.Step(cur, t, area, 1); }
                // Advance time to idle snooze Zzz + also show a crisp close-up of gingerbread/snooze
                m.Step(cur, 11.2, area, 1);
                m.Step(cur, 11.25, area, 1);
                DrawTile(g, bg, paint, m, 11.25, cur, 2, 1, "静止彩蛋 · 啃姜饼人 / 打盹Zzz");
            }

            bm.Save("动作一览.png", ImageFormat.Png);
        }
    }

    // Verify legibility of delicate snow trail over a pure-white document page!
    static void RenderLightBgCheck() {
        int W = 640, H = 260;
        var area = new Rectangle(0, 0, W, H);
        using (var paint = new Paint())
        using (var bm = Art.Canvas(W, H))
        using (var g = Graphics.FromImage(bm)) {
            Art.Quality(g);
            g.Clear(Color.White);
            using (var f = new Font("Microsoft YaHei UI", 14, FontStyle.Regular, GraphicsUnit.Pixel))
            using (var b = new SolidBrush(Art.C(0x222222))) {
                for (int r = 0; r < 9; r++)
                    g.DrawString("这是一段模拟 Word / 浏览器白色背景的正文文字，用来测试雪花星尘拖尾是否极淡且完全不挡字。", f, b, 24, 18 + r * 26);
            }
            var m = new Motion(new Settings { Trail = 135 });
            double t = 0;
            Point cur = new Point(130, 145);
            for (int i = 0; i < 80; i++) {
                t = i / 60.0;
                float u = i / 79f;
                cur = new Point((int)(130 + 440 * u), (int)(135 + 48 * Art.Sin(u * Math.PI * 1.8)));
                m.Step(cur, t, area, 1);
            }
            paint.Frame(g, m, t);
            Art.Pointer(g, cur.X, cur.Y, 1.0f);
            bm.Save("build/light_bg.png", ImageFormat.Png);
        }
    }

    static void RenderFrames(string dir) {
        Directory.CreateDirectory(dir);
        int W = 640, H = 360;
        var area = new Rectangle(0, 0, W, H);
        using (var bg = Stage.Create(W, H))
        using (var paint = new Paint())
        using (var bm = Art.Canvas(W, H))
        using (var g = Graphics.FromImage(bm)) {
            var m = new Motion(new Settings { Trail = 130, Window = 950 });
            float[] cues = { 1.4f, 1.48f, 1.85f, 1.93f, 2.30f, 2.38f, 2.75f, 2.83f, 4.15f, 5.45f, 6.70f };
            int next = 0;
            int total = 270; // 9s @ 30fps
            for (int f = 0; f < total; f++) {
                double t = f / 30.0;
                float ft = (float)t;
                float x = 140
                    + 340 * Art.Ease(ft / 1.25f)
                    - 160 * Art.Ease((ft - 3.30f) / 0.75f)
                    + 180 * Art.Ease((ft - 5.95f) / 0.65f)
                    - 360 * Art.Ease((ft - 7.50f) / 1.40f);
                float y = 180 + 48 * Art.Sin(ft * 2.1f) * (ft < 1.3f || ft > 7.4f ? 1 : 0);
                var tip = new Point((int)x, (int)y);
                while (next < cues.Length && ft >= cues[next]) {
                    if (next == 10) m.Right(tip, t, area, 1);
                    else if (next % 2 == 0) m.Down(tip, t);
                    else m.Up(tip, t, area, 1);
                    next++;
                }
                m.Step(tip, t, area, 1);
                Art.Quality(g);
                g.DrawImage(bg, 0, 0, W, H);
                Stage.Snow(g, ft, W, H);
                paint.Frame(g, m, t);
                Art.Pointer(g, tip.X, tip.Y, 1.1f);
                bm.Save(Path.Combine(dir, string.Format("f_{0:D4}.png", f)), ImageFormat.Png);
            }
        }
    }
}
}
#endif
