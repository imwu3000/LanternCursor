#if TEST
using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using System.IO;
using System.Threading;
namespace Lantern {
static partial class Tests {
    public static void Run(string[] args) {
        if(args[0]=="lens"){TestLens();return;}
        if(args[0]=="middle"){TestMiddle();return;}
        if(args[0]=="live"){Live();return;}
        if(args[0]=="video"){Video();return;}
        using(var panel=new Controls(true))
        using(var bm=Art.Canvas(panel.ClientSize.Width,panel.ClientSize.Height))
        using(var g=Graphics.FromImage(bm)){
            panel.Render(g,1);bm.Save("build/panel.png");
        }
        using(var bm=Art.Canvas(900,340))
        using(var bg=Scene.Create(900,340))
        using(var g=Graphics.FromImage(bm))
        using(var art=new Painter(new Options())){
            Art.Quality(g);g.DrawImageUnscaled(bg,0,0);
            for(int i=0;i<3;i++){
                int x=150+i*300;
                art.DrawLamp(g,x,150,1,.34f-i*.35f,0,1.55f,1,0);
                Painter.Ripple(g,(Hit)i,x,150,.19f,1.55f,new Rectangle(0,0,900,340),new Point(x,150));
                Art.Pointer(g,x,150,1.55f);
            }
            bm.Save("build/preview.png");
        }
        using(var lamp=Art.Lamp())
        using(var bm=Art.Canvas(256,256))
        using(var glow=Art.Glow(256,0xffec58,0xf7690d,.97,1.3))
        using(var g=Graphics.FromImage(bm)){
            Art.Quality(g);g.DrawImageUnscaled(glow,0,0);
            g.TranslateTransform(128,16);g.ScaleTransform(2.38f,2.38f);
            g.DrawImage(lamp,-36,-4,72,104);Art.Flame(g,0);
            bm.Save("build/icon.png");
        }
    }
    static partial void Live();
    static partial void Video();
}
}
#endif
