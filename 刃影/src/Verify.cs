#if TEST
using System;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;
namespace Kage {
static partial class Proof {
    static partial void Movie(){
        const int w=1200,h=560;
        using(var bg=Stage.Create(w,h))
        using(var art=new Paint())
        using(var frame=Art.Canvas(w,h))
        using(var g=Graphics.FromImage(frame))
        using(var output=Console.OpenStandardOutput()){
            var show=new Demo();
            var data=new byte[w*h*4];
            Art.Quality(g);
            for(int i=0;i<450;i++){
                float t=i/50f;
                g.DrawImageUnscaled(bg,0,0);Stage.Petals(g,t,w,h);
                show.Draw(g,art,t,w,h);
                var pixels=frame.LockBits(new Rectangle(0,0,w,h),ImageLockMode.ReadOnly,PixelFormat.Format32bppPArgb);
                Marshal.Copy(pixels.Scan0,data,0,data.Length);frame.UnlockBits(pixels);
                output.Write(data,0,data.Length);
            }
        }
    }
    static void Check(bool ok,string reason){
        if(!ok)throw new Exception(reason);
        Console.WriteLine("OK "+reason);
    }
    [DllImport("user32")] static extern IntPtr WindowFromPoint(Point p);
    [DllImport("user32")] static extern IntPtr GetForegroundWindow();
    [DllImport("user32")] static extern void mouse_event(uint flags,uint x,uint y,uint data,UIntPtr extra);
    static void Sequence(){
        var m=new Motion(new Settings());
        var b=new Rectangle(-1920,0,1920,1080);
        Point p=new Point(-650,520);
        m.Step(p,0,b,1);
        p.X-=230;m.Step(p,.04,b,1);Check(m.Face==-1&&m.Run>0,"turn and chase");
        for(int i=0;i<8;i++){
            double t=1+i*.16;
            p.X+=6;m.Down(p,t);m.Up(p,t+.043,b,1);
            m.Step(p,t+.10,b,1);
            Check(m.Action.Kind==(Move)(i%4)&&m.Count==i+1&&m.Action.Target==p,"combo "+m.Count+" "+m.Action.Kind);
        }
        m.Down(p,4);m.Up(p,4.1,b,1);Check(m.Count==1,"timeout resets combo");
        m.Down(p,5);m.Step(p,5.35,b,1);float warm=m.Heat;
        m.Step(p,6.26,b,1);Check(warm>0&&m.Heat>warm,"charge intensifies");
        p.Offset(-181,20);m.Up(p,6.36,b,1);
        Check(m.Action.Kind==Move.Blaze&&m.Action.Target==p,"charged release uses release position");
        m.Step(p,7.6,b,1);Check(m.Hits.Count==0,"old hit expires");
        m.Right(p,8,b,1);m.Step(p,8.155,b,1);
        float apex=m.Feet.Y;m.Step(p,8.31,b,1);
        Check(m.Feet.Y>apex+40&&m.Action.Label=="右","jump arc and right label");
        m.Reset();Check(m.Hits.Count==0 && !m.Held && m.Action==null,"clean reset");
    }
    static partial void Live(){
        try{Sequence();NativeTest();}
        catch(Exception e){Console.WriteLine(e);Environment.ExitCode=1;}
    }
    static void NativeTest(){
        Point pt=Cursor.Position;
        var b=Screen.FromPoint(pt).Bounds;
        var bounds=new Rectangle(Math.Max(b.Left,Math.Min(pt.X-265,b.Right-530)),Math.Max(b.Top,Math.Min(pt.Y-204,b.Bottom-408)),530,408);
        using(var f=new Form{FormBorderStyle=FormBorderStyle.None,StartPosition=FormStartPosition.Manual,
            Bounds=bounds,TopMost=true,ShowInTaskbar=false,BackColor=Color.FromArgb(37,35,54)})
        using(var paint=new Paint()){
            int left=0,right=0,up=0;
            f.MouseDown+=delegate(object sender,MouseEventArgs e){if(e.Button==MouseButtons.Left)left++;else right++;};
            f.MouseUp+=delegate{up++;};f.Show();Application.DoEvents();
            var foreground=GetForegroundWindow();
            var watch=Stopwatch.StartNew();
            using(var d=new Desktop(paint,new Settings(),watch)){
                Action<int> wait=delegate(int ms){
                    long start=watch.ElapsedMilliseconds;
                    do{Application.DoEvents();d.Tick();Thread.Sleep(9);}while(watch.ElapsedMilliseconds-start<ms);
                };
                Action<uint> click=delegate(uint flags){
                    if(Cursor.Position!=pt || WindowFromPoint(pt)!=f.Handle || Control.MouseButtons!=MouseButtons.None || Control.ModifierKeys!=Keys.None)
                        throw new Exception("Test target moved");
                    mouse_event(flags,0,0,0,UIntPtr.Zero);
                };
                Action<string> snap=delegate(string name){
                    if(WindowFromPoint(pt)!=f.Handle || GetForegroundWindow()!=f.Handle)return;
                    using(var frame=Art.Canvas(f.Width,f.Height))
                    using(var g=Graphics.FromImage(frame)){
                        g.CopyFromScreen(f.Location,Point.Empty,frame.Size);
                        frame.Save("build/live-"+name+".png");
                    }
                };
                wait(130);
                Check(d.Working && foreground==GetForegroundWindow(),"hook running, no focus change");
                Check(WindowFromPoint(pt)==f.Handle && WindowFromPoint(new Point((int)d.Motion.Feet.X,(int)d.Motion.Feet.Y-35))==f.Handle,"pointer passes through actor");
                for(int n=1;n<=4;n++){
                    click(6);wait(142);
                    Check(left==n && up==n && d.Motion.Count==n && d.Motion.Action.Kind==(Move)(n-1),"native click "+n);
                    snap(n.ToString());wait(55);
                }
                click(2);
                try{wait(890);Check(d.Motion.Held && d.Motion.Heat>.45f,"native hold");snap("hold");}
                finally{mouse_event(4,0,0,0,UIntPtr.Zero);}
                wait(189);Check(!d.Motion.Held && d.Motion.Action.Kind==Move.Blaze && up==5,"release and pass through");snap("blaze");
                click(0x18);wait(151);Check(d.Motion.Action.Kind==Move.Leap && d.Motion.Body.Air>.75f && right==1 && up==6,"native jump and right click");snap("jump");
                wait(183);snap("right");
                d.Enable(false);Check(!d.Working && d.Motion.Hits.Count==0,"pause releases hook");
                d.Enable(true);Check(d.Working,"resume");
            }
        }
    }
}
}
#endif

