#if TEST
using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Runtime.InteropServices;
namespace Kage {
static partial class Proof {
    public static void Run(string op){
        if(op=="video"){Movie();return;}
        if(op=="live"){Live();return;}
        PanelTest();
        using(var helm=Art.Helm(false))helm.Save("build/helm.png");
        using(var demo=Art.Canvas(1200,800))
        using(var g=Graphics.FromImage(demo))
        using(var paint=new Paint()){
            Art.Quality(g);g.Clear(Art.C(0x211c35));
            for(int i=0;i<9;i++){
                var st=g.Save();g.TranslateTransform(i%3*400,i/3*265);g.SetClip(new Rectangle(0,0,400,265));
                using(var b=new SolidBrush(Art.C(i%2==0?0x29223f:0xffe5c8)))g.FillRectangle(b,0,0,400,265);
                Point pt=new Point(265,131);Rectangle area=new Rectangle(0,0,400,265);
                var m=new Motion(new Settings());
                float scale=1.39f;
                m.Step(pt,0,area,scale);
                double time=.5;
                if(i>=1&&i<=4){
                    for(int j=1;j<=i;j++){
                        m.Down(pt,j);m.Up(pt,j+.07,area,scale);m.Step(pt,j+.18,area,scale);
                        m.Pref.Window=1150;
                    }
                    time=i+.216;
                }else if(i==5){m.Down(pt,0);time=1.26;}
                else if(i==6){m.Down(pt,0);m.Up(pt,1.4,area,scale);time=1.62;}
                else if(i==7||i==8){m.Right(pt,0,area,scale);time=i==7?.18:.36;}
                m.Step(pt,time,area,scale);
                paint.Frame(g,m,time);Art.Pointer(g,pt.X,pt.Y,1.1f);
                g.Restore(st);
            }
            demo.Save("build/poses.png");
        }
    }
    static partial void Movie();
    static partial void PanelTest();
    static partial void Live();
}
}
#endif

