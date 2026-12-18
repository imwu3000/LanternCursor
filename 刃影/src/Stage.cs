using System;
using System.Drawing;
using System.Drawing.Drawing2D;
namespace Kage {
static class Stage {
    static void Gate(Graphics g,float x,float y,float s,int color) {
        var state=g.Save();g.TranslateTransform(x,y);g.ScaleTransform(s,s);
        for(int i=-1;i<=1;i+=2){
            Art.Line(g,Art.C(color),6,i*24,0,i*21,-65);
            Art.Line(g,Art.C(color),9,i*24,0,i*23,-9);
        }
        Art.Line(g,Art.C(color),5,-32,-49,32,-49);
        Art.Line(g,Art.C(color),6,0,-49,0,-63);
        Art.Curve(g,color,7,-42,-68,-25,-62,25,-62,42,-68);
        Art.Curve(g,0x131226,4,-44,-72,-28,-66,28,-66,44,-72);
        g.Restore(state);
    }
    public static Bitmap Create(int width,int height){
        var bm=Art.Canvas(width,height);
        using(var g=Graphics.FromImage(bm)){
            Art.Quality(g);g.ScaleTransform(width/480f,height/224f);
            using(var sky=new LinearGradientBrush(new Point(0,0),new Point(0,224),Color.Black,Color.White)){
                sky.InterpolationColors=new ColorBlend{Positions=new[]{0f,.33f,.63f,1f},Colors=new[]{Art.C(0x191631),Art.C(0x70304e),Art.C(0xf67666),Art.C(0x181025)}};
                g.FillRectangle(sky,0,0,480,224);
            }
            var rng=new Random(42);
            for(int i=0;i<125;i++)Art.Oval(g,Art.C(0xffccac,rng.Next(20,200)),rng.Next(480),rng.Next(130),1,1);
            using(var glow=Art.Glow(260,0xffbb71,0xf32647,.7,2.7))g.DrawImage(glow,215,-70,300,300);
            Art.Oval(g,Art.C(0xffc388),325,38,80,80);
            Art.Oval(g,Art.C(0xffe4b1),327,39,77,77);
            for(int i=0;i<16;i++){
                int x=rng.Next(490),y=rng.Next(39,114);
                Art.Oval(g,Art.C(0x962b49,rng.Next(36,92)),x-60,y,rng.Next(75,210),rng.Next(1,4));
            }
            for(int i=0;i<3;i++){
                float v=0;var pts=new PointF[64];
                for(int j=0;j<61;j++){
                    v=v*.78f+rng.Next(-4,5);
                    float h=(i==0?36:19)*(float)Math.Abs(Math.Cos(j*.079+.85*i));
                    pts[j]=new PointF(j*8,123+17*i-h+v);
                }
                pts[61]=new PointF(480,175);pts[62]=new PointF(0,175);pts[63]=pts[0];
                using(var b=new SolidBrush(Art.C(new[]{0x963950,0x602941,0x3d1e37}[i])))g.FillPolygon(b,pts);
            }
            int dark=0x19152b;
            for(int i=0;i<6;i++){
                float y=78+i*12,half=14+i*3;
                Art.Box(g,Art.C(0x321a32),70-half*.6f,y,half*1.2f,15,1);
                Art.Poly(g,0x321a32,0,70,y-9,70+half*.6f,y-2,70+half,y-3,70+half*.7f,y+2,70-half*.7f,y+2,70-half,y-3,70-half*.6f,y-2);
                for(int j=-1;j<=1;j++)Art.Box(g,Art.C(0xe78259),70+j*5,y+3,1.8f,3,0.5f);
            }
            Art.Line(g,Art.C(0x321a32),1.8f,70,57,70,79);
            for(int j=0;j<91;j++){
                float x=rng.Next(480),h=rng.Next(5,35);
                Art.Poly(g,0x311a34,0,x,164-h,x+4,164,x-4,164);
            }
            Gate(g,392,165,1.34f,0x2c1529);
            for(int j=0;j<2;j++){
                var s=g.Save();
                if(j==1){g.TranslateTransform(480,0);g.ScaleTransform(-1,1);}
                Art.Curve(g,dark,10,-12,159,15,100,-24,45,40,0);
                Art.Curve(g,dark,4,5,68,20,25,47,56,93,6);
                for(int i=0;i<180;i++){
                    float x=rng.Next(127),y=rng.Next(-10,41)-x*.23f;
                    Art.Oval(g,Art.C(i%7==0?0x64203e:dark),x,y,rng.Next(4,17),rng.Next(3,9));
                }
                g.Restore(s);
            }
            using(var b=new SolidBrush(Art.C(0x100f1e)))g.FillRectangle(b,0,164,480,60);
            for(int j=0;j<600;j++){
                int x=rng.Next(480),y=rng.Next(164,222);
                Art.Line(g,Art.C(0xff926d,rng.Next(8,36)),.7f,x,y,x+rng.Next(1,16),y);
            }
            Art.Line(g,Art.C(0x895067),1,0,164,480,164);
        }
        return bm;
    }
    public static void Petals(Graphics g,float t,float width,float height){
        var st=g.Save();g.ScaleTransform(width/480,height/224);
        for(int i=0;i<31;i++){
            float k=t*(9+i%5)+i*41;
            float x=(i*91+t*16+10*Art.Sin(k*.07))%490,y=k%196;
            var s=g.Save();g.TranslateTransform(x,y);g.RotateTransform(k*3);
            Art.Oval(g,Art.C(i%3==0?0xffcaa3:0xff6472,180),-2,-1,3+i%5,1.3f+Math.Abs(Art.Cos(k*.27f))*1.7f);
            g.Restore(s);
        }
        g.Restore(st);
    }
}
}
