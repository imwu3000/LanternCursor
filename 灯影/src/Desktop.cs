using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using System.Windows.Forms;
namespace Lantern {
static class Win {
    public delegate IntPtr MouseProc(int n,IntPtr msg,IntPtr data);
    [StructLayout(LayoutKind.Sequential)] public struct Mouse {public Point pt;public uint data,flags,time;public IntPtr extra;}
    [StructLayout(LayoutKind.Sequential)] public struct CursorInfo {public int size,flags;public IntPtr cursor;public Point pt;}
    [StructLayout(LayoutKind.Sequential)] public struct Blend {public byte op,flags,alpha,format;}
    [StructLayout(LayoutKind.Sequential)] public struct Header {
        public int size,width,height; public short planes,bits; public int compression,bytes,xres,yres,colors,important;
    }
    [DllImport("user32")] public static extern bool SetProcessDpiAwarenessContext(IntPtr mode);
    [DllImport("user32")] public static extern bool SetProcessDPIAware();
    [DllImport("user32")] public static extern IntPtr MonitorFromPoint(Point p,int flags);
    [DllImport("shcore")] public static extern int GetDpiForMonitor(IntPtr m,int type,out uint x,out uint y);
    [DllImport("user32")] public static extern bool GetCursorInfo(ref CursorInfo info);
    [DllImport("user32")] public static extern bool ShowWindow(IntPtr hwnd,int mode);
    [DllImport("user32")] public static extern bool SetWindowPos(IntPtr h,IntPtr after,int x,int y,int w,int height,uint flags);
    [DllImport("user32",SetLastError=true)] public static extern bool UpdateLayeredWindow(IntPtr h,IntPtr screen,ref Point pos,ref Size sz,IntPtr dc,ref Point src,uint key,ref Blend blend,int flags);
    [DllImport("gdi32")] public static extern IntPtr CreateCompatibleDC(IntPtr src);
    [DllImport("gdi32")] public static extern IntPtr CreateDIBSection(IntPtr dc,ref Header info,int use,out IntPtr bits,IntPtr section,int offset);
    [DllImport("gdi32")] public static extern IntPtr SelectObject(IntPtr dc,IntPtr value);
    [DllImport("gdi32")] public static extern bool DeleteObject(IntPtr o);
    [DllImport("gdi32")] public static extern bool DeleteDC(IntPtr dc);
    [DllImport("kernel32",CharSet=CharSet.Unicode)] public static extern IntPtr GetModuleHandle(string name);
    [DllImport("user32", SetLastError=true)] public static extern IntPtr SetWindowsHookEx(int id,MouseProc proc,IntPtr module,int thread);
    [DllImport("user32")] public static extern IntPtr CallNextHookEx(IntPtr hook,int n,IntPtr msg,IntPtr data);
    [DllImport("user32")] public static extern bool UnhookWindowsHookEx(IntPtr hook);
    [DllImport("user32")] public static extern bool RegisterHotKey(IntPtr window,int id,uint mods,uint key);
    [DllImport("user32")] public static extern bool UnregisterHotKey(IntPtr window,int id);
    [DllImport("user32",CharSet=CharSet.Unicode)] public static extern uint RegisterWindowMessage(string name);
    [DllImport("user32")] public static extern bool PostMessage(IntPtr window,uint msg,IntPtr w,IntPtr l);
    [DllImport("user32")] public static extern bool ReleaseCapture();
    [DllImport("user32")] public static extern IntPtr SendMessage(IntPtr h,int msg,IntPtr w,IntPtr l);
    [DllImport("dwmapi")] public static extern int DwmSetWindowAttribute(IntPtr hwnd,int which,ref int value,int size);
    public static float Scale(Point p) {
        uint x,y;
        try { if(GetDpiForMonitor(MonitorFromPoint(p,2),0,out x,out y)==0)return Math.Min(x/96f,4); }
        catch(EntryPointNotFoundException){}catch(DllNotFoundException){}
        return 1;
    }
}
sealed class Layer:NativeWindow,IDisposable {
    IntPtr dc,dib,old;
    Bitmap bitmap;Graphics graphics;
    public int Half;
    bool visible;
    public Layer() {
        CreateHandle(new CreateParams{Caption="灯影",Style=unchecked((int)0x80000000),
            ExStyle=0x80000|0x20|0x80|0x08000000|8});
        dc=Win.CreateCompatibleDC(IntPtr.Zero);
    }
    protected override void WndProc(ref Message m) {
        if(m.Msg==0x84){m.Result=new IntPtr(-1);return;}
        base.WndProc(ref m);
    }
    void Release(){
        if(bitmap==null)return;
        graphics.Dispose(); bitmap.Dispose(); bitmap=null;
        Win.SelectObject(dc,old);Win.DeleteObject(dib);
    }
    public Graphics Begin(int half) {
        if(Half!=half){
            Release();Half=half;int side=2*half;
            var h=new Win.Header{size=40,width=side,height=-side,planes=1,bits=32};
            IntPtr bits;dib=Win.CreateDIBSection(dc,ref h,0,out bits,IntPtr.Zero,0);
            if(dib==IntPtr.Zero)throw new Win32Exception();
            old=Win.SelectObject(dc,dib);
            bitmap=new Bitmap(side,side,side*4,PixelFormat.Format32bppPArgb,bits);
            graphics=Graphics.FromImage(bitmap);Art.Quality(graphics);
        }
        graphics.Clear(Color.Transparent);return graphics;
    }
    public void Present(Point point,float alpha,bool raise) {
        graphics.Flush();
        var dest=new Point(point.X-Half,point.Y-Half);var src=Point.Empty;
        var sz=bitmap.Size;var mix=new Win.Blend{alpha=(byte)(255*alpha),format=1};
        if(!Win.UpdateLayeredWindow(Handle,IntPtr.Zero,ref dest,ref sz,dc,ref src,0,ref mix,2)){HideLayer();return;}
        if(!visible||raise)Win.SetWindowPos(Handle,new IntPtr(-1),0,0,0,0,0x53);
        visible=true;
    }
    public void HideLayer(){if(visible)Win.ShowWindow(Handle,0);visible=false;}
    public void Dispose(){HideLayer();Release();Win.DeleteDC(dc);DestroyHandle();}
}
sealed class Desktop:IDisposable {
    class Flash {
        public Layer Surface;
        public Point Origin;
        public Rectangle Bounds;
        public double Started;
        public Hit Kind;
        public float Scale;
        public Flash(){Surface=new Layer();}
    }
    readonly List<Flash> active=new List<Flash>();
    readonly Stack<Flash> pool=new Stack<Flash>();
    readonly Queue<Win.Mouse> queue=new Queue<Win.Mouse>();
    readonly Swing swing=new Swing();
    readonly Clicks clicks=new Clicks();
    readonly MiddleButton middle=new MiddleButton();
    Lens lens;
    public bool Zoomed {get;private set;}
    public event Action LensFailed;
    readonly Layer lamp=new Layer();
    readonly Win.MouseProc proc;
    readonly Painter painter;
    readonly Options pref;
    IntPtr hook;
    Point previous;
    Rectangle bounds;
    double lastDraw=-1,raiseTime;
    float scale;
    public bool Working {get{return hook!=IntPtr.Zero;}}
    public Desktop(Painter art) {painter=art;pref=art.Pref;proc=OnMouse;Refresh();}
    public void Refresh() {
        if(pref.Enabled && (pref.Clicks||pref.MiddleZoom)) {
            if(!Working)hook=Win.SetWindowsHookEx(14,proc,Win.GetModuleHandle(null),0);
        }else {
            if(Working)Win.UnhookWindowsHookEx(hook);
            hook=IntPtr.Zero;
        }
        if(!pref.Enabled||!pref.Clicks){
            queue.Clear();clicks.Reset();
            while(active.Count>0)Retire(0);
        }
        if(!pref.Enabled||!pref.MiddleZoom){middle.Reset();CloseLens();}
        if(!pref.Enabled||!pref.Lamps){lamp.HideLayer();swing.Reset();}
        lastDraw=-1;bounds=Rectangle.Empty;
    }
    IntPtr OnMouse(int n,IntPtr msg,IntPtr data) {
        int id=msg.ToInt32();
        if(n>=0 && pref.MiddleZoom && (id==0x207||id==0x208)){
            var e=(Win.Mouse)Marshal.PtrToStructure(data,typeof(Win.Mouse));
            if(middle.Handle(id,e))return new IntPtr(1);
        }
        if(n>=0 && (id==0x201||id==0x204)) {
            middle.CancelPair();
            if(!pref.Clicks)return Win.CallNextHookEx(hook,n,msg,data);
            var mouse=(Win.Mouse)Marshal.PtrToStructure(data,typeof(Win.Mouse));
            mouse.data=(uint)msg.ToInt32();
            if(queue.Count<64)queue.Enqueue(mouse);
        }
        return Win.CallNextHookEx(hook,n,msg,data);
    }
    void CloseLens(){
        if(lens!=null){lens.Dispose();lens=null;}
        Zoomed=false;lastDraw=-1;
    }
    void FailLens(){
        CloseLens();
        if(LensFailed!=null)LensFailed();
    }
    bool FilterLens(){
        var exclude=new List<IntPtr>();
        foreach(var f in active)exclude.Add(f.Surface.Handle);
        foreach(var f in pool)exclude.Add(f.Surface.Handle);
        return lens.Filter(exclude.ToArray());
    }
    public void ToggleLens(){
        if(Zoomed){CloseLens();return;}
        if(!pref.Enabled||!pref.MiddleZoom)return;
        lens=new Lens();
        if(!lens.Start()||!FilterLens()){FailLens();return;}
        lamp.HideLayer();swing.Reset();Zoomed=true;
    }
    void Retire(int i){Flash f=active[i];active.RemoveAt(i);f.Surface.HideLayer();pool.Push(f);}
    public void AddClick(Point pt,bool right,uint ms,double t) {
        var hit=clicks.Down(pt,right,ms);
        if(hit==Hit.Double && active.Count>0 && active[active.Count-1].Kind==Hit.Single)Retire(active.Count-1);
        if(active.Count>=7)Retire(0);
        var f=pool.Count==0?new Flash():pool.Pop();
        f.Origin=pt;f.Started=t;f.Kind=hit;f.Scale=Win.Scale(pt);f.Bounds=Screen.FromPoint(pt).Bounds;
        active.Add(f);
    }
    public int Active {get{return active.Count;}}
    public Hit Latest {get{return active[active.Count-1].Kind;}}
    public void Tick(double t) {
        if(!pref.Enabled)return;
        middle.Tick();
        if(middle.Toggle){middle.Toggle=false;clicks.Reset();ToggleLens();}
        while(queue.Count>0){var m=queue.Dequeue();AddClick(m.pt,m.data==0x204,m.time,t);}
        bool raise=t>=raiseTime || (active.Count>0 && t-active[active.Count-1].Started<.14);if(raise)raiseTime=t+.5;
        if(pref.Lamps||Zoomed){
            var info=new Win.CursorInfo{size=Marshal.SizeOf(typeof(Win.CursorInfo))};
            if(!Win.GetCursorInfo(ref info)||(info.flags&1)==0){lamp.HideLayer();if(Zoomed)lens.HideLens();swing.Reset();lastDraw=-1;}
            else {
                Point pt=info.pt;
                if(!bounds.Contains(pt)){bounds=Screen.FromPoint(pt).Bounds;scale=Win.Scale(pt);}
                if(Zoomed){
                    if(!lens.Draw(pt,bounds,scale,pref.Zoom,raise))FailLens();
                }else{
                    swing.Tick(pt,t,scale);
                    bool idle=pt==previous && Math.Abs(swing.Angle)<.018 && Math.Abs(swing.Stretch)<.18;
                    if(!idle || t-lastDraw>.049 || raise) {
                        lastDraw=t;previous=pt;
                        int half=(int)Math.Ceiling(Math.Max(pref.Radius*1.3+34*scale,(67+pref.Size*.65)*scale));
                        Graphics g=lamp.Begin(half);
                        float margin=47+pref.Size*.57f;
                        float lift=Math.Max(0,Math.Min(1,(margin+12-(bounds.Bottom-pt.Y)/scale)/36));
                        float side=Math.Max(-1,Math.Min(1,((bounds.Right-pt.X)/scale-65)/30));
                        painter.DrawLamp(g,half,half,(float)t,swing.Angle,swing.Stretch,scale,side,lift,(pt.X-bounds.Left)/scale,(bounds.Right-pt.X)/scale);
                        lamp.Present(pt,1,raise);
                    }
                }
            }
        }
        for(int i=0;i<active.Count;i++){
            var f=active[i];float age=(float)(t-f.Started);
            if(age>=1.02f){Retire(i--);continue;}
            int half=(int)Math.Ceiling(115*f.Scale);
            Graphics g=f.Surface.Begin(half);
            Painter.Ripple(g,f.Kind,half,half,age,f.Scale,f.Bounds,f.Origin);
            f.Surface.Present(f.Origin,Painter.Opacity(age),raise||Zoomed||age==0);
            if(Zoomed && age==0 && !FilterLens())FailLens();
        }
    }
    public void Dispose() {
        if(Working)Win.UnhookWindowsHookEx(hook);
        CloseLens();
        foreach(var f in active)f.Surface.Dispose();
        foreach(var f in pool)f.Surface.Dispose();
        lamp.Dispose();
    }
}
}
