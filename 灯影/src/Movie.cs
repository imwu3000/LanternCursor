#if TEST
using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Runtime.InteropServices;
namespace Lantern {
static partial class Tests {
    static float Ease(float v) {v=Math.Min(1,Math.Max(0,v));return v*v*(3-2*v);}
    static partial void Video() {
        const int width=960,height=408,fps=50;
        var bounds=new Rectangle(0,0,width,height);
        var swing=new Swing();
        using(var frame=Art.Canvas(width,height))
        using(var bg=Scene.Create(width,height))
        using(var label=Art.Canvas(width,height))
        using(var g=Graphics.FromImage(frame))
        using(var lg=Graphics.FromImage(label))
        using(var art=new Painter(new Options{Radius=135}))
        using(var stream=Console.OpenStandardOutput()){
            var pix=new byte[width*height*4];Art.Quality(g);Art.Quality(lg);
            const float scale=1.8f;
            for(int j=0;j<fps*8;j++){
                float t=(float)j/fps;
                float x=435-217*Ease(t/.77f)+251*Ease((t-2.04f)/.91f)+266*Ease((t-4.58f)/.91f)-300*Ease((t-6.91f)/1.09f);
                float y=193+19*(float)Math.Sin(x*.016)+8*(float)Math.Cos(x*.011);
                var p=new Point((int)x,(int)y);
                swing.Tick(p,t,scale);
                g.DrawImageUnscaled(bg,0,0);
                art.DrawLamp(g,x,y,t,swing.Angle,swing.Stretch,scale,1,0);
                float start=t<3.21f?1:t<3.42f?3.21f:t<5.74f?3.42f:5.74f;
                Hit hit=t<3.42f?Hit.Single:t<5.74f?Hit.Double:Hit.Right;
                float a=t-start;
                if(a>=0 && a<1.02f) {
                    lg.Clear(Color.Transparent);Painter.Ripple(lg,hit,x,y,a,scale,bounds,p);
                    using(var attr=new ImageAttributes()){
                        attr.SetColorMatrix(new ColorMatrix{Matrix33=Painter.Opacity(a)});
                        g.DrawImage(label,bounds,0,0,width,height,GraphicsUnit.Pixel,attr);
                    }
                }
                Art.Pointer(g,x,y,scale);
                var data=frame.LockBits(bounds,ImageLockMode.ReadOnly,PixelFormat.Format32bppPArgb);
                Marshal.Copy(data.Scan0,pix,0,pix.Length);frame.UnlockBits(data);
                stream.Write(pix,0,pix.Length);
            }
        }
    }
}
}
#endif
