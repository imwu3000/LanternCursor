using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Windows.Forms;

namespace Lantern {
class Options {
    public int Size=100,Radius=75,Brightness=55,Zoom=20;
    public bool Lamps=true,Clicks=true,Enabled=true,MiddleZoom=true;
    public static string FilePath {get{return Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"灯影.ini");}}
    public void Load() {
        Radius=Math.Max(50,Math.Min(140,SystemInformation.IconSpacingSize.Width));
        try {
            foreach(var line in File.ReadAllLines(FilePath)){
                string[] kv=line.Split('=');int v;
                if(kv.Length!=2 || !int.TryParse(kv[1],out v))continue;
                switch(kv[0]){
                    case "Size": Size=Math.Max(65,Math.Min(160,v));break;
                    case "Radius": Radius=Math.Max(40,Math.Min(150,v));break;
                    case "Brightness": Brightness=Math.Max(0,Math.Min(100,v));break;
                    case "Lamps": Lamps=v!=0;break;
                    case "Clicks": Clicks=v!=0;break;
                    case "MiddleZoom": MiddleZoom=v!=0;break;
                    case "Zoom": if(Array.IndexOf(Lens.Factors,v)>=0)Zoom=v;break;
                }
            }
        }catch(IOException){}catch(UnauthorizedAccessException){}
    }
    public bool Save() {
        try {
            File.WriteAllLines(FilePath,new[]{"Size="+Size,"Radius="+Radius,"Brightness="+Brightness,"Lamps="+(Lamps?1:0),"Clicks="+(Clicks?1:0),"MiddleZoom="+(MiddleZoom?1:0),"Zoom="+Zoom});
            return true;
        }catch(IOException){}catch(UnauthorizedAccessException){}
        return false;
    }
}
class Swing {
    public float Angle,Stretch;
    double velocity,stretchSpeed;
    Point last; double time=-1;
    public void Reset() {time=-1;Angle=Stretch=0;velocity=stretchSpeed=0;}
    public void Tick(Point p,double now,float dpi) {
        double dt=now-time;double dx=(p.X-last.X)/dpi,dy=(p.Y-last.Y)/dpi;
        if(time<0 || dt>.25 || dx*dx+dy*dy>160000){Reset();time=now;last=p;return;}
        if(dt<=0)return;
        time=now;last=p;
        // A moving pivot transfers momentum to a damped pendulum.
        velocity+=Math.Max(-5,Math.Min(5,dx*.060));
        stretchSpeed+=Math.Max(-90,Math.Min(90,-dy*1.1));
        while(dt>0) {
            double step=Math.Min(dt,.008);dt-=step;
            velocity+=(-135*Math.Sin(Angle)-9*velocity)*step;
            Angle+=(float)(velocity*step);
            if(Math.Abs(Angle)>1.05f){Angle=Math.Sign(Angle)*1.05f;velocity*=-.14;}
            stretchSpeed+=(-155*Stretch-14*stretchSpeed)*step;
            Stretch=(float)Math.Max(-6,Math.Min(9,Stretch+stretchSpeed*step));
        }
    }
}
enum Hit { Single,Double,Right }
class Clicks {
    long previous=-1;
    Point pos;
    public void Reset(){previous=-1;}
    public Hit Down(Point pt,bool right,uint ms) {
        if(right){Reset();return Hit.Right;}
        var size=SystemInformation.DoubleClickSize;
        if(previous>=0 && unchecked(ms-(uint)previous)<=(uint)SystemInformation.DoubleClickTime &&
           Math.Abs(pt.X-pos.X)<=size.Width/2 && Math.Abs(pt.Y-pos.Y)<=size.Height/2) {
            Reset();return Hit.Double;
        }
        previous=ms;pos=pt;return Hit.Single;
    }
}
class Painter:IDisposable {
    readonly Bitmap lamp=Art.Lamp();
    readonly Bitmap inner=Art.Glow(120,0xfff260,0xff7614,.54,3.5);
    Bitmap pool;
    int bright=-1;
    public readonly Options Pref;
    public static readonly int[] Colors={0xffcb55,0x65f1e0,0xff9276};
    public Painter(Options prefs) {Pref=prefs;}
    public void Dispose(){lamp.Dispose();inner.Dispose();if(pool!=null)pool.Dispose();}
    public void DrawLamp(Graphics g,float px,float py,float t,float angle,float bounce,float dpi,float side,float lift,float left=1000,float right=1000) {
        if(!Pref.Lamps || !Pref.Enabled)return;
        var state=g.Save();
        g.TranslateTransform(px,py);g.ScaleTransform(dpi,dpi);
        float scale=.54f*Pref.Size/100;
        float swing=angle+.045f*(float)Math.Sin(2.9*t)+.016f*(float)Math.Sin(4.1*t);
        float theta=swing*.73f-.47f*side;
        float drop=14+bounce;
        float ax=11*side,ay=20-lift*15;
        float x=ax-drop*(float)Math.Sin(theta);
        float y=ay+drop*(float)Math.Cos(theta);
        x+=side*lift*(26+scale*24)-(1-side)*scale*16;
        y-=lift*(21+scale*99);
        // Keep the base and frame within view even at the end of a swing.
        float shift=scale*87*(float)Math.Sin(swing);
        x=Math.Min(x,right-scale*33+Math.Min(0,shift));
        x=Math.Max(x,scale*33-left+Math.Max(0,shift));
        float fx=x-60*scale*(float)Math.Sin(swing);
        float fy=y+60*scale*(float)Math.Cos(swing);
        if(Pref.Brightness>0) {
            if(bright!=Pref.Brightness) {
                if(pool!=null)pool.Dispose();
                bright=Pref.Brightness;pool=Art.Glow(256,0xffeb56,0xffb500,bright*.0078,2.05);
            }
            float r=Pref.Radius/dpi*(1.23f+.012f*(float)Math.Sin(4*t)+.007f*(float)Math.Cos(9*t));
            float cx=fx*.23f,cy=fy*.19f;
            g.DrawImage(pool,cx-r,cy-r,2*r,2*r);
            float ir=scale*(74+3*(float)Math.Sin(10*t));
            g.DrawImage(inner,fx-ir,fy-ir,ir*2,ir*2);
        }
        // Small articulated bronze tether, clear of the pointer hotspot.
        float mx=(ax+x)*.5f-swing*6+side*lift*12;
        float my=(ay+y)*.5f+4+lift*15;
        using(var path=new GraphicsPath()){
            path.AddBezier(ax,ay,mx,my,mx,my,x,y+2);
            using(var p=Art.Stroke(Art.C(0x27191a),3.2f))g.DrawPath(p,path);
            using(var p=Art.Stroke(Art.C(0xffcb67),1.45f))g.DrawPath(p,path);
        }
        Art.Oval(g,Art.C(0x33211e),ax-2.4f,ay-2.4f,4.8f,4.8f);
        Art.Oval(g,Art.C(0xffce77),ax-1.35f,ay-1.35f,2.7f,2.7f);
        g.TranslateTransform(x,y);g.RotateTransform(swing*57.29578f);g.ScaleTransform(scale,scale);
        g.DrawImage(lamp,-36f,-4f,72f,104f);
        Art.Flame(g,t);
        g.Restore(state);
    }
    public static void Badge(Graphics g, Hit hit,float cx,float cy,float scale) {
        var s=g.Save();g.TranslateTransform(cx,cy);g.ScaleTransform(scale,scale);
        int color=Colors[(int)hit];bool two=hit==Hit.Double,right=hit==Hit.Right;
        float hw=right?33:two?46:39;
        Art.Box(g,Art.C(0x090912,65),-hw-2,-17,hw*2+4,40,19);
        Art.Box(g,Art.C(0x121421,248),-hw,-18,hw*2,36,18);
        using(var path=Art.Round(-hw,-18,hw*2,36,18))
        using(var p=Art.Stroke(Art.C(color),1.8f)) g.DrawPath(p,path);
        float m=-hw+19;
        using(var path=Art.Round(m-7,-10,14,20,6.8f))
        using(var p=Art.Stroke(Art.C(0xfff7e7),1.5f)) {
            g.DrawPath(p,path);
            var clip=g.Save();g.SetClip(path,CombineMode.Intersect);
            using(var b=new SolidBrush(Art.C(color)))g.FillRectangle(b,right?m+.5f:m-7,-10,6.5f,9);
            g.Restore(clip);
            Art.Line(g,p.Color,1.2f,m,-10,m,-1);
            Art.Line(g,p.Color,1.2f,m-7,-1,m+7,-1);
        }
        if(!right) {
            for(int i=0;i<(two?2:1);i++) {
                float x=m+20+i*13;
                for(int k=0;k<3;k++) {
                    double a=Math.PI/2+k*Math.PI/3;
                    float dx=5*(float)Math.Cos(a),dy=5*(float)Math.Sin(a);
                    Art.Line(g,Art.C(color),2.5f,x-dx,-2-dy,x+dx,-2+dy);
                }
            }
        }
        using(var family=new FontFamily(right?"Microsoft YaHei":"Segoe UI"))
        using(var path=new GraphicsPath())using(var b=new SolidBrush(Art.C(color))) {
            path.AddString(right?"右":two?"2":"1",family,(int)FontStyle.Bold,right?22:27,new PointF(0,0),StringFormat.GenericTypographic);
            RectangleF r=path.GetBounds();g.TranslateTransform(hw-19-r.X-r.Width/2,-r.Y-r.Height/2);
            g.FillPath(b,path);
        }
        g.Restore(s);
    }
    public static float Opacity(float age) { return Math.Max(0,Math.Min(1,(1.02f-age)/.23f)); }
    public static void Ripple(Graphics g,Hit hit,float px,float py,float age,float dpi,Rectangle bounds,Point origin) {
        var state=g.Save();g.TranslateTransform(px,py);g.ScaleTransform(dpi,dpi);
        int color=Colors[(int)hit];
        float progress=Math.Min(1,age/.58f);
        float r=7+35*progress*(2-progress);
        if(progress<1) {
            int a=(int)(245*(1-progress*progress));
            using(var p=Art.Stroke(Art.C(0x291932,a/2),4f))g.DrawEllipse(p,-r,-r,2*r,2*r);
            using(var p=Art.Stroke(Art.C(color,a),2.3f))g.DrawEllipse(p,-r,-r,2*r,2*r);
            if(hit==Hit.Double)using(var p=Art.Stroke(Art.C(color,a),1.6f))g.DrawEllipse(p,5-r,5-r,2*r-10,2*r-10);
            for(int i=0;i<10;i++){
                double theta=i*Math.PI*.2+.15;
                float dist=r+3+progress*(i%3+1)*6;
                Art.Star(g,Art.C(color,a),dist*(float)Math.Cos(theta),dist*(float)Math.Sin(theta), (i%2==0?5.6f:3.7f)*(1-progress*.8f));
            }
        }
        float pop=1+.13f*(float)Math.Sin(Math.Min(age/.24f,1)*Math.PI);
        float room=hit==Hit.Double?54:46;
        float bx=Math.Max((bounds.Left-origin.X)/dpi+room,Math.Min((bounds.Right-origin.X)/dpi-room,0));
        float rise=39+26*(float)Math.Sqrt(age);
        float by=origin.Y-bounds.Top<90*dpi?rise:-rise;
        if(by>0)bx=origin.X-bounds.Left>110*dpi?-52:52;
        Badge(g,hit,bx,by,pop); g.Restore(state);
    }
}
}
