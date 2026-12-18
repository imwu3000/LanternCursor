using System;
using System.Drawing;
using System.Globalization;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace Lantern {
// A click-through host for the native Windows magnifier. The rim is a separate
// layered window. Neither it nor the click indicators should be in the source.
sealed class Lens : NativeWindow, IDisposable {
    [StructLayout(LayoutKind.Sequential)]
    struct Rect {public int left,top,right,bottom;}
    [DllImport("Magnification")] static extern bool MagInitialize();
    [DllImport("Magnification")] static extern bool MagUninitialize();
    [DllImport("Magnification")] static extern bool MagSetWindowSource(IntPtr hwnd,Rect rect);
    [DllImport("Magnification")] static extern bool MagSetWindowTransform(IntPtr hwnd,float[] matrix);
    [DllImport("Magnification")] static extern bool MagSetWindowFilterList(IntPtr hwnd,int mode,int count,IntPtr[] windows);
    [DllImport("user32",CharSet=CharSet.Unicode)] static extern IntPtr CreateWindowEx(int ex,string cls,string text,int style,int x,int y,int w,int h,IntPtr parent,IntPtr menu,IntPtr instance,IntPtr param);
    [DllImport("user32")] static extern bool SetLayeredWindowAttributes(IntPtr hwnd,uint key,byte opacity,int flags);
    [DllImport("user32")] static extern int SetWindowRgn(IntPtr hwnd,IntPtr region,bool redraw);
    [DllImport("user32")] static extern bool InvalidateRect(IntPtr hwnd,IntPtr rect,bool erase);
    [DllImport("gdi32")] static extern IntPtr CreateEllipticRgn(int x,int y,int right,int bottom);
    IntPtr child;
    Layer rim;
    IntPtr[] excluded;
    bool initialized,visible;
    int radius,zoom;
    Point last;
    public static readonly int[] Factors={5,10,15,20,25};
    public static string Label(int value) {
        return (value/10f).ToString("0.#",CultureInfo.InvariantCulture)+"×";
    }
    public bool Start() {
        if(child!=IntPtr.Zero)return true;
        try {
            if(!MagInitialize())return false;
            initialized=true;
            CreateHandle(new CreateParams{Caption="灯影 · 局部放大",Style=unchecked((int)0x82000000),
                ExStyle=0x80000|0x20|0x80|0x08000000|8});
            if(!SetLayeredWindowAttributes(Handle,0,255,2))return false;
            child=CreateWindowEx(0,"Magnifier","",0x50000000,0,0,1,1,Handle,IntPtr.Zero,Win.GetModuleHandle(null),IntPtr.Zero);
            if(child==IntPtr.Zero)return false;
            rim=new Layer();
            return true;
        }catch(DllNotFoundException){return false;}
        catch(EntryPointNotFoundException){return false;}
        catch(System.ComponentModel.Win32Exception){return false;}
    }
    protected override void WndProc(ref Message m) {
        if(m.Msg==0x84){m.Result=new IntPtr(-1);return;}
        base.WndProc(ref m);
    }
    public bool Filter(IntPtr[] flashes) {
        // Windows already excludes the host. Reapply the filter when a
        // layered window first becomes visible so 0.5x cannot copy its rim.
        excluded=new IntPtr[flashes.Length+1];
        excluded[0]=rim.Handle;
        flashes.CopyTo(excluded,1);
        return ApplyFilter();
    }
    bool ApplyFilter(){
        return excluded==null || MagSetWindowFilterList(child,0,excluded.Length,excluded);
    }
    void PaintRim(float dpi) {
        int mid=radius+(int)Math.Ceiling(20*dpi);
        var g=rim.Begin(mid);
        var state=g.Save();
        g.TranslateTransform(mid,mid);
        g.ScaleTransform(dpi,dpi);
        float r=radius/dpi;
        using(var p=Art.Stroke(Art.C(0x171623,225),6))g.DrawEllipse(p,-r,-r,2*r,2*r);
        using(var p=Art.Stroke(Art.C(0xffc263),2.4f))g.DrawEllipse(p,-r,-r,2*r,2*r);
        using(var p=Art.Stroke(Art.C(0xffedba),1.5f))g.DrawArc(p,-r,-r,2*r,2*r,205,76);
        Art.Box(g,Art.C(0xffc263),-26,r-13,52,26,13);
        Art.Box(g,Art.C(0x171623),-24.5f,r-11.5f,49,23,11.5f);
        using(var f=new Font("Segoe UI",14,FontStyle.Bold,GraphicsUnit.Pixel))
        using(var fmt=new StringFormat{Alignment=StringAlignment.Center,LineAlignment=StringAlignment.Center})
        using(var b=new SolidBrush(Art.C(0xffda89)))
            g.DrawString(Label(zoom),f,b,0,r,fmt);
        g.Restore(state);
    }
    public bool Draw(Point point,Rectangle screen,float dpi,int factor,bool raise) {
        int r=Math.Min((int)Math.Round(172*dpi),Math.Min(screen.Width,screen.Height)/3);
        bool change=radius!=r || zoom!=factor;
        float scale=factor/10f;
        if(change){
            radius=r;zoom=factor;
            if(!MagSetWindowTransform(child,new float[]{scale,0,0,0,scale,0,0,0,1}))return false;
            Win.SetWindowPos(child,IntPtr.Zero,0,0,2*r,2*r,0x14);
            IntPtr circle=CreateEllipticRgn(0,0,2*r+1,2*r+1);
            if(SetWindowRgn(Handle,circle,false)==0){Win.DeleteObject(circle);return false;}
            PaintRim(dpi);
        }
        // Move the lens slightly inward at screen edges. Preserve a 1:1
        // correspondence between the cursor hotspot and the pixel beneath it.
        int edge=(int)(r*.61);
        Point center=new Point(Math.Max(screen.Left+edge,Math.Min(screen.Right-edge,point.X)),
                               Math.Max(screen.Top+edge,Math.Min(screen.Bottom-edge,point.Y)));
        int left=center.X-r,top=center.Y-r;
        int x=point.X-(int)Math.Round((point.X-left)/scale);
        int y=point.Y-(int)Math.Round((point.Y-top)/scale);
        int src=(int)Math.Ceiling(2*r/scale);
        if(!MagSetWindowSource(child,new Rect{left=x,top=y,right=x+src,bottom=y+src}))return false;
        if(change||!visible||center!=last||raise){
            Win.SetWindowPos(Handle,new IntPtr(-1),left,top,2*r,2*r,0x50);
            rim.Present(center,1,true);
            if((change||!visible) && !ApplyFilter())return false;
            last=center;visible=true;
        }
        InvalidateRect(child,IntPtr.Zero,false);
        return true;
    }
    public void HideLens(){
        if(!visible)return;
        rim.HideLayer();Win.ShowWindow(Handle,0);visible=false;
    }
    public void Dispose(){
        HideLens();
        if(rim!=null)rim.Dispose();
        if(Handle!=IntPtr.Zero)DestroyHandle();
        if(initialized)MagUninitialize();
    }
}
}
