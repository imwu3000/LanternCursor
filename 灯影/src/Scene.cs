using System;
using System.Drawing;
using System.Drawing.Drawing2D;
namespace Lantern {
static class Scene {
    static void Pine(Graphics g,Random rng,float x,float y,float h,Color color) {
        using(var b=new SolidBrush(color)){
            g.FillRectangle(b,x-h*.018f,y-h*.85f,h*.036f,h*.85f);
            for(int i=0;i<9;i++){
                float top=y-h+h*i*.086f,w=h*(.037f+.016f*i);
                g.FillPolygon(b,new[]{new PointF(x,top),new PointF(x-w,top+h*.21f),new PointF(x,top+h*.165f),new PointF(x+w*(float)(.84+rng.NextDouble()*.24),top+h*.205f)});
            }
        }
    }
    public static Bitmap Create(int width,int height) {
        Bitmap bm=Art.Canvas(width,height);
        using(Graphics g=Graphics.FromImage(bm)){
            Art.Quality(g);g.ScaleTransform(width/400f,height/170f);
            using(var sky=new LinearGradientBrush(new Point(0,0),new Point(0,170),Art.C(0x121934),Art.C(0x413b65))) {
                sky.InterpolationColors=new ColorBlend{Positions=new[]{0f,.37f,.67f,.72f,1f},Colors=new[]{Art.C(0x10162f),Art.C(0x283461),Art.C(0xa2666a),Art.C(0x3a416b),Art.C(0x131928)}};
                g.FillRectangle(sky,0,0,400,170);
            }
            var rng=new Random(21);
            for(int i=0;i<153;i++){
                float x=rng.Next(400),y=rng.Next(99),r=(float)rng.NextDouble()*1.45f+.45f;
                Art.Oval(g,Art.C(0xfff6df,rng.Next(60,230)),x,y,r,r);
            }
            foreach(var p in new[]{new Point(126,25),new Point(286,51),new Point(232,17),new Point(47,62),new Point(351,23)})
                Art.Star(g,Art.C(0xffefd1),p.X,p.Y,2.5f);
            using(var light=Art.Glow(240,0xffd988,0xf58668,.34,3))g.DrawImage(light,7,0,146,138);
            Art.Oval(g,Art.C(0xffe6a9),65,54,30,30);
            for(int i=0;i<3;i++){
                var points=new PointF[44];float y=0;
                for(int j=0;j<41;j++){
                    float x=j*10;y=y*.73f+rng.Next(-6,7);
                    float edge=Math.Abs(x-180)/220;
                    points[j]=new PointF(x,100+i*9-edge*(34-4*i)+y+(float)Math.Sin(x*.052+i*6.7)*8);
                }
                points[41]=new PointF(400,119+i*2);points[42]=new PointF(0,119+i*2);points[43]=points[0];
                using(var b=new SolidBrush(Art.C(new[]{0x55456a,0x323457,0x192745}[i])))g.FillPolygon(b,points);
            }
            for(int j=0;j<170;j++) {
                float y=rng.Next(124,170),x=rng.Next(400);
                Art.Line(g,Art.C(0x9c9cc4,rng.Next(15,65)),.65f,x,y,x+rng.Next(3,21),y);
            }
            for(int i=0;i<29;i++){
                float y=124+i*1.4f,sz=rng.Next(3,20),x=80+rng.Next(-11,11);
                Art.Line(g,Art.C(0xffc184,145-i*4),1,x-sz*.5f,y,x+sz*.5f,y);
            }
            for(int j=0;j<2;j++){
                var s=g.Save();if(j==1){g.TranslateTransform(400,0);g.ScaleTransform(-1,1);}
                Color ink=Art.C(0x0e182c);int foot=j==0?66:131;
                using(var b=new SolidBrush(ink))g.FillPolygon(b,new[]{new Point(0,102),new Point(foot,129),new Point(0,140)});
                for(int i=0;i<foot;i+=3)Pine(g,rng,i,113+15f*i/foot,rng.Next(10,45)*(1.08f-i/(float)foot),ink);
                for(int i=0;i<5;i++)Pine(g,rng,rng.Next(5,43),138,rng.Next(45,111),Art.C(0x0a1224));
                g.Restore(s);
            }
            using(var shade=new LinearGradientBrush(new Point(0,114),new Point(0,170),Art.C(0x0c1122,0),Art.C(0x090f1f,230)))g.FillRectangle(shade,0,115,400,55);
        }
        return bm;
    }
}
}
