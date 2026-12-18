#if TEST
using System;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;
namespace Lantern {
static partial class Tests {
    [DllImport("user32")] static extern IntPtr WindowFromPoint(Point p);
    [DllImport("user32")] static extern IntPtr GetForegroundWindow();
    [DllImport("user32")] static extern void mouse_event(uint flags,uint dx,uint dy,uint data,UIntPtr extra);
    static void Check(bool ok,string message){Console.WriteLine((ok?"OK ":"FAIL ")+message);if(!ok)throw new InvalidOperationException(message);}
    static void Capture(Form f,Point center,string name){
        using(var shot=Art.Canvas(256,256))
        using(var g=Graphics.FromImage(shot)){
            Point p=new Point(center.X-128,center.Y-128);
            if(WindowFromPoint(p)!=f.Handle || WindowFromPoint(new Point(p.X+255,p.Y+255))!=f.Handle)return;
            g.CopyFromScreen(p,Point.Empty,shot.Size,CopyPixelOperation.SourceCopy);
            shot.Save("build/"+name+".png",ImageFormat.Png);
        }
    }
    static partial void Live(){
        try{TestDesktop();}catch(Exception e){Console.WriteLine(e);Environment.ExitCode=1;}
    }
    static void TestDesktop(){
        var c=new Clicks();Point a=new Point(100,100);
        Check(c.Down(a,false,100)==Hit.Single && c.Down(a,false,160)==Hit.Double && c.Down(a,false,230)==Hit.Single,"pairs reset");
        Check(c.Down(new Point(120,100),false,270)==Hit.Single,"separate positions");
        Check(c.Down(new Point(120,100),false,5300)==Hit.Single,"separate times");
        Point point=Cursor.Position;
        Rectangle screen=Screen.FromPoint(point).Bounds;
        Check(screen.Contains(new Rectangle(point.X-154,point.Y-154,308,308)),"safe window placement");
        Check(Control.MouseButtons==MouseButtons.None && Control.ModifierKeys==Keys.None,"mouse and modifiers idle");
        using(var f=new Form{Text="灯影 · 本机测试",FormBorderStyle=FormBorderStyle.None,StartPosition=FormStartPosition.Manual,
            Bounds=new Rectangle(point.X-150,point.Y-150,300,300),TopMost=true,ShowInTaskbar=false,BackColor=Color.FromArgb(239,241,246)})
        using(var art=new Painter(new Options())){
            int left=0,right=0,up=0;
            f.MouseDown+=delegate(object s,MouseEventArgs e){if(e.Button==MouseButtons.Right)right++;else left++;};
            f.MouseUp+=delegate{up++;};
            f.Show();Application.DoEvents();
            var foreground=GetForegroundWindow();
            using(var d=new Desktop(art)){
                var watch=Stopwatch.StartNew();
                Action<int> wait=delegate(int ms){
                    long start=watch.ElapsedMilliseconds;
                    do{Application.DoEvents();d.Tick(watch.Elapsed.TotalSeconds);Thread.Sleep(6);}while(watch.ElapsedMilliseconds-start<ms);
                };
                Action<bool> send=delegate(bool r){
                    var ci=new Win.CursorInfo{size=Marshal.SizeOf(typeof(Win.CursorInfo))}; Win.GetCursorInfo(ref ci);Console.WriteLine("Foreground {0} Cursor {1} Flags {2} On {3} Mouse {4} Keys {5} point {6} info {7}",GetForegroundWindow(),Cursor.Position,ci.flags,WindowFromPoint(Cursor.Position),Control.MouseButtons,Control.ModifierKeys,point,ci.pt); if(Cursor.Position!=point || WindowFromPoint(point)!=f.Handle || Control.MouseButtons!=MouseButtons.None ||
                       Control.ModifierKeys!=Keys.None || (up>0 && GetForegroundWindow()!=f.Handle))throw new InvalidOperationException("Test window no longer owns pointer");
                    mouse_event(r?0x18u:6u,0,0,0,UIntPtr.Zero);
                    wait(98);
                };
                wait(125);
                Check(d.Working,"mouse hook registered");
                Console.WriteLine("Before {0} After {1} Form {2} Point {3}",foreground,GetForegroundWindow(),f.Handle,WindowFromPoint(point)); Check(foreground==GetForegroundWindow(),"no activation");
                Check(WindowFromPoint(point)==f.Handle && WindowFromPoint(new Point(point.X+17,point.Y+60))==f.Handle,"hit test through glow and lamp");
                send(false);Check(d.Active==1 && d.Latest==Hit.Single && left==1,"left down passed through");
                Capture(f,point,"single");
                send(false);Check(d.Active==1 && d.Latest==Hit.Double && left==2,"double click replaces single");
                Capture(f,point,"double");
                wait(690);Check(d.Active==1,"visible at 0.8 seconds");
                wait(280);Check(d.Active==0,"gone at 1.1 seconds");
                send(true);Check(d.Active==1 && d.Latest==Hit.Right && right==1 && up==3,"right click passed through");
                Capture(f,point,"right");
                art.Pref.Enabled=false;d.Refresh();wait(30);
                Check(!d.Working && d.Active==0,"pause clears overlays and hook");
                Capture(f,point,"paused");
            }
        }
    }
}
}
#endif
