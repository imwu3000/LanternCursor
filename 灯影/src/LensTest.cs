#if TEST
using System;
using System.Drawing;
using System.Windows.Forms;
using System.Diagnostics;
using System.Threading;

namespace Lantern {
static partial class Tests {
    sealed class Target:Form {
        public bool Alternate;
        protected override bool ShowWithoutActivation{get{return true;}}
        public Target(Point pt) {
            StartPosition=FormStartPosition.Manual;ShowInTaskbar=false;TopMost=true;
            FormBorderStyle=FormBorderStyle.None;
            Bounds=new Rectangle(pt.X-360,pt.Y-360,720,720);
            DoubleBuffered=true;
        }
        protected override void OnPaint(PaintEventArgs e){
            var g=e.Graphics;Art.Quality(g);g.Clear(Art.C(0x141824));
            g.TranslateTransform(360,360);
            using(var grid=new Pen(Art.C(0x252e40))){
                for(int i=-340;i<=340;i+=20){
                    g.DrawLine(grid,i,-250,i,250);g.DrawLine(grid,-335,i,335,i);
                }
            }
            using(var font=new Font("Microsoft YaHei UI",14,FontStyle.Bold,GraphicsUnit.Pixel)){
                for(int i=-200;i<=200;i+=50)for(int j=-300;j<=300;j+=150){
                    Art.Box(g,Art.C(0x353d55),j-65,i-19,130,38,7);
                    g.DrawString("灯影 · 局部放大",font,Brushes.White,j-53,i-13);
                }
            }
            g.FillRectangle(Alternate?Brushes.Aqua:Brushes.Orange,-10,12,20,4);
        }
    }
    static void TestMiddle(){
        try{
            Point pt=Cursor.Position;
            var area=Screen.FromPoint(pt).Bounds;
            var settings=new Options{Lamps=false,Clicks=false};
            using(var target=new Target(pt))
            using(var art=new Painter(settings))
            using(var desktop=new Desktop(art)){
                target.Location=new Point(Math.Max(area.Left,Math.Min(area.Right-target.Width,pt.X-335)),
                                          Math.Max(area.Top,Math.Min(area.Bottom-target.Height,pt.Y-245)));
                int down=0,up=0;
                target.MouseDown+=delegate(object s,MouseEventArgs e){if(e.Button==MouseButtons.Middle)down++;};
                target.MouseUp+=delegate(object s,MouseEventArgs e){if(e.Button==MouseButtons.Middle)up++;};
                var watch=Stopwatch.StartNew();
                Action<int> wait=delegate(int ms){
                    long start=watch.ElapsedMilliseconds;
                    do{Application.DoEvents();desktop.Tick(watch.Elapsed.TotalSeconds);Thread.Sleep(8);}while(watch.ElapsedMilliseconds-start<ms);
                };
                Action click=delegate{
                    if(Cursor.Position!=pt || WindowFromPoint(pt)!=target.Handle || Control.MouseButtons!=MouseButtons.None ||
                       Control.ModifierKeys!=Keys.None)throw new InvalidOperationException("Test window no longer owns pointer");
                    mouse_event(0x60,0,0,0,UIntPtr.Zero);wait(75);
                };
                target.Show();wait(100);
                Check(desktop.Working,"middle hook with click indicators off");
                click();Check(!desktop.Zoomed && down==0,"first press held");
                click();wait(85);
                Check(desktop.Zoomed && down==0 && up==0,"zoom on, both middle presses consumed");
                settings.Clicks=true;desktop.Refresh();
                desktop.AddClick(pt,false,100,watch.Elapsed.TotalSeconds);wait(85);
                Check(desktop.Zoomed && desktop.Active==1,"click indicators with zoom");
                click();click();
                Check(!desktop.Zoomed && down==0 && up==0,"zoom off, both presses consumed");
                click();wait(SystemInformation.DoubleClickTime+100);
                Check(!desktop.Zoomed && down==1 && up==1,"single middle click forwarded once");
                click();click();Check(desktop.Zoomed,"second cycle");
                settings.Enabled=false;desktop.Refresh();
                Check(!desktop.Zoomed && !desktop.Working,"pause releases lens and hook");
                settings.Enabled=true;settings.MiddleZoom=false;desktop.Refresh();
                click();click();Check(!desktop.Zoomed && down==3 && up==3,"middle passthrough when disabled");
            }
        }catch(Exception e){Console.WriteLine(e);Environment.ExitCode=1;}
    }
    static void TestLens(){
        try{
            foreach(var monitor in Screen.AllScreens){
                var b=monitor.Bounds;
                Point center=new Point(b.Left+b.Width/2,b.Top+b.Height/2);
                using(var target=new Target(center))
                using(var lens=new Lens()){
                    target.Show();Application.DoEvents();
                    var fore=GetForegroundWindow();
                    Check(lens.Start(),"native magnifier");
                    Check(lens.Filter(new IntPtr[0]),"filter");
                    foreach(int factor in Lens.Factors){
                        target.Alternate=!target.Alternate;target.Refresh();
                        var timer=Stopwatch.StartNew();
                        do{
                            if(!lens.Draw(center,b,1,factor,false))throw new Exception("draw failed at "+Lens.Label(factor));
                            Application.DoEvents();Thread.Sleep(14);
                        }while(timer.ElapsedMilliseconds<450);
                        Check(WindowFromPoint(center)==target.Handle && fore==GetForegroundWindow(),"click through and no activation");
                        using(var bm=Art.Canvas(660,480))
                        using(var g=Graphics.FromImage(bm)){
                            g.CopyFromScreen(center.X-330,center.Y-240,0,0,bm.Size);
                            bm.Save("build/lens-"+b.Left+"-"+factor+".png");
                            int width=0;
                            for(int j=280;j<380;j++){
                                var color=bm.GetPixel(j,240+14*factor/10);
                                if(target.Alternate?color.B>210 && color.G>210:color.R>210 && color.G>120 && color.B<75)width++;
                            }
                            Check(Math.Abs(width-factor*2)<=1,"marker at "+Lens.Label(factor)+" measured "+width+" px");
                            if(factor==5){
                                int gold=0;
                                for(int y=140;y<340;y++)for(int x=230;x<430;x++){
                                    Color c=bm.GetPixel(x,y);
                                    if(c.R>150 && c.R>c.B+60)gold++;
                                }
                                Check(gold<10,"no duplicate lens rim");
                            }
                        }
                    }
                }
            }
        }catch(Exception e){Console.WriteLine(e);Environment.ExitCode=1;}
    }
}
}
#endif
