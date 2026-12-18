using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
namespace Kage {
sealed class Settings {
    public int Size=100,Window=750,Power=100;
    public bool Labels=true;
    public string PathName{get{return Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"刃影.ini");}}
    public void Read(){
        try{
            if(!File.Exists(PathName))return;
            foreach(var line in File.ReadAllLines(PathName)){
                var pair=line.Split('=');int n;
                if(pair.Length!=2||!int.TryParse(pair[1],out n))continue;
                switch(pair[0]){
                    case "Size": Size=Math.Max(60,Math.Min(n,160));break;
                    case "ComboMs": Window=Math.Max(350,Math.Min(n,1200));break;
                    case "Sparks": Power=Math.Max(20,Math.Min(n,180));break;
                    case "Labels": Labels=n!=0;break;
                }
            }
        }catch(IOException){}catch(UnauthorizedAccessException){}
    }
    public bool Write(){
        try{
            File.WriteAllLines(PathName,new[]{"Size="+Size,"ComboMs="+Window,"Sparks="+Power,"Labels="+(Labels?1:0)});
            return true;
        }catch(IOException){}catch(UnauthorizedAccessException){}
        return false;
    }
}
enum Move { Down,Up,Spin,Cross,Leap,Blaze }
class Strike {
    public Move Kind;
    public Point Target;
    public PointF From,To;
    public float Face,Scale,Impact,Duration,Jump;
    public double Start;
    public int Count;
    public bool Text=true;
    public Rectangle Screen;
    public int Color{get{return Palette[(int)Kind];}}
    static readonly int[] Palette={0x67eaff,0x72ffbd,0xc79bff,0xffcc4a,0xff7385,0xff842d};
    public string Label{get{return Kind==Move.Leap?"右":Kind==Move.Blaze?"蓄":"*"+Count;}}
}
class Motion {
    public readonly Settings Pref;
    public readonly List<Strike> Hits=new List<Strike>();
    public PointF Feet;
    public Point Cursor;
    public float Face=1,Scale=1,Run,Stride,Heat;
    public Pose Body=new Pose();
    public Strike Action;
    public float Age;
    public bool Held;
    public double HoldStart;
    public int Count;
    Point origin;
    double last=-1,lastHit=-10;
    float vx,vy;
    public const float Hold=.28f;
    public Motion(Settings settings){Pref=settings;}
    public void Reset(){
        Hits.Clear();Held=false;Action=null;Count=0;Run=Heat=vx=vy=0;last=-1;lastHit=-10;
    }
    public void Down(Point pt,double time){
        if(Held)return;
        HoldStart=time;Held=true;origin=pt;
    }
    public void Up(Point pt,double time,Rectangle bounds,float dpi){
        if(!Held)return;
        Held=false;
        if(time-HoldStart>=Hold){
            Attack(Move.Blaze,pt,time,bounds,dpi,0);
        }else{
            int n=time-lastHit<=Pref.Window/1000.0?Count+1:1;
            Attack((Move)((n-1)%4),origin,time,bounds,dpi,n);
        }
    }
    public void Right(Point pt,double time,Rectangle bounds,float dpi){
        Held=false;
        Attack(Move.Leap,pt,time,bounds,dpi,0);
    }
    float Side(Point p,Rectangle b,float s){
        if(p.X-b.Left<106*s)return -1;
        if(b.Right-p.X<106*s)return 1;
        if(last>=0 && (p.X-Feet.X)*Face < -12*s)return -Face;
        return Face;
    }
    static PointF Anchor(Point p,Rectangle b,float s,float dir,float dx,float dy){
        return new PointF(p.X-dir*dx*s,Art.Clamp(p.Y+dy*s,b.Top+78*s,b.Bottom-3*s));
    }
    void Attack(Move move,Point pt,double t,Rectangle screen,float dpi,int n){
        Count=n;lastHit=n>0?t:-10;
        if(Action!=null && t-Action.Start<Action.Impact) Action.Impact=(float)(t-Action.Start);
        float s=dpi*Pref.Size/100f;
        float dir=Side(pt,screen,s);
        bool leap=move==Move.Leap,blaze=move==Move.Blaze;
        float impact=leap?.31f:blaze?.15f:move==Move.Spin?.118f:n>1?.082f:.108f;
        var end=Anchor(pt,screen,s,dir,61,29);
        foreach(var h in Hits){
            if((Math.Abs(h.Target.X-pt.X)<85*s && Math.Abs(h.Target.Y-pt.Y)<55*s)||n>1)h.Text=false;
        }
        Action=new Strike{Kind=move,Start=t,Count=n,Scale=s,From=Feet,To=end,Target=pt,Face=dir,Screen=screen,
            Impact=impact,Duration=impact+(blaze?.43f:leap?.34f:.26f),
            Jump=leap?Art.Clamp((end.Y-screen.Top)/s-70,24,89):move==Move.Spin?22:move==Move.Up?13:0};
        if(Hits.Count>=8)Hits.RemoveAt(0);
        Hits.Add(Action);vx=vy=0;
    }
    static float Follow(float now,float to,ref float v,float speed,float dt){
        float d=now-to,delta=v+speed*d,decay=(float)Math.Exp(-speed*dt);
        v=(v-speed*delta*dt)*decay;
        return to+(d+delta*dt)*decay;
    }
    public void Step(Point pt,double time,Rectangle screen,float dpi){
        float dt=last<0?0:Art.Clamp((float)(time-last),0,.09f);
        Cursor=pt;
        for(int i=Hits.Count-1;i>=0;i--)
            if(time-Hits[i].Start>Hits[i].Impact+1.02)Hits.RemoveAt(i);
        float held=Held?(float)(time-HoldStart):0;
        Heat=held>=Hold?.15f+.85f*Art.Clamp((held-Hold)/.93f):0;
        if(Action!=null){
            Age=(float)(time-Action.Start);
            if(Age>Action.Duration||Heat>0)Action=null;
        }
        var p=Body;
        p.Air=p.Force=0;p.Heat=Heat;p.Accent=0xff7c22;
        if(Action==null){
            Scale=dpi*Pref.Size/100f;
            Face=Side(pt,screen,Scale);
            var dest=Anchor(pt,screen,Scale,Face,Held?85:92,Held?38:68);
            float dx=dest.X-Feet.X,dy=dest.Y-Feet.Y;
            if(last<0||dx*dx+dy*dy>960*960*Scale*Scale){
                Feet=dest;vx=vy=0;
            }else{
                Feet.X=Follow(Feet.X,dest.X,ref vx,Held?28:19,dt);
                Feet.Y=Follow(Feet.Y,dest.Y,ref vy,Held?28:19,dt);
            }
            float speed=(float)Math.Sqrt(vx*vx+vy*vy)/Scale;
            Run=Art.Mix(Run,Art.Clamp(speed/380f),Art.Clamp(dt*14));
            Stride+=dt*(11+Math.Min(speed/47,18));
            float breath=Art.Sin(time*3.8);
            float pull=Art.Ease(held/.11f);
            p.Crouch=breath*1.05f+Run*3*Art.Cos(Stride*2)+pull*7;
            p.Lean=Run*10-pull*4;p.Tilt=Run*11-pull*10+breath*1.5f;
            p.Hx=13+Run*3-3*pull;p.Hy=-23+breath*1.25f-pull*5;
            p.Angle=-29+Run*38+breath*3-pull*41;
            if(Heat>0){p.Angle+=Heat*2*Art.Sin(time*57);p.Hx+=Heat*Art.Cos(time*65);}
            p.Run=Run;p.Stride=Stride;
        }else{
            var h=Action;
            Scale=h.Scale;Face=h.Face;Run=p.Run=0;
            float u=Art.Clamp(Age/h.Impact);
            float after=Art.Clamp((Age-h.Impact)/(h.Duration-h.Impact));
            float travel=Art.Ease(u);
            bool leap=h.Kind==Move.Leap,spin=h.Kind==Move.Spin,up=h.Kind==Move.Up;
            float jump=4*u*(1-u);
            Feet.X=Art.Mix(h.From.X,h.To.X,travel)-Face*Scale*(jump*(leap?19:7)+Art.Ease(after)*12);
            Feet.Y=Math.Max(h.Screen.Top+69*Scale,Art.Mix(h.From.Y,h.To.Y,travel)-h.Jump*jump*Scale);
            float swing=Art.Ease((u-(leap?.54f:.16f))/(leap?.46f:.84f));
            float recovery=Art.Ease((after-.22f)/.78f);
            float finish=Art.Ease(after/.36f);
            p.Air=(h.Jump>0?jump:0);
            p.Force=Art.Clamp(swing*(1-recovery)+jump*.4f);
            p.Lean=Art.Mix(-5,up?4:13,swing)*(1-recovery);
            p.Crouch=(up?8*(1-swing)-3*swing:spin?9:leap?11*swing:6*swing)*(1-recovery);
            p.Tilt=(p.Lean*1.2f+ (up?-14:0))*(1-recovery);
            p.Hx=Art.Mix(9,24,swing)-10*recovery;
            p.Hy=Art.Mix(up?-10:spin?-21:-44,up?-32:-22,swing)+(up?-8:7)*finish*(1-recovery);
            float angle=57.29578f*(float)Math.Atan2((h.Target.Y-h.To.Y)/Scale-p.Hy,61-p.Hx)+5;
            float initial=leap?-131:spin?-280:up?64:h.Kind==Move.Cross?-102:-82;
            float sweep=Art.Mix(initial,angle,swing)+(up?-61:spin?16:leap?56:39)*finish;
            p.Angle=Art.Mix(sweep,-29,recovery);
            p.Hy=Art.Mix(p.Hy,-23,recovery);
            p.Accent=h.Color;if(h.Kind==Move.Blaze || h.Kind==Move.Cross)p.Heat=1-recovery;
        }
        last=time;
    }
}
}


