using System;
using System.Drawing;
using System.Drawing.Drawing2D;
namespace Kage {
sealed class Paint : IDisposable {
    readonly Bitmap helm=Art.Helm(false),hot=Art.Helm(true);
    readonly Bitmap fire=Art.Glow(160,0xffdb38,0xff4312,.85,3);
    readonly Bitmap[] lights=new Bitmap[6];
    public void Dispose(){
        helm.Dispose();hot.Dispose();fire.Dispose();
        foreach(var b in lights)if(b!=null)b.Dispose();
    }
    public void Actor(Graphics g,Motion m,float x,float y,float t,float size){
        var state=g.Save();
        g.TranslateTransform(x,y);g.ScaleTransform(m.Face*size,size);
        var p=m.Body;
        if(p.Air<.1f) Art.Oval(g,Art.C(0x08061a,85),-27,-4,56,7);
        if(p.Run>.38 || p.Force>.4){
            for(int i=0;i<4;i++){
                float pos=-12-(float)((t*185+17*i)%43);
                Art.Line(g,Art.C(i%2==0?0xff604c:0xffd499,133),1.65f,pos,-12-8*i,pos-17-i*2,-10-8*i);
            }
        }
        float heat=m.Heat;
        if(heat>0){
            float r=46+heat*28+Art.Sin(t*27)*4;
            g.DrawImage(fire,-r,-31-r,r*2,r*2);
            using(var pen=Art.Stroke(Art.C(0xffbe38,162),2))
                g.DrawArc(pen,-39,-10,78,15,(t*250)%360,310);
        }
        Art.Warrior(g,p,t,helm,hot);
        if(heat>0)Charge(g,p,t,heat,m.Pref.Power);
        g.Restore(state);
    }
    void Charge(Graphics g,Pose p,float t,float power,int amount){
        Art.Box(g,Art.C(0x1d1022,234),-23,5,46,6,3);
        float fill=42*power;
        Art.Box(g,Art.C(power>=.99f?0xffeb86:0xff8427),-21,7,fill,2,1);
        Art.Star(g,Art.C(0xffefb6),-21+fill,8,3.5f);
        float a=p.Angle*.01745329f,dx=Art.Cos(a),dy=Art.Sin(a);
        float x=p.Hx+54*dx,y=p.Hy+54*dy;
        Art.Star(g,Art.C(0xfff2a1),x,y,6+power*4+Art.Cos(t*34)*2);
        int n=(int)((16+35*power)*amount/100);
        for(int i=0;i<n;i++){
            float k=(t*(1.3f+(i%7)*.17f)+i*.618f)%1;
            float r=42*power+18;
            float vx=Art.Cos(i*7.7)*r,vy=-r*(.7f+.6f*Art.Sin(i*2.1));
            float sx=i%3==0?x-dx*(i%45):-20+42*Art.Cos(i*2.7);
            float sy=i%3==0?y-dy*(i%45):-9-14*Art.Sin(i*8);
            float px=sx+k*vx,py=sy+k*vy+6*k*k;
            int alpha=(int)(245*(1-k*k));
            Art.Line(g,Art.C(0xff5714,alpha),3,px,py,px-vx*.095f,py-vy*.095f);
            Art.Line(g,Art.C(0xffed77,alpha),1.5f,px,py,px-vx*.075f,py-vy*.075f);
        }
    }
    static void Arc(Graphics g,float radius,float start,float length,float width,int color,int alpha,float flat){
        var pts=new PointF[62];
        for(int i=0;i<=30;i++){
            float t=i/30f,theta=(start+length*t)*.017453293f;
            float f=Art.Sin(t*3.141593)*width;
            float x=Art.Cos(theta),y=Art.Sin(theta)*flat;
            pts[i]=new PointF(radius*x,radius*y);pts[61-i]=new PointF((radius-f)*x,(radius-f)*y);
        }
        using(var b=new SolidBrush(Art.C(color,alpha)))g.FillPolygon(b,pts);
    }
    static void Cut(Graphics g,float angle,float size,int color,int alpha){
        var state=g.Save();g.RotateTransform(angle);g.ScaleTransform(size,size);
        using(var b=new SolidBrush(Art.C(color,alpha))){
            g.FillPolygon(b,new[]{new PointF(-63,0),new PointF(1,-6),new PointF(74,-1),new PointF(-2,6)});
        }
        using(var b=new SolidBrush(Art.C(0xfffef3,alpha)))
            g.FillPolygon(b,new[]{new PointF(-56,0),new PointF(-3,-2),new PointF(69,-1),new PointF(3,2)});
        g.Restore(state);
    }
    void Impact(Graphics g,Strike hit,float t,int amount) {
        bool blaze=hit.Kind==Move.Blaze,leap=hit.Kind==Move.Leap,spin=hit.Kind==Move.Spin,up=hit.Kind==Move.Up;
        int color=hit.Color;
        float k=Art.Clamp(t/.3f),fade=1-Art.Ease(k);
        float heavy=blaze?1.44f:hit.Kind==Move.Cross?1.18f:1;
        if(t<.29f && t>-(leap?.12f:.07f)){
            var st=g.Save();
            g.TranslateTransform(-42,0);
            float u=Art.Ease((t+.075f)/.215f);
            float start=spin?-290+220*u:up?125-80*u:-168+104*u;
            float span=(up?-1:1)*(spin?315:149);
            float r=66*heavy;
            float flat=spin?.39f:1;
            int a=(int)(239*fade*Art.Clamp((t+.08f)/.07f));
            Arc(g,r+7,start,span,28,color,a/3,flat);
            Arc(g,r,start,span,14,color,a,flat);
            Arc(g,r-1,start,span,5,0xffffff,a,flat);
            Arc(g,r+6,start+22,span*.72f,2,0xfffce4,a,flat);
            g.Restore(st);
        }
        if(t<0)return;
        if(fade>0){
            float r=(55+38*k)*heavy;
            int index=(int)hit.Kind;
            if(lights[index]==null)lights[index]=Art.Glow(160,0xfff9e6,color,.94,3.2);
            float halo=r*fade;
            g.DrawImage(lights[index],-halo,-halo,halo*2,halo*2);
            int a=(int)(255*fade);
            float angle=leap?78:spin?-6:up?-51:48;
            Cut(g,angle,heavy*(.6f+.54f*k),color,a);
            if(blaze||hit.Kind==Move.Cross)Cut(g,-angle,heavy*(.85f+.22f*k),color,a);
            Art.Star(g,Art.C(0xffffff,a),0,0,22*heavy*fade);
            if(leap||blaze){
                float ring=(20+69*k)*heavy;
                using(var pen=Art.Stroke(Art.C(color,a),3*(1-k)))g.DrawEllipse(pen,-ring,-ring*.24f,ring*2,ring*.48f);
            }
        }
        int count=(int)(23*heavy*amount/100);
        for(int i=0;i<count;i++){
            float life=.25f+.043f*(i%8),u=t/life;
            if(u>1)continue;
            float theta=i*2.39996f+hit.Count*.71f;
            float d=(42+33*Art.Sin(i*3.42)+17)*heavy;
            float dx=Art.Cos(theta)*d,dy=Art.Sin(theta)*d-(leap?32:8);
            float pos=u*(2-u),x=dx*pos,y=dy*pos+42*u*u;
            int alpha=(int)(255*(1-u*u));
            float len=.18f*(1-u);
            Art.Line(g,Art.C(i%4==1?0xffb342:color,alpha),2.3f,x,y,x-dx*len,y-(dy-38*u)*len);
            if(i%4==0)Art.Star(g,Art.C(0xfff2b6,alpha),x,y,3.6f*(1-u));
        }
    }
    static void Badge(Graphics g,string text,float x,float y,int color,float pop,int alpha){
        var state=g.Save();g.TranslateTransform(x,y);g.ScaleTransform(pop,pop);g.RotateTransform(-7);
        float w=text.Length>2?36:27;
        var points=new[]{new PointF(-w-2,-16),new PointF(w+6,-16),new PointF(w-3,16),new PointF(-w-6,16)};
        using(var b=new SolidBrush(Art.C(0x11101e,alpha)))g.FillPolygon(b,points);
        using(var pen=Art.Stroke(Art.C(color,alpha),1.8f))g.DrawPolygon(pen,points);
        Art.Line(g,Art.C(color,alpha),3,-w-8,-11,-w-14,10);
        Art.Line(g,Art.C(color,alpha),1.5f,w+9,-11,w+4,9);
        bool number=text[0]=='*';
        using(var font=new FontFamily(number?"Segoe UI":"Microsoft YaHei"))
        using(var path=new GraphicsPath())
        using(var b=new SolidBrush(Art.C(color,alpha))){
            path.AddString(number?text.Substring(1):text,font,(int)FontStyle.Bold,number?29:22,PointF.Empty,StringFormat.GenericTypographic);
            var rect=path.GetBounds();
            if(number){
                float sx=-rect.Width*.5f-2;
                for(int i=0;i<3;i++){
                    float dx=6*Art.Sin(i*Math.PI/3),dy=6*Art.Cos(i*Math.PI/3);
                    Art.Line(g,Art.C(color,alpha),2.8f,sx-dx,-1-dy,sx+dx,-1+dy);
                }
            }
            g.TranslateTransform(-rect.X-rect.Width*.5f+(number?8:0),-rect.Y-rect.Height*.5f);
            g.FillPath(b,path);
        }
        g.Restore(state);
    }
    public void Hit(Graphics g,Strike h,float x,float y,double t,Settings pref,float size){
        var state=g.Save();g.TranslateTransform(x,y);g.ScaleTransform(size,size);
        float age=(float)(t-h.Start),u=age-h.Impact;
        var idir=g.Save();g.ScaleTransform(h.Face,1);
        if(u<.62f)Impact(g,h,u,pref.Power);
        g.Restore(idir);
        if(h.Text&&pref.Labels && u<1){
            float edge=(h.Screen.Right-h.Target.X)/h.Scale;
            float left=(h.Target.X-h.Screen.Left)/h.Scale;
            float bx=Art.Clamp(28*h.Face,49-left,edge-49);
            float by=60+24*Art.Clamp(age/.65f);
            float top=(h.Target.Y-h.Screen.Top)/h.Scale,bottom=(h.Screen.Bottom-h.Target.Y)/h.Scale;
            by=top>104||top>bottom?-Math.Min(by,top-28):Math.Min(by,bottom-28);
            float pop=1+.22f*Art.Sin(Art.Clamp(age/.22f)*Math.PI);
            Badge(g,h.Label,bx,by,h.Color,pop,(int)(255*(1-Art.Ease((u-.73f)/.27f))));
        }
        g.Restore(state);
    }
    public void Frame(Graphics g,Motion m,double t){
        Actor(g,m,m.Feet.X,m.Feet.Y,(float)t,m.Scale);
        foreach(var h in m.Hits)Hit(g,h,h.Target.X,h.Target.Y,t,m.Pref,h.Scale);
    }
}
}


