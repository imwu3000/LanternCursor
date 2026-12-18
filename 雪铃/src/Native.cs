using System;
using System.ComponentModel;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace Santa {
static class Win {
    public delegate IntPtr MouseProc(int n, IntPtr msg, IntPtr data);
    [StructLayout(LayoutKind.Sequential)] public struct Mouse { public Point pt; public uint data, flags, time; public IntPtr extra; }
    [StructLayout(LayoutKind.Sequential)] public struct CursorInfo { public int size, flags; public IntPtr cursor; public Point pt; }
    [StructLayout(LayoutKind.Sequential)] public struct Blend { public byte op, flags, alpha, format; }
    [StructLayout(LayoutKind.Sequential)] public struct Header {
        public int size, width, height; public short planes, bits; public int compression, bytes, xres, yres, colors, important;
    }
    [DllImport("user32")] public static extern bool SetProcessDpiAwarenessContext(IntPtr mode);
    [DllImport("user32")] public static extern bool SetProcessDPIAware();
    [DllImport("user32")] public static extern IntPtr MonitorFromPoint(Point p, int flags);
    [DllImport("shcore")] public static extern int GetDpiForMonitor(IntPtr m, int type, out uint x, out uint y);
    [DllImport("user32")] public static extern bool GetCursorInfo(ref CursorInfo info);
    [DllImport("user32")] public static extern bool ShowWindow(IntPtr hwnd, int mode);
    [DllImport("user32")] public static extern bool SetWindowPos(IntPtr h, IntPtr after, int x, int y, int w, int height, uint flags);
    [DllImport("user32", SetLastError = true)] public static extern bool UpdateLayeredWindow(IntPtr h, IntPtr screen, ref Point pos, ref Size sz, IntPtr dc, ref Point src, uint key, ref Blend blend, int flags);
    [DllImport("gdi32")] public static extern IntPtr CreateCompatibleDC(IntPtr src);
    [DllImport("gdi32")] public static extern IntPtr CreateDIBSection(IntPtr dc, ref Header info, int use, out IntPtr bits, IntPtr section, int offset);
    [DllImport("gdi32")] public static extern IntPtr SelectObject(IntPtr dc, IntPtr value);
    [DllImport("gdi32")] public static extern bool DeleteObject(IntPtr o);
    [DllImport("gdi32")] public static extern bool DeleteDC(IntPtr dc);
    [DllImport("kernel32", CharSet = CharSet.Unicode)] public static extern IntPtr GetModuleHandle(string name);
    [DllImport("user32", SetLastError = true)] public static extern IntPtr SetWindowsHookEx(int id, MouseProc proc, IntPtr module, int thread);
    [DllImport("user32")] public static extern IntPtr CallNextHookEx(IntPtr hook, int n, IntPtr msg, IntPtr data);
    [DllImport("user32")] public static extern bool UnhookWindowsHookEx(IntPtr hook);
    [DllImport("user32")] public static extern bool RegisterHotKey(IntPtr window, int id, uint mods, uint key);
    [DllImport("user32")] public static extern bool UnregisterHotKey(IntPtr window, int id);
    [DllImport("user32", CharSet = CharSet.Unicode)] public static extern uint RegisterWindowMessage(string name);
    [DllImport("user32")] public static extern bool PostMessage(IntPtr window, uint msg, IntPtr w, IntPtr l);
    [DllImport("user32")] public static extern bool ReleaseCapture();
    [DllImport("user32")] public static extern IntPtr SendMessage(IntPtr h, int msg, IntPtr w, IntPtr l);
    [DllImport("dwmapi")] public static extern int DwmSetWindowAttribute(IntPtr hwnd, int which, ref int value, int size);

    public static float Scale(Point p) {
        uint x, y;
        try { if (GetDpiForMonitor(MonitorFromPoint(p, 2), 0, out x, out y) == 0) return Math.Min(x / 96f, 4); }
        catch (EntryPointNotFoundException) { }
        catch (DllNotFoundException) { }
        return 1;
    }
}

sealed class Layer : NativeWindow, IDisposable {
    IntPtr dc, dib, old;
    Bitmap bitmap;
    Graphics graphics;
    public int Width, Height;
    bool visible;

    public Layer() {
        CreateHandle(new CreateParams {
            Caption = "雪铃",
            Style = unchecked((int)0x80000000),
            ExStyle = 0x80000 | 0x20 | 0x80 | 0x08000000 | 8
        });
        dc = Win.CreateCompatibleDC(IntPtr.Zero);
    }

    protected override void WndProc(ref Message m) {
        if (m.Msg == 0x84) { m.Result = new IntPtr(-1); return; }
        base.WndProc(ref m);
    }

    void Release() {
        if (bitmap == null) return;
        graphics.Dispose();
        bitmap.Dispose();
        bitmap = null;
        Win.SelectObject(dc, old);
        Win.DeleteObject(dib);
    }

    public Graphics Begin(int half) {
        return BeginRect(half * 2, half * 2);
    }

    public Graphics BeginRect(int w, int h) {
        w = Math.Max(16, w);
        h = Math.Max(16, h);
        if (Width != w || Height != h) {
            Release();
            Width = w;
            Height = h;
            var hdr = new Win.Header { size = 40, width = w, height = -h, planes = 1, bits = 32 };
            IntPtr bits;
            dib = Win.CreateDIBSection(dc, ref hdr, 0, out bits, IntPtr.Zero, 0);
            if (dib == IntPtr.Zero) throw new Win32Exception();
            old = Win.SelectObject(dc, dib);
            bitmap = new Bitmap(w, h, w * 4, PixelFormat.Format32bppPArgb, bits);
            graphics = Graphics.FromImage(bitmap);
            Art.Quality(graphics);
        }
        graphics.Clear(Color.Transparent);
        return graphics;
    }

    public void Present(Point center, float alpha, bool raise) {
        PresentTopLeft(new Point(center.X - Width / 2, center.Y - Height / 2), alpha, raise);
    }

    public void PresentTopLeft(Point topLeft, float alpha, bool raise) {
        graphics.Flush();
        var dest = topLeft;
        var src = Point.Empty;
        var sz = bitmap.Size;
        var mix = new Win.Blend { alpha = (byte)(255 * alpha), format = 1 };
        if (!Win.UpdateLayeredWindow(Handle, IntPtr.Zero, ref dest, ref sz, dc, ref src, 0, ref mix, 2)) {
            HideLayer();
            return;
        }
        if (!visible || raise) Win.SetWindowPos(Handle, new IntPtr(-1), 0, 0, 0, 0, 0x53);
        visible = true;
    }

    public void HideLayer() {
        if (visible) Win.ShowWindow(Handle, 0);
        visible = false;
    }

    public void Dispose() {
        HideLayer();
        Release();
        Win.DeleteDC(dc);
        DestroyHandle();
    }
}
}
