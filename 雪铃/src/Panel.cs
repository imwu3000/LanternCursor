using System;
using System.Diagnostics;
using System.Drawing;
using System.Threading;
using System.Windows.Forms;

namespace Santa {
class Demo {
    public readonly Motion M;
    readonly Settings settings = new Settings { Window = 950, Trail = 120 };
    public Point Tip;
    int cycle = -1, next;
    // Automated 10s showcase: glide + *1 gift + *2 candy + *3 bell + *4 tree + hold charge burst + right chimney
    static readonly float[] Cues = { 1.15f, 1.24f, 1.60f, 1.69f, 2.05f, 2.14f, 2.50f, 2.59f, 4.10f, 5.55f, 7.20f };

    public Demo() { M = new Motion(settings); }

    public void Draw(Graphics g, Paint art, double time, float width, float height) {
        int loop = (int)(time / 10.0);
        if (cycle != loop) { cycle = loop; next = 0; M.Reset(); }
        float t = (float)(time % 10.0);
        float x = 155
            + 155 * Art.Ease(t / .95f)
            - 95 * Art.Ease((t - 3.10f) / .85f)
            + 120 * Art.Ease((t - 6.15f) / .85f)
            - 180 * Art.Ease((t - 8.20f) / 1.65f);
        float y = 104 + 22 * Art.Sin(t * 2.3f) * (t < 1.05f || t > 8.1f ? 1 : 0);
        Tip = new Point((int)x, (int)y);
        var area = new Rectangle(0, 0, 480, 224);
        while (next < Cues.Length && t >= Cues[next]) {
            if (next == 10) M.Right(Tip, time, area, 1);
            else if (next % 2 == 0) M.Down(Tip, time);
            else M.Up(Tip, time, area, 1);
            next++;
        }
        M.Step(Tip, time, area, 1);
        var saved = g.Save();
        g.ScaleTransform(width / 480f, height / 224f);
        art.Frame(g, M, time);
        Art.Pointer(g, Tip.X, Tip.Y, 1.02f);
        g.Restore(saved);
    }
}

sealed class Panel : Form {
    public const int W = 464, H = 572;
    const int Accent = 0xe83b4a, Gold = 0xffd866, White = 0xfff9ee, Muted = 0xa9b4ce;
    readonly Settings prefs = new Settings();
    readonly Paint paint = new Paint();
    readonly Bitmap bg = Stage.Create(960, 448), emblem = Art.Emblem(96);
    readonly Demo demo = new Demo();
    readonly Stopwatch clock = Stopwatch.StartNew(), repaint = Stopwatch.StartNew();
    readonly System.Windows.Forms.Timer timer = new System.Windows.Forms.Timer { Interval = 15 };
    readonly bool test;
    readonly float dpi;
    Desktop desk;
    NotifyIcon tray;
    ToolStripMenuItem pause;
    public static readonly uint OpenMessage = Win.RegisterWindowMessage("Santa.Cursor.Show.1");
    bool hotkey, active = true, quit, saved = true;
    int hover = -1, down = -1, drag = -1;

    static readonly string[] Names = { "雪橇大小", "雪花拖尾", "连击间隔" };
    static readonly int[] Min = { 60, 40, 350 }, Max = { 160, 180, 1200 };
    static readonly Rectangle[] Zones = {
        new Rectangle(301, 10, 108, 44), new Rectangle(412, 10, 42, 42),
        new Rectangle(20, 63, 424, 198), new Rectangle(20, 313, 424, 43),
        new Rectangle(115, 360, 245, 40), new Rectangle(115, 404, 245, 40), new Rectangle(115, 448, 245, 40),
        new Rectangle(280, 510, 79, 44), new Rectangle(369, 510, 76, 44)
    };

