using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;

namespace Lantern {
static class Art {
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
    static LinearGradientBrush Brass(float half) {
        var b=new LinearGradientBrush(new PointF(-half,0),new PointF(half,0),Color.Black,Color.White);
        b.InterpolationColors=new ColorBlend{
            Colors=new[]{C(0x2a1615),C(0xa45a25),C(0xffdf86),C(0xc68436),C(0x60311b),C(0x301b1b),C(0xe79b40)},
            Positions=new[]{0f,.13f,.26f,.42f,.66f,.86f,1f}};
        return b;
    }
    static void Band(Graphics g,float half,float y,float h) {
        using(var b=Brass(half))using(var path=Round(-half,y,2*half,h,h*.46f))using(var p=Stroke(C(0x201419),2.2f)) {
            g.FillPath(b,path); g.DrawPath(p,path);
            Line(g,C(0xffe694,205),1.3f,2-half,y+1.4f,half-2,y+1.4f);
        }
    }
    // Coordinates are relative to the suspension point on the bail.
    public static Bitmap Lamp() {
        Bitmap bm=Canvas(288,416);
        using(var g=Graphics.FromImage(bm)) {
            Quality(g);g.ScaleTransform(4,4);g.TranslateTransform(36,4);
            using(var handle=new GraphicsPath()) {
                handle.AddBezier(-20,39,-22,21,-13,1,0,1);
                handle.AddBezier(0,1,13,1,22,21,20,39);
                using(var p=Stroke(C(0x21141a),4.2f))g.DrawPath(p,handle);
                using(var p=Stroke(C(0xffc263),1.4f))g.DrawPath(p,handle);
            }
            using(var p=Stroke(C(0x2b1812),3))g.DrawEllipse(p,-4,11,8,10);
            using(var p=Stroke(C(0xf4aa4c),1.2f))g.DrawEllipse(p,-4,11,8,10);
            Band(g,10,19,12);
            for(int i=-6;i<=6;i+=4) Box(g,C(0x2a1815),i-1,22,2.5f,6,1);
            Band(g,12,17,5);
            using(var cap=new GraphicsPath()) using(var metal=Brass(22))using(var edge=Stroke(C(0x241513),2.5f)) {
                cap.AddBezier(-10,27,-12,31,-20,30,-22,37);
                cap.AddLine(-22,37,22,37);cap.AddBezier(22,37,19,30,13,31,10,27);
                cap.CloseFigure(); g.FillPath(metal,cap);g.DrawPath(edge,cap);
            }
            using(var glass=new GraphicsPath()) {
                glass.AddBezier(-15,39,-13,52,-24,60,-16,73);
                glass.AddBezier(-16,73,-11,82,11,82,16,73);
                glass.AddBezier(16,73,24,60,13,52,15,39);glass.CloseFigure();
                using(var b=new PathGradientBrush(glass)) {
                    b.CenterPoint=new PointF(0,63);b.CenterColor=C(0xffffdd);b.SurroundColors=new[]{C(0xe34a09)};
                    b.InterpolationColors=new ColorBlend{Colors=new[]{C(0xe96513),C(0xffb118),C(0xffef61),C(0xffffea)},Positions=new[]{0f,.24f,.65f,1f}};
                    g.FillPath(b,glass);
                }
                using(var p=Stroke(C(0x512313),2.7f))g.DrawPath(p,glass);
                using(var p=Stroke(C(0xffea86),1.5f))g.DrawPath(p,glass);
            }
            using(var p=Stroke(C(0xfffbc6,235),2.8f))g.DrawBezier(p,-11,46,-11,53,-17,60,-14,66);
            Line(g,C(0xffed85),1.8f,11,48,14,60);
            Band(g,8,71,6); Band(g,12,75,6);
            for(int side=-1;side<=1;side+=2) {
                GraphicsState s=g.Save();g.ScaleTransform(side,1);
                using(var bar=new GraphicsPath()) {
                    bar.AddBezier(17,38,28,39,25,47,26,61);
                    bar.AddBezier(26,61,27,77,22,74,16,83);
                    using(var p=Stroke(C(0x271516),8.5f))g.DrawPath(p,bar);
                    using(var p=Stroke(C(0x975022),4f))g.DrawPath(p,bar);
                    g.TranslateTransform(-1.4f,0);
                    using(var p=Stroke(C(0xffcb64),1.8f))g.DrawPath(p,bar);
                    g.TranslateTransform(1.4f,0);
                }
                using(var p=Stroke(C(0x66330e),2f))g.DrawBezier(p,22,52,14,55,15,68,-19,75);
                using(var p=Stroke(C(0xffd366),.9f))g.DrawBezier(p,22,51,14,54,15,67,-19,74);
                g.Restore(s);
            }
            Band(g,23,35,6);
            Band(g,18,78,6);
            Band(g,22,82,10);
            Band(g,24,89,6);
            Oval(g,C(0x2a1714),-5,82,10,9); Oval(g,C(0xfeb747),-3,83,6,5);
            Line(g,C(0x642e18),1.2f,-1,87,1,84);
        }
        return bm;
    }
    public static void Flame(Graphics g,float t) {
        float x=2.4f*(float)Math.Sin(t*6)+1.5f*(float)Math.Cos(t*11);
        float y=47+1.7f*(float)Math.Sin(t*8);
        using(var path=new GraphicsPath())using(var b=new LinearGradientBrush(new Point(0,44),new Point(0,72),C(0xfff688),C(0xffffff))) {
            path.AddBezier(0,71,-14,68,-1,58,x,y);
            path.AddBezier(x,y,x+1,56,14,68,0,71);
            g.FillPath(b,path);
        }
    }
    public static void Pointer(Graphics g,float x,float y,float scale) {
        var s=g.Save();g.TranslateTransform(x,y);g.ScaleTransform(scale,scale);
        var points=new PointF[]{new PointF(0,0),new PointF(.5f,20),new PointF(5.5f,15),new PointF(9.7f,24),new PointF(14,22),new PointF(9.8f,13.6f),new PointF(17,13.6f)};
        using(var edge=Stroke(C(0x151522),3))g.DrawPolygon(edge,points);
        g.FillPolygon(Brushes.White,points);g.Restore(s);
    }
}
}
