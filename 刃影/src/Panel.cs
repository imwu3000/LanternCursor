using System;
using System.Diagnostics;
using System.Drawing;
using System.Windows.Forms;
using System.Threading;
namespace Kage {
class Demo {
    public readonly Motion M;
    readonly Settings settings=new Settings{Window=940};
    public Point Tip;
    int cycle=-1,next;
    static readonly float[] Cues={.91f,1.0f,1.34f,1.42f,1.80f,1.88f,2.26f,2.34f,3.66f,5.32f,6.82f};
    public Demo(){M=new Motion(settings);}
    public void Draw(Graphics g,Paint art,double time,float width,float height){
        int loop=(int)(time/9);
        if(cycle!=loop){cycle=loop;next=0;M.Reset();}
        float t=(float)(time%9);
        float x=187+112*Art.Ease(t/.77f)-64*Art.Ease((t-2.78f)/.76f)+88*Art.Ease((t-5.95f)/.73f)-136*Art.Ease((t-7.76f)/1.24f);
        float y=109+18*Art.Sin(t*2.7f)*(t<.86f||t>7.6f?1:0);
        Tip=new Point((int)x,(int)y);
        var area=new Rectangle(0,0,480,224);
        while(next<Cues.Length && t>=Cues[next]){
            if(next==10)M.Right(Tip,time,area,1);
            else if(next%2==0)M.Down(Tip,time);
            else M.Up(Tip,time,area,1);
            next++;
        }
        M.Step(Tip,time,area,1);
        var saved=g.Save();g.ScaleTransform(width/480,height/224);
        art.Frame(g,M,time);Art.Pointer(g,Tip.X,Tip.Y,1.02f);
        g.Restore(saved);
    }
}
sealed class Panel:Form {
    public const int W=464,H=572;
    const int Accent=0xff6557,White=0xfff9ee,Muted=0xb3aec4;
    readonly Settings prefs=new Settings();
    readonly Paint paint=new Paint();
    readonly Bitmap bg=Stage.Create(960,448),icon=Art.Helm(false);
    readonly Demo demo=new Demo();
    readonly Stopwatch clock=Stopwatch.StartNew(),repaint=Stopwatch.StartNew();
    readonly System.Windows.Forms.Timer timer=new System.Windows.Forms.Timer{Interval=15};
    readonly bool test;
    readonly float dpi;
    Desktop desk;
    NotifyIcon tray;
    ToolStripMenuItem pause;
    public static readonly uint OpenMessage=Win.RegisterWindowMessage("Kage.Cursor.Show.1");
    bool hotkey,active=true,quit,saved=true;
    int hover=-1,down=-1,drag=-1;
    static readonly string[] Names={"武士大小","连击间隔","火花数量"};
    static readonly int[] Min={60,350,20},Max={160,1200,180};
    static readonly Rectangle[] Zones={
        new Rectangle(301,10,108,44),new Rectangle(412,10,42,42),
        new Rectangle(20,63,424,198),new Rectangle(20,313,424,43),
        new Rectangle(115,360,245,40),new Rectangle(115,404,245,40),new Rectangle(115,448,245,40),
        new Rectangle(280,510,79,44),new Rectangle(369,510,76,44)};
    public Panel(bool preview){
        test=preview;
        if(!test)prefs.Read();
        dpi=test?1:Math.Min(Win.Scale(Cursor.Position),(Screen.FromPoint(Cursor.Position).WorkingArea.Height-12)/(float)H);
        Text="刃影 · 武士鼠标特效";Icon=Icon.ExtractAssociatedIcon(Application.ExecutablePath);
        BackColor=Art.C(0x181621);FormBorderStyle=FormBorderStyle.None;DoubleBuffered=true;
        AutoScaleMode=AutoScaleMode.None;
        ClientSize=new Size((int)(W*dpi),(int)(H*dpi));MaximizeBox=false;KeyPreview=true;
        StartPosition=FormStartPosition.Manual;CenterPanel();
        if(test){hotkey=true;return;}
        desk=new Desktop(paint,prefs,clock);
        var menu=new ContextMenuStrip{ShowImageMargin=false};
        menu.Items.Add("打开刃影",null,delegate{Open();});
        pause=new ToolStripMenuItem("暂停特效",null,delegate{Toggle();});menu.Items.Add(pause);
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add("退出刃影",null,delegate{Quit();});
        tray=new NotifyIcon{ContextMenuStrip=menu,Icon=Icon,Text=Text,Visible=true};
        tray.MouseClick+=delegate(object s,MouseEventArgs e){if(e.Button==MouseButtons.Left)Open();};
        timer.Tick+=delegate{
            if(active)desk.Tick();
            if(Visible && repaint.ElapsedMilliseconds>=27){
                Invalidate(new Rectangle((int)(20*dpi),(int)(63*dpi),(int)Math.Ceiling(424*dpi),(int)Math.Ceiling(198*dpi)));
                repaint.Restart();
            }
        };
        var h=Handle;timer.Start();
    }
    void CenterPanel(){var b=Screen.FromPoint(Cursor.Position).WorkingArea;Location=new Point(b.Left+(b.Width-Width)/2,b.Top+(b.Height-Height)/2);}
    public void Open(){if(!Visible){CenterPanel();Show();}WindowState=FormWindowState.Normal;Activate();BringToFront();}
    void Toggle(){
        active=!active;desk.Enable(active);timer.Enabled=active;
        tray.Text=active?Text:"刃影 · 已暂停";pause.Text=active?"暂停特效":"继续特效";
        Invalidate();
    }
    void Quit(){quit=true;Close();Application.ExitThread();}
    protected override void OnHandleCreated(EventArgs e){
        base.OnHandleCreated(e);if(test)return;
        hotkey=Win.RegisterHotKey(Handle,2,0x4003,0x4b);
        int rounded=2;try{Win.DwmSetWindowAttribute(Handle,33,ref rounded,4);}catch(DllNotFoundException){}
    }
    protected override void WndProc(ref Message m){
        if(m.Msg==0x312 && m.WParam.ToInt32()==2){Toggle();return;}
        if(m.Msg==OpenMessage){Open();return;}
        base.WndProc(ref m);
    }
    protected override void OnFormClosing(FormClosingEventArgs e){
        if(!quit && e.CloseReason==CloseReason.UserClosing){e.Cancel=true;Hide();return;}
        base.OnFormClosing(e);
    }
    protected override void Dispose(bool disposing){
        if(disposing&&!IsDisposed){
            timer.Stop();timer.Dispose();
            if(!test && hotkey && IsHandleCreated)Win.UnregisterHotKey(Handle,2);
            if(tray!=null){tray.Visible=false;tray.ContextMenuStrip.Dispose();tray.Dispose();}
            if(desk!=null)desk.Dispose();
            paint.Dispose();bg.Dispose();icon.Dispose();
        }
        base.Dispose(disposing);
    }
    static void Label(Graphics g,string str,float x,float y,float size,int color,bool bold=false,bool center=false){
        using(var f=new Font("Microsoft YaHei UI",size,bold?FontStyle.Bold:FontStyle.Regular,GraphicsUnit.Pixel))
        using(var b=new SolidBrush(Art.C(color)))
        using(var format=new StringFormat{Alignment=center?StringAlignment.Center:StringAlignment.Near,LineAlignment=StringAlignment.Center,FormatFlags=StringFormatFlags.NoWrap})g.DrawString(str,f,b,x,y,format);
    }
    void Switch(Graphics g,int x,int y,bool on,int zone){
        Art.Box(g,Art.C(on?hover==zone?0xff8573:Accent:0x4d495f),x,y-10,37,20,10);
        Art.Oval(g,Art.C(White),x+(on?19:3),y-7.5f,15,15);
    }
    public void Render(Graphics g,double t){
        Art.Quality(g);g.TextRenderingHint=System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;
        g.Clear(BackColor);g.ScaleTransform(dpi,dpi);
        g.DrawImage(icon,16,11,49,43);
        Label(g,"刃影",69,31,22,White,true);
        Label(g,"武士鼠标特效",131,33,13,Muted);
        Label(g,active?"已开启":"已暂停",310,32,13,active?0xff9481:Muted);Switch(g,367,32,active,0);
        if(hover==1)Art.Box(g,Art.C(0x35303e),416,15,32,32,9);
        Art.Line(g,Art.C(Muted),1.6f,427,26,437,36);Art.Line(g,Art.C(Muted),1.6f,427,36,437,26);
        var state=g.Save();
        g.TranslateTransform(20,63);
        using(var clip=Art.Round(0,0,424,198,15))g.SetClip(clip,System.Drawing.Drawing2D.CombineMode.Intersect);
        g.DrawImage(bg,0,0,424,198);
        Stage.Petals(g,(float)t,424,198);
        if(active&&hover!=2)demo.Draw(g,paint,t,424,198);
        string hint=!active?"特效已暂停":(!test&&!desk.Working)?"鼠标监听未启动，请重新打开刃影":hover==2?"在这里试试连击、长按或右键":"移入画面，试试武士的招式";
        Label(g,hint,212,180,13,0xe4d3df,false,true);g.Restore(state);
        int[] colors={0x6ce9ff,0xffbb5e,0xff8099};
        for(int i=0;i<3;i++){
            int cx=80+i*150;
            if(i>0)Art.Line(g,Art.C(0x403344),1,cx-74,281,cx-74,296);
            Art.Star(g,Art.C(colors[i]),cx-46,288,6);
            Label(g,new[]{"左键连斩","长按蓄力","右键跳斩"}[i],cx+7,288,14,White,true,true);
        }
        Art.Line(g,Art.C(0x393443),1,20,311,444,311);
        Label(g,"点击提示",22,335,14,White,true);
        Label(g,"显示连击数、蓄力斩和右键标记",123,335,12,Muted);
        Switch(g,405,335,prefs.Labels,3);
        for(int i=0;i<3;i++){
            int v=i==0?prefs.Size:i==1?prefs.Window:prefs.Power,y=380+i*44;
            float x=125+225f*(v-Min[i])/(Max[i]-Min[i]);
            Label(g,Names[i],22,y,14,0xd7cfdf);
            Art.Box(g,Art.C(0x40394d),125,y-2,225,4,2);
            Art.Line(g,Art.C(Accent),4,125,y,x,y);
            if(hover==i+4||drag==i)Art.Oval(g,Art.C(Accent,45),x-13,y-13,26,26);
            Art.Oval(g,Art.C(Accent),x-7.5f,y-7.5f,15,15);
            Art.Oval(g,Art.C(0xffebdb),x-3,y-3,6,6);
            Art.Box(g,Art.C(0x2c2738),374,y-14,70,28,7);
            Label(g,v+(i==1?" ms":"%"),409,y,13,White,false,true);
        }
        Art.Line(g,Art.C(0x393443),1,20,496,444,496);
        if(hotkey&&saved){
            Art.Box(g,Art.C(0x30293a),20,518,100,28,7);
            Label(g,"Ctrl + Alt + K",70,532,13,White,false,true);
            Label(g,"暂停 / 继续",130,532,13,Muted);
        }else Label(g,!saved?"设置仅本次有效":"快捷键已被占用",20,532,13,0xff9686);
        Label(g,"退出程序",320,532,14,hover==7?White:Muted,false,true);
        Art.Box(g,Art.C(hover==8?0xff8c76:Accent),369,513,75,38,10);
        Label(g,"收起",406,532,14,0x29131d,true,true);
    }
    protected override void OnPaint(PaintEventArgs e){Render(e.Graphics,clock.Elapsed.TotalSeconds);}
    int Zone(Point p){
        for(int i=0;i<Zones.Length;i++)if(Zones[i].Contains((int)(p.X/dpi),(int)(p.Y/dpi)))return i;
        return -1;
    }
    void Slide(int x){
        float u=Art.Clamp((x/dpi-125)/225);
        int v=Min[drag]+(int)Math.Round((Max[drag]-Min[drag])*u);
        if(drag==0)prefs.Size=v;else if(drag==1)prefs.Window=(int)Math.Round(v/10.0)*10;else prefs.Power=v;
        Invalidate();
    }
    protected override void OnMouseDown(MouseEventArgs e){
        base.OnMouseDown(e);
        if(e.Button!=MouseButtons.Left)return;
        down=Zone(e.Location);
        if(down>=4&&down<=6){drag=down-4;Capture=true;Slide(e.X);}
        else if(down<0 && e.Y<62*dpi){Win.ReleaseCapture();Win.SendMessage(Handle,0xa1,new IntPtr(2),IntPtr.Zero);}
    }
    protected override void OnMouseUp(MouseEventArgs e){
        base.OnMouseUp(e);
        if(e.Button!=MouseButtons.Left)return;
        if(drag>=0){Slide(e.X);drag=-1;Capture=false;saved=prefs.Write();Invalidate();return;}
        if(Zone(e.Location)!=down)return;
        switch(down){
            case 0:Toggle();break;
            case 1:case 8:Hide();break;
            case 3:prefs.Labels=!prefs.Labels;saved=prefs.Write();Invalidate();break;
            case 7:Quit();break;
        }
    }
    protected override void OnMouseMove(MouseEventArgs e){
        base.OnMouseMove(e);int z=Zone(e.Location);
        if(z!=hover){hover=z;Cursor=z>=0&&z!=2?Cursors.Hand:Cursors.Default;Invalidate();}
        if(drag>=0)Slide(e.X);
    }
    protected override void OnMouseLeave(EventArgs e){base.OnMouseLeave(e);hover=-1;Invalidate();}
    protected override void OnKeyDown(KeyEventArgs e){if(e.KeyCode==Keys.Escape)Hide();base.OnKeyDown(e);}
}
static partial class Program {
    static partial void Start(string[] args){
        bool first;
        using(var guard=new Mutex(true,@"Local\Kage.Desktop.Samurai.2026",out first)){
            if(!first){Win.PostMessage(new IntPtr(0xffff),Panel.OpenMessage,IntPtr.Zero,IntPtr.Zero);return;}
            using(var panel=new Panel(false)){
                if(args.Length==0||args[0]!="--tray")panel.Open();
                Application.Run();
            }
        }
    }
}
#if TEST
static partial class Proof {
    static partial void PanelTest(){
        using(var panel=new Panel(true))
        using(var bm=Art.Canvas(Panel.W,Panel.H))
        using(var g=Graphics.FromImage(bm)){
            for(int i=0;i<=67;i++){g.ResetTransform();panel.Render(g,i/60.0);}
            bm.Save("build/panel.png");
        }
    }
}
#endif
}
