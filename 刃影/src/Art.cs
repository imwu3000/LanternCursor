using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;

namespace Kage {
static partial class Art {
    public static Color C(int rgb, int alpha = 255) { return Color.FromArgb(alpha,(rgb>>16)&255,(rgb>>8)&255,rgb&255); }
    public static Bitmap Canvas(int w, int h) { return new Bitmap(w,h,PixelFormat.Format32bppPArgb); }
    public static void Quality(Graphics g) {
        g.SmoothingMode=SmoothingMode.AntiAlias;
        g.InterpolationMode=InterpolationMode.HighQualityBilinear;
        g.PixelOffsetMode=PixelOffsetMode.HighQuality;
        g.TextRenderingHint=System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
    }
    public static GraphicsPath Round(float x,float y,float w,float h,float r) {
        var p=new GraphicsPath(); float d=r*2;
        p.AddArc(x,y,d,d,180,90); p.AddArc(x+w-d,y,d,d,270,90);
        p.AddArc(x+w-d,y+h-d,d,d,0,90); p.AddArc(x,y+h-d,d,d,90,90);
        p.CloseFigure(); return p;
    }
    public static void Box(Graphics g,Color color,float x,float y,float w,float h,float r) {
        using(var b=new SolidBrush(color)) using(var p=Round(x,y,w,h,r)) g.FillPath(b,p);
    }
    public static void Oval(Graphics g,Color color,float x,float y,float w,float h) {
        using(var b=new SolidBrush(color)) g.FillEllipse(b,x,y,w,h);
    }
    public static Pen Stroke(Color c,float width) {
        return new Pen(c,width){StartCap=LineCap.Round,EndCap=LineCap.Round,LineJoin=LineJoin.Round};
    }
    public static void Line(Graphics g,Color c,float width,float x,float y,float xx,float yy) {
        using(var p=Stroke(c,width))g.DrawLine(p,x,y,xx,yy);
    }
    public static void Star(Graphics g, Color c,float x,float y,float r) {
        using(var b=new SolidBrush(c))g.FillPolygon(b,new PointF[]{
            new PointF(x,y-r),new PointF(x+r*.23f,y-r*.22f),new PointF(x+r*.8f,y),new PointF(x+r*.23f,y+r*.22f),
            new PointF(x,y+r),new PointF(x-r*.23f,y+r*.22f),new PointF(x-r*.8f,y),new PointF(x-r*.23f,y-r*.22f)});
    }

    // Premultiplied falloff with a soft edge so the desktop stays legible.
    public static Bitmap Glow(int side,int hot,int cool,double strength,double power) {
        Bitmap bm=Canvas(side,side);
        int[] data=new int[side*side];
        for(int y=0;y<side;y++) for(int x=0;x<side;x++) {
            double dx=(2*x+1.0)/side-1,dy=(2*y+1.0)/side-1;
            double t=Math.Min(1, Math.Sqrt(dx*dx+dy*dy));
            double a=strength*Math.Pow(1-t*t,power);
            int v=(int)(255*a)<<24;
            for(int shift=0;shift<=16;shift+=8)
                v|=(int)(a*(((hot>>shift)&255)*(1-t)+((cool>>shift)&255)*t))<<shift;
            data[y*side+x]=v;
        }
        BitmapData d=bm.LockBits(new Rectangle(0,0,side,side),ImageLockMode.WriteOnly,PixelFormat.Format32bppPArgb);
        Marshal.Copy(data,0,d.Scan0,data.Length); bm.UnlockBits(d);
        return bm;
    }
    public static void Pointer(Graphics g,float x,float y,float scale) {
        var s=g.Save();g.TranslateTransform(x,y);g.ScaleTransform(scale,scale);
        var points=new PointF[]{new PointF(0,0),new PointF(.5f,20),new PointF(5.5f,15),new PointF(9.7f,24),new PointF(14,22),new PointF(9.8f,13.6f),new PointF(17,13.6f)};
        using(var edge=Stroke(C(0x151522),3))g.DrawPolygon(edge,points);
        g.FillPolygon(Brushes.White,points);g.Restore(s);
    }
}
}

