using System;
using System.Drawing;
using System.Drawing.Drawing2D;
namespace Kage {
static partial class Art {
    public const int Ink=0x10101f,Gold=0xffc357,Red=0xf33941;
    public static float Sin(double a){return (float)Math.Sin(a);}
    public static float Cos(double a){return (float)Math.Cos(a);}
    public static float Clamp(float v,float lo=0,float hi=1){return Math.Min(hi,Math.Max(lo,v));}
    public static float Mix(float a,float b,float u){return a+(b-a)*u;}
    public static float Ease(float u){u=Clamp(u);return u*u*(3-2*u);}
    public static void Poly(Graphics g,int rgb,float edge,params float[] coords){
        var pts=new PointF[coords.Length/2];
        for(int i=0;i<pts.Length;i++)pts[i]=new PointF(coords[2*i],coords[2*i+1]);
        using(var b=new SolidBrush(C(rgb)))g.FillPolygon(b,pts);
        if(edge>0)using(var p=Stroke(C(Ink),edge))g.DrawPolygon(p,pts);
    }
    public static void Curve(Graphics g,int rgb,float width,float x,float y,float a,float b,float c,float d,float e,float f){
        using(var p=Stroke(C(rgb),width))g.DrawBezier(p,x,y,a,b,c,d,e,f);
    }
    // The helmet is cached at high resolution. Its tilt follows the shoulders.
    public static Bitmap Helm(bool hot) {
        var bm=Canvas(384,336);
        using(var g=Graphics.FromImage(bm)){
            Quality(g);g.ScaleTransform(6,6);g.TranslateTransform(30,35);
            Oval(g,C(Ink),-20,-21,41,39);
            using(var b=new LinearGradientBrush(new Point(-17,-20),new Point(9,1),C(0x7386ad),C(0x181c33)))g.FillEllipse(b,-18.5f,-19.5f,37,32);
            Curve(g,0xa6bfee,1.4f,-16,-10,-13,-17,-5,-19,0,-18);
            Curve(g,0x141528,2,-2,-18,-7,-15,-8,-7,-8,-3);
            Curve(g,0x141528,2,6,-18,3,-17,1,-9,1,-4);
            // Flared side plates, vermilion lacing and brass studs.
            for(int i=0;i<3;i++){
                float v=i*5;
                Poly(g,0x303752,2,-17,-4+v,-23-i*2,4+v,-4,8+v,0,-3+v);
                Line(g,C(0x7d94c5),1,-20-i*2,3+v,-9,5+v);
                Line(g,C(0xff5a44),1.9f,-16-i,1+v,-14-i,3+v);
                Oval(g,C(Gold),-20-i,1+v,2,2);
            }
            Poly(g,0x0b0a19,1.8f,-9,-3,20,-3,19,9,14,15,9,18,-3,16,-10,10);
            Poly(g,0x282d47,1,-8,5,6,9,14,7,19,6,16,13,10,17,0,14);
            Line(g,C(0x545c7d),1.3f,0,10,6,12);
            Line(g,C(0x545c7d),1,1,13,6,14.5f);
            int eye=hot?0xff883b:0x67faff;
            Poly(g,eye,0,-4,0,8,4,5,6,-1,5);
            Poly(g,eye,0,11,4,18,0,16,5,12,6);
            Line(g,Color.White,1,1,3.5f,5,4.4f);
            Line(g,Color.White,1,14,4,16,3);
            Poly(g,0x373d57,2,-20,-5,5,-10,20,-6,25,-2,12,0,-5,-2,-16,3);
            Line(g,C(0xd59a45),1.45f,-16,1,-5,-3);
            Line(g,C(0xffd274),1.35f,-5,-3,21,-2);
            // Asymmetric upturned crescent crest.
            using(var p=new GraphicsPath()){
                p.AddBezier(-17,-30,-13,-19,0,-16,6,-15);
                p.AddBezier(6,-15,15,-16,21,-20,26,-29);
                p.AddBezier(26,-29,24,-16,18,-10,6,-7);
                p.AddBezier(6,-7,-5,-9,-16,-15,-17,-30);
                using(var b=new LinearGradientBrush(new Point(0,-27),new Point(0,-7),C(0xfff7ac),C(0xff9b21)))g.FillPath(b,p);
                using(var pen=Stroke(C(Ink),1.6f))g.DrawPath(pen,p);
            }
            Curve(g,0xfff2ab,1.2f,-12,-20,-9,-16,0,-13,5,-13);
            Poly(g,0xffdb68,1.5f,6,-21,12,-12,6,-4,0,-12);
            Poly(g,0xdf3238,0,6,-17,9,-12,6,-8,3,-12);
            Oval(g,C(Gold),-13,-5,5,5);Oval(g,C(0x9e352e),-11.8f,-3.8f,2.6f,2.6f);
        }
        return bm;
    }
    static void Ribbon(Graphics g,float t,float velocity,float lift,int j){
        var pts=new PointF[36];
        for(int i=0;i<18;i++){
            float u=i/17f, x=-7-u*(j==0?51:41)*(1+.45f*velocity);
            float y=-1+u*(j*10-8-velocity*10+lift*8)+(3+4*u)*Sin(7*u-t*7+j*1.2);
            float w=(1-u*.75f)*(j==0?5:3.8f);
            pts[i]=new PointF(x,y-w);pts[35-i]=new PointF(x-(i==17?6:0),y+w);
        }
        using(var b=new SolidBrush(C(j==0?0xf53842:0xac1837)))g.FillPolygon(b,pts);
        using(var p=Stroke(C(0x470f2c),1.1f))g.DrawPolygon(p,pts);
        if(j==0)using(var p=Stroke(C(0xff8466),1.2f))g.DrawLines(p,new PointF[]{pts[3],pts[5],pts[7],pts[9],pts[11],pts[13],pts[15]});
    }
    static void Leg(Graphics g,float hip,float y,float foot,float lift,bool far) {
        float knee=Mix(hip,foot,.55f)+5+lift*.35f,ky=Mix(y,-lift,.5f)-2-lift*.16f;
        Line(g,C(Ink),13,hip,y,knee,ky);Line(g,C(Ink),10,knee,ky,foot,-lift-3);
        Line(g,C(far?0x212239:0x3f4468),9,hip,y,knee,ky);
        Line(g,C(0x35374f),6,knee,ky,foot,-lift-3);
        Line(g,C(0xd29958),1.6f,knee-2,ky+1,knee+2,ky+1);
        Box(g,C(Ink),foot-5,-lift-6,15,7,3);
        Line(g,C(0x8393b7),1.6f,foot-3,-lift-1,foot+7,-lift-1);
    }
    static void Arm(Graphics g,float sx,float sy,float hx,float hy,bool front) {
        float mx=(sx+hx)/2-3,my=(sy+hy)/2+6;
        Line(g,C(Ink),11,sx,sy,mx,my);Line(g,C(Ink),10,mx,my,hx,hy);
        Line(g,C(front?0x4b5172:0x282b47),7,sx,sy,mx,my);
        Line(g,C(0x363e5c),6,mx,my,hx,hy);
        Line(g,C(Gold),2,mx-1,my-2,mx+2,my+1);
        Oval(g,C(Ink),hx-5,hy-5,10,10);Oval(g,C(0x5b6383),hx-3.3f,hy-3.4f,6,5);
    }
    static void Steel(Graphics g,float angle,int accent,bool hot){
        var s=g.Save();g.RotateTransform(angle);
        Line(g,C(Ink),6,-15,0,8,0);Line(g,C(0xca3041),3.4f,-14,0,6,0);
        for(int i=-12;i<6;i+=5)Line(g,C(0xffcc80),1,i,-1,i+1,1);
        using(var shape=new GraphicsPath()){
            shape.AddBezier(6,-3,20,-2,43,-3,59,-8);
            shape.AddBezier(59,-8,51,0,29,3,6,2);shape.CloseFigure();
            using(var pen=Stroke(C(Ink),2.6f))g.DrawPath(pen,shape);
            using(var b=new SolidBrush(C(hot?0xffab36:0x98d8ff)))g.FillPath(b,shape);
        }
        Curve(g,0xffffff,1.8f,8,1,26,1.5f,48,-2,58,-7);
        Line(g,C(Ink),5,6,-6,6,6);Line(g,C(Gold),2.7f,6,-6,6,6);
        if(hot){Curve(g,accent,2.4f,10,-3,22,-3,44,-4,57,-8);Star(g,C(0xffec8c),57,-8,5);}
        g.Restore(s);
    }
    // Pose coordinates use ground level as the local origin.
    public static void Warrior(Graphics g,Pose p,float t,Bitmap helm,Bitmap hotHelm){
        bool hot=p.Heat>0;
        float hip=-19+p.Crouch, neck=hip-18+p.Crouch*.22f;
        float lean=p.Lean;
        var state=g.Save();
        g.TranslateTransform(lean,neck);
        Ribbon(g,t,p.Run+p.Force*.45f,p.Air,1);Ribbon(g,t,p.Run+p.Force*.45f,p.Air,0);
        g.Restore(state);
        float step=Sin(p.Stride)*p.Run*12;
        Leg(g,-6,hip,-12+step-p.Force*7,Math.Max(0,-Cos(p.Stride))*p.Run*10+p.Air*11,true);
        Leg(g,5,hip,10-step+p.Force*6,Math.Max(0,Cos(p.Stride))*p.Run*10+p.Air*6,false);
        Poly(g,0x333555,2,-9,hip-6,10,hip-6,18,hip+8,4,hip+7,1,hip+4,-4,hip+8,-20,hip+7);
        for(int i=-1;i<=1;i++){
            Line(g,C(0x7684a4),1.5f,i*10-3,hip+3,i*10+3,hip+3);
            Line(g,C(Red),1.5f,i*10-2,hip+6,i*10+2,hip+6);
        }
        float hx=p.Hx,hy=p.Hy;
        Arm(g,lean+7,neck+4,hx,hy,false);
        Poly(g,0x272b45,2,lean-12,neck,lean+10,neck,11,hip,-11,hip);
        for(int i=0;i<3;i++){
            float u=i/3f;
            Line(g,C(i==2?Gold:0x8898bb),2,lean*(1-u)-9,neck+6+5*i,lean*(1-u)+9,neck+6+5*i);
        }
        Box(g,C(0x921836),lean-14,neck-5,28,12,5);
        Line(g,C(0xff493f),4,lean-12,neck,lean+11,neck+3);
        var head=g.Save();g.TranslateTransform(lean,neck-14);g.RotateTransform(p.Tilt);
        g.DrawImage(hot?hotHelm:helm,-30f,-35f,64f,56f);g.Restore(head);
        var hand=g.Save();g.TranslateTransform(hx,hy);Steel(g,p.Angle,p.Accent,hot);g.Restore(hand);
        Arm(g,lean-8,neck+6,hx-5*Cos(p.Angle*.0174533),hy-5*Sin(p.Angle*.0174533),true);
        Poly(g,0x3e4765,1.6f,lean-16,neck+2,lean-6,neck+4,lean-7,neck+14,lean-20,neck+11);
        Line(g,C(0xf2b151),1.8f,lean-16,neck+5,lean-8,neck+7);
        Line(g,C(0xda3546),1.8f,lean-17,neck+9,lean-9,neck+11);
    }
}
class Pose {
    public float Hx,Hy,Angle,Lean,Tilt,Force,Heat,Air,Crouch,Run,Stride;
    public int Accent;
}
}