    public Panel(bool preview) {
        test = preview;
        if (!test) prefs.Read();
        dpi = test ? 1 : Math.Min(Win.Scale(Cursor.Position), (Screen.FromPoint(Cursor.Position).WorkingArea.Height - 12) / (float)H);
        Text = "雪铃 · 圣诞老人鼠标特效";
        try { Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch { }
        BackColor = Art.C(0x13192b);
        FormBorderStyle = FormBorderStyle.None;
        DoubleBuffered = true;
        AutoScaleMode = AutoScaleMode.None;
        ClientSize = new Size((int)(W * dpi), (int)(H * dpi));
        MaximizeBox = false;
        KeyPreview = true;
        StartPosition = FormStartPosition.Manual;
        CenterPanel();
        if (test) { hotkey = true; return; }

        desk = new Desktop(paint, prefs, clock);
        var menu = new ContextMenuStrip { ShowImageMargin = false };
        menu.Items.Add("打开雪铃", null, delegate { Open(); });
        pause = new ToolStripMenuItem("暂停特效", null, delegate { Toggle(); });
        menu.Items.Add(pause);
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add("退出雪铃", null, delegate { Quit(); });
        tray = new NotifyIcon { ContextMenuStrip = menu, Icon = Icon ?? SystemIcons.Application, Text = Text, Visible = true };
        tray.MouseClick += delegate(object s, MouseEventArgs e) { if (e.Button == MouseButtons.Left) Open(); };
        timer.Tick += delegate {
            if (active) desk.Tick();
            if (Visible && repaint.ElapsedMilliseconds >= 27) {
                Invalidate(new Rectangle((int)(20 * dpi), (int)(63 * dpi), (int)Math.Ceiling(424 * dpi), (int)Math.Ceiling(198 * dpi)));
                repaint.Restart();
            }
        };
        var h = Handle;
        timer.Start();
    }

    void CenterPanel() {
        var b = Screen.FromPoint(Cursor.Position).WorkingArea;
        Location = new Point(b.Left + (b.Width - Width) / 2, b.Top + (b.Height - Height) / 2);
    }

    public void Open() {
        if (!Visible) { CenterPanel(); Show(); }
        WindowState = FormWindowState.Normal;
        Activate();
        BringToFront();
    }

    void Toggle() {
        active = !active;
        desk.Enable(active);
        timer.Enabled = active;
        tray.Text = active ? Text : "雪铃 · 已暂停";
        pause.Text = active ? "暂停特效" : "继续特效";
        Invalidate();
    }

    void Quit() { quit = true; Close(); Application.ExitThread(); }

    protected override void OnHandleCreated(EventArgs e) {
        base.OnHandleCreated(e);
        if (test) return;
        // Ctrl + Alt + S (0x53)
        hotkey = Win.RegisterHotKey(Handle, 3, 0x4003, 0x53);
        int rounded = 2;
        try { Win.DwmSetWindowAttribute(Handle, 33, ref rounded, 4); } catch (DllNotFoundException) { }
    }

    protected override void WndProc(ref Message m) {
        if (m.Msg == 0x312 && m.WParam.ToInt32() == 3) { Toggle(); return; }
        if (m.Msg == OpenMessage) { Open(); return; }
        base.WndProc(ref m);
    }

    protected override void OnFormClosing(FormClosingEventArgs e) {
        if (!quit && e.CloseReason == CloseReason.UserClosing) { e.Cancel = true; Hide(); return; }
        base.OnFormClosing(e);
    }

    protected override void Dispose(bool disposing) {
        if (disposing && !IsDisposed) {
            timer.Stop();
            timer.Dispose();
            if (!test && hotkey && IsHandleCreated) Win.UnregisterHotKey(Handle, 3);
            if (tray != null) { tray.Visible = false; tray.ContextMenuStrip.Dispose(); tray.Dispose(); }
            if (desk != null) desk.Dispose();
            paint.Dispose();
            bg.Dispose();
            emblem.Dispose();
        }
        base.Dispose(disposing);
    }

    static void Label(Graphics g, string str, float x, float y, float size, int color, bool bold = false, bool center = false) {
        using (var f = new Font("Microsoft YaHei UI", size, bold ? FontStyle.Bold : FontStyle.Regular, GraphicsUnit.Pixel))
        using (var b = new SolidBrush(Art.C(color)))
        using (var format = new StringFormat { Alignment = center ? StringAlignment.Center : StringAlignment.Near, LineAlignment = StringAlignment.Center, FormatFlags = StringFormatFlags.NoWrap })
            g.DrawString(str, f, b, x, y, format);
    }

    void Switch(Graphics g, int x, int y, bool on, int zone) {
        Art.Box(g, Art.C(on ? hover == zone ? 0xff5e6c : Accent : 0x3d4766), x, y - 10, 37, 20, 10);
        Art.Oval(g, Art.C(White), x + (on ? 19 : 3), y - 7.5f, 15, 15);
    }

    public void Render(Graphics g, double t) {
        Art.Quality(g);
        g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;
        g.Clear(BackColor);
        g.ScaleTransform(dpi, dpi);

        g.DrawImage(emblem, 16, 10, 44, 44);
        Label(g, "雪铃", 67, 31, 22, White, true);
        Label(g, "圣诞老人鼠标特效", 122, 33, 13, Muted);
        Label(g, active ? "已开启" : "已暂停", 310, 32, 13, active ? Gold : Muted);
        Switch(g, 367, 32, active, 0);

        if (hover == 1) Art.Box(g, Art.C(0x28324e), 416, 15, 32, 32, 9);
        Art.Line(g, Art.C(Muted), 1.6f, 427, 26, 437, 36);
        Art.Line(g, Art.C(Muted), 1.6f, 427, 36, 437, 26);

        var state = g.Save();
        g.TranslateTransform(20, 63);
        using (var clip = Art.Round(0, 0, 424, 198, 15))
            g.SetClip(clip, System.Drawing.Drawing2D.CombineMode.Intersect);
        g.DrawImage(bg, 0, 0, 424, 198);
        Stage.Snow(g, (float)t, 424, 198);
        if (active && hover != 2) demo.Draw(g, paint, t, 424, 198);
        string hint = !active ? "特效已暂停" : (!test && !desk.Working) ? "鼠标监听未启动，请重新打开雪铃" : hover == 2 ? "试试快速滑动、左键连击、长按蓄力或右键烟囱" : "移入雪夜，体验驯鹿雪橇与圣诞礼物特效";
        Art.Box(g, Art.C(0x0b1226, 175), 76, 170, 272, 23, 11);
        Label(g, hint, 212, 181.5f, 12.2f, 0xeef4ff, false, true);
        g.Restore(state);

        int[] colors = { 0xff5a68, 0xffd858, 0x6ee88a };
        for (int i = 0; i < 3; i++) {
            int cx = 80 + i * 150;
            if (i > 0) Art.Line(g, Art.C(0x2d3857), 1, cx - 74, 281, cx - 74, 296);
            Art.Star(g, Art.C(colors[i]), cx - 48, 288, 6);
            Label(g, new[] { "连击礼盒", "长按礼雨", "右键烟囱" }[i], cx + 6, 288, 14, White, true, true);
        }

        Art.Line(g, Art.C(0x2a3452), 1, 20, 311, 444, 311);
        Label(g, "点击提示", 22, 335, 14, White, true);
        Label(g, "显示连击数、蓄力礼盒和右键标记", 118, 335, 12, Muted);
        Switch(g, 405, 335, prefs.Labels, 3);

        for (int i = 0; i < 3; i++) {
            int v = i == 0 ? prefs.Size : i == 1 ? prefs.Trail : prefs.Window, y = 380 + i * 44;
            float x = 125 + 225f * (v - Min[i]) / (Max[i] - Min[i]);
            Label(g, Names[i], 22, y, 14, 0xd4dff2);
            Art.Box(g, Art.C(0x2d3858), 125, y - 2, 225, 4, 2);
            Art.Line(g, Art.C(Accent), 4, 125, y, x, y);
            if (hover == i + 4 || drag == i) Art.Oval(g, Art.C(Accent, 50), x - 13, y - 13, 26, 26);
            Art.Oval(g, Art.C(Accent), x - 7.5f, y - 7.5f, 15, 15);
            Art.Oval(g, Art.C(0xfff1c9), x - 3, y - 3, 6, 6);
            Art.Box(g, Art.C(0x1f2842), 374, y - 14, 70, 28, 7);
            Label(g, v + (i == 2 ? " ms" : "%"), 409, y, 13, White, false, true);
        }

        Art.Line(g, Art.C(0x2a3452), 1, 20, 496, 444, 496);
        if (hotkey && saved) {
            Art.Box(g, Art.C(0x212c47), 20, 518, 100, 28, 7);
            Label(g, "Ctrl + Alt + S", 70, 532, 13, White, false, true);
            Label(g, "暂停 / 继续", 130, 532, 13, Muted);
        } else Label(g, !saved ? "设置仅本次有效" : "快捷键已被占用", 20, 532, 13, 0xff8e8e);

        Label(g, "退出程序", 320, 532, 14, hover == 7 ? White : Muted, false, true);
        Art.Box(g, Art.C(hover == 8 ? 0xff5e6c : Accent), 369, 513, 75, 38, 10);
        Label(g, "收起", 406, 532, 14, White, true, true);
    }

    protected override void OnPaint(PaintEventArgs e) { Render(e.Graphics, clock.Elapsed.TotalSeconds); }

    int Zone(Point p) {
        for (int i = 0; i < Zones.Length; i++) if (Zones[i].Contains((int)(p.X / dpi), (int)(p.Y / dpi))) return i;
        return -1;
    }

    void Slide(int x) {
        float u = Art.Clamp((x / dpi - 125) / 225f);
        int v = Min[drag] + (int)Math.Round((Max[drag] - Min[drag]) * u);
        if (drag == 0) prefs.Size = v;
        else if (drag == 1) prefs.Trail = v;
        else prefs.Window = (int)Math.Round(v / 10.0) * 10;
        Invalidate();
    }

    protected override void OnMouseDown(MouseEventArgs e) {
        base.OnMouseDown(e);
        if (e.Button != MouseButtons.Left) return;
        down = Zone(e.Location);
        if (down >= 4 && down <= 6) { drag = down - 4; Capture = true; Slide(e.X); }
        else if (down < 0 && e.Y < 62 * dpi) { Win.ReleaseCapture(); Win.SendMessage(Handle, 0xa1, new IntPtr(2), IntPtr.Zero); }
    }

    protected override void OnMouseUp(MouseEventArgs e) {
        base.OnMouseUp(e);
        if (e.Button != MouseButtons.Left) return;
        if (drag >= 0) { Slide(e.X); drag = -1; Capture = false; saved = prefs.Write(); Invalidate(); return; }
        if (Zone(e.Location) != down) return;
        switch (down) {
            case 0: Toggle(); break;
            case 1: case 8: Hide(); break;
            case 3: prefs.Labels = !prefs.Labels; saved = prefs.Write(); Invalidate(); break;
            case 7: Quit(); break;
        }
    }

    protected override void OnMouseMove(MouseEventArgs e) {
        base.OnMouseMove(e);
        int z = Zone(e.Location);
        if (z != hover) { hover = z; Cursor = z >= 0 && z != 2 ? Cursors.Hand : Cursors.Default; Invalidate(); }
        if (drag >= 0) Slide(e.X);
    }

    protected override void OnMouseLeave(EventArgs e) { base.OnMouseLeave(e); hover = -1; Invalidate(); }
    protected override void OnKeyDown(KeyEventArgs e) { if (e.KeyCode == Keys.Escape) Hide(); base.OnKeyDown(e); }
}

static partial class Program {
    static partial void Start(string[] args) {
        bool first;
        using (var guard = new Mutex(true, @"Local\Santa.Desktop.Sleigh.2026", out first)) {
            if (!first) { Win.PostMessage(new IntPtr(0xffff), Panel.OpenMessage, IntPtr.Zero, IntPtr.Zero); return; }
            using (var panel = new Panel(false)) {
                if (args.Length == 0 || args[0] != "--tray") panel.Open();
                Application.Run();
            }
        }
    }
}
}
