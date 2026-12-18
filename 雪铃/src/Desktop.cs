using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace Santa {
sealed class Desktop : IDisposable {
    struct Input {
        public Point Point;
        public int Kind;
        public double When;
    }

    readonly Queue<Input> inputs = new Queue<Input>();
    readonly Win.MouseProc handler;
    readonly Layer trailLayer = new Layer();
    readonly Layer actor = new Layer();
    readonly Dictionary<Strike, Layer> visible = new Dictionary<Strike, Layer>();
    readonly Stack<Layer> free = new Stack<Layer>();
    readonly List<Strike> retired = new List<Strike>();
    readonly Stopwatch clock;
    readonly Paint paint;
    readonly Settings pref;
    public readonly Motion Motion;

    IntPtr hook;
    Rectangle bounds;
    float dpi = 1;
    double raiseTime, lastDraw;

    [DllImport("user32")] static extern short GetAsyncKeyState(int key);
    public bool Working { get { return hook != IntPtr.Zero; } }

    public Desktop(Paint renderer, Settings settings, Stopwatch watch) {
        clock = watch;
        paint = renderer;
        pref = settings;
        Motion = new Motion(pref);
        handler = OnMouse;
        Enable(true);
    }

    public void Enable(bool running) {
        if (running) {
            if (!Working) hook = Win.SetWindowsHookEx(14, handler, Win.GetModuleHandle(null), 0);
            bounds = Rectangle.Empty;
            lastDraw = -1;
            raiseTime = 0;
        } else {
            if (Working) Win.UnhookWindowsHookEx(hook);
            hook = IntPtr.Zero;
            Clear();
        }
    }

    void Clear() {
        trailLayer.HideLayer();
        actor.HideLayer();
        foreach (var layer in visible.Values) { layer.HideLayer(); free.Push(layer); }
        visible.Clear();
        Motion.Reset();
        inputs.Clear();
    }

    // Only hooks Left Down/Up and Right Down — middle mouse button is 100% untouched!
    IntPtr OnMouse(int n, IntPtr msg, IntPtr data) {
        int id = msg.ToInt32();
        if (n >= 0 && (id == 0x201 || id == 0x202 || id == 0x204) && inputs.Count < 128) {
            var e = (Win.Mouse)Marshal.PtrToStructure(data, typeof(Win.Mouse));
            inputs.Enqueue(new Input { Point = e.pt, Kind = id, When = clock.Elapsed.TotalSeconds });
        }
        return Win.CallNextHookEx(hook, n, msg, data);
    }

    static int Bucket(int v, int max) {
        int b = ((v + 63) / 64) * 64;
        return Math.Max(64, Math.Min(b, max));
    }

    void DrawTrailLayer(double t, bool raise) {
        var dots = Motion.Trail;
        if (dots.Count == 0) {
            trailLayer.HideLayer();
            return;
        }
        float minX = float.MaxValue, minY = float.MaxValue, maxX = float.MinValue, maxY = float.MinValue;
        for (int i = 0; i < dots.Count; i++) {
            var d = dots[i];
            if (d.X < minX) minX = d.X;
            if (d.Y < minY) minY = d.Y;
            if (d.X > maxX) maxX = d.X;
            if (d.Y > maxY) maxY = d.Y;
        }
        int pad = (int)Math.Ceiling(16 * Motion.Scale);
        int left = (int)Math.Floor(minX) - pad;
        int top = (int)Math.Floor(minY) - pad;
        int needW = (int)Math.Ceiling(maxX - left) + pad;
        int needH = (int)Math.Ceiling(maxY - top) + pad;
        int maxW = Math.Max(1280, bounds.Width > 0 ? bounds.Width : 1920);
        int maxH = Math.Max(720, bounds.Height > 0 ? bounds.Height : 1080);
        int w = Bucket(needW, maxW);
        int h = Bucket(needH, maxH);
        // If trail spans wider than monitor cap, anchor around the sleigh's recent end
        if (needW > maxW) left = (int)Math.Round(Motion.Pos.X) - maxW / 2;
        if (needH > maxH) top = (int)Math.Round(Motion.Pos.Y) - maxH / 2;

        var g = trailLayer.BeginRect(w, h);
        paint.Trail(g, dots, left, top, t);
        trailLayer.PresentTopLeft(new Point(left, top), 1, raise);
    }

    public void Tick() {
        double t = clock.Elapsed.TotalSeconds;
        var info = new Win.CursorInfo { size = Marshal.SizeOf(typeof(Win.CursorInfo)) };
        if (!Win.GetCursorInfo(ref info) || (info.flags & 1) == 0) { Clear(); return; }
        Point p = info.pt;
        if (!bounds.Contains(p)) { bounds = Screen.FromPoint(p).Bounds; dpi = Win.Scale(p); }
        bool raise = t >= raiseTime || inputs.Count > 0;
        if (raise) raiseTime = t + .5;

        while (inputs.Count > 0) {
            Input e = inputs.Dequeue();
            if (e.Kind == 0x201) Motion.Down(e.Point, e.When);
            else {
                var b = bounds.Contains(e.Point) ? bounds : Screen.FromPoint(e.Point).Bounds;
                float s = bounds.Contains(e.Point) ? dpi : Win.Scale(e.Point);
                if (e.Kind == 0x202) Motion.Up(e.Point, e.When, b, s);
                else Motion.Right(e.Point, e.When, b, s);
            }
        }

        if (Motion.Held && t - Motion.HoldStart > .35 && (GetAsyncKeyState(1) & 0x8000) == 0) Motion.Held = false;
        Motion.Step(p, t, bounds, dpi);

        // Always update smooth trail + sleigh actor
        if (raise || Motion.Action != null || Motion.Held || Motion.Run > .01f || Motion.Trail.Count > 0 || t - lastDraw >= .033) {
            DrawTrailLayer(t, raise);
            int half = (int)Math.Ceiling(118 * Motion.Scale);
            var g = actor.Begin(half);
            paint.Actor(g, Motion, half, half + 10 * Motion.Scale, (float)t, Motion.Scale);
            actor.Present(new Point((int)Math.Round(Motion.Pos.X), (int)Math.Round(Motion.Pos.Y - 10 * Motion.Scale)), 1, raise);
            lastDraw = t;
        }

        retired.Clear();
        foreach (var pair in visible) if (!Motion.Hits.Contains(pair.Key)) retired.Add(pair.Key);
        foreach (var h in retired) {
            var l = visible[h];
            l.HideLayer();
            free.Push(l);
            visible.Remove(h);
        }

        foreach (var h in Motion.Hits) {
            Layer l;
            if (!visible.TryGetValue(h, out l)) {
                l = free.Count == 0 ? new Layer() : free.Pop();
                visible.Add(h, l);
            }
            float age = (float)(t - h.Start) - h.Impact;
            if (age > .82f && (!h.Text || !pref.Labels)) { l.HideLayer(); continue; }
            int half = (int)Math.Ceiling((h.Kind == Move.Burst ? 168 : 138) * h.Scale);
            var g = l.Begin(half);
            paint.Hit(g, h, half, half, t, pref, h.Scale);
            l.Present(h.Target, 1, raise || age < .20f);
        }
    }

    public void Dispose() {
        Enable(false);
        trailLayer.Dispose();
        actor.Dispose();
        foreach (var l in free) l.Dispose();
    }
}
}
