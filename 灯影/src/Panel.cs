using System;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using System.Threading;
namespace Lantern {
sealed class Controls:Form {
    readonly Options pref;
    readonly Painter art;
    readonly Bitmap landscape=Scene.Create(800,340),logo=Art.Lamp();
    readonly Stopwatch clock=Stopwatch.StartNew();
    readonly System.Windows.Forms.Timer timer=new System.Windows.Forms.Timer{Interval=15};
    readonly bool test;
    readonly float dpi;
    public Desktop Desk;
    NotifyIcon tray;
    ToolStripMenuItem pause;
    const int W=448,H=622,Gold=0xffc365,Muted=0xa4aec2,White=0xf4f6fc;
    const int Row=319;
    int drag=-1,hover=-1,pressed=-1;
    bool hotKey,saved=true,quitting;
    static readonly string[] Names={"油灯大小","光晕半径","光晕亮度"};
    static readonly int[] Low={65,40,0},High={160,150,100};
    static readonly Rectangle[] Areas={
        new Rectangle(281,11,109,42),new Rectangle(396,10,42,42),
        new Rectangle(24,246,182,45),new Rectangle(235,246,189,45),
        new Rectangle(111,Row-19,233,38),new Rectangle(111,Row+28,233,38),new Rectangle(111,Row+75,233,38),
        new Rectangle(258,562,84,42),new Rectangle(348,562,77,42),new Rectangle(24,64,400,170),
        new Rectangle(24,444,400,40),new Rectangle(119,488,305,42)};
    public static readonly uint Reopen=Win.RegisterWindowMessage("Lantern.Pointer.Reopen.20261214");
    public Controls(bool testing) {
        test=testing;pref=new Options();if(!test)pref.Load();
        art=new Painter(pref);
        dpi=test?1:Math.Min(Win.Scale(Cursor.Position),(Screen.FromPoint(Cursor.Position).WorkingArea.Height-12)/(float)H);
        Text="灯影 · 鼠标特效";
        Icon=Icon.ExtractAssociatedIcon(Application.ExecutablePath);
        BackColor=Art.C(0x141824);FormBorderStyle=FormBorderStyle.None;
        AutoScaleMode=AutoScaleMode.None;DoubleBuffered=true;
        ClientSize=new Size((int)(W*dpi),(int)(H*dpi));
        StartPosition=FormStartPosition.Manual;
        CenterAtMouse();
        MaximizeBox=false;KeyPreview=true;
        if(test){hotKey=true;return;}
        Desk=new Desktop(art);
        var menu=new ContextMenuStrip{ShowImageMargin=false};
        menu.Items.Add("打开控制面板",null,delegate{OpenPanel();});
        pause=new ToolStripMenuItem("暂停特效",null,delegate{Toggle();});menu.Items.Add(pause);
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add("退出灯影",null,delegate{Quit();});
        tray=new NotifyIcon{Icon=Icon,Text=Text,ContextMenuStrip=menu,Visible=true};
        Desk.LensFailed+=delegate{tray.ShowBalloonTip(3500,"灯影","无法启用局部放大，请检查当前 Windows 桌面是否支持放大镜。",ToolTipIcon.Warning);};
        tray.MouseClick+=delegate(object sender,MouseEventArgs e){if(e.Button==MouseButtons.Left)OpenPanel();};
        timer.Tick+=delegate{
            double t=clock.Elapsed.TotalSeconds;
            Desk.Tick(t);
            if(Visible && frame.ElapsedMilliseconds>=32){Invalidate(new Rectangle((int)(24*dpi),(int)(64*dpi),(int)(400*dpi),(int)(170*dpi)));frame.Restart();}
        };
        IntPtr h=Handle;
        timer.Start();
    }
    readonly Stopwatch frame=Stopwatch.StartNew();
    void CenterAtMouse(){
        var r=Screen.FromPoint(Cursor.Position).WorkingArea;
        Location=new Point(r.Left+Math.Max(0,(r.Width-Width)/2),r.Top+Math.Max(0,(r.Height-Height)/2));
    }
    protected override void OnHandleCreated(EventArgs e) {
        base.OnHandleCreated(e);
        if(test)return;
        hotKey=Win.RegisterHotKey(Handle,1,0x4003,0x4c);
        int rounded=2;try{Win.DwmSetWindowAttribute(Handle,33,ref rounded,4);}catch(DllNotFoundException){}
    }
    protected override void WndProc(ref Message m){
        if(m.Msg==0x312){Toggle();return;}
        if(m.Msg==Reopen){OpenPanel();return;}
        base.WndProc(ref m);
    }
    public void OpenPanel(){if(!Visible){CenterAtMouse();Show();}WindowState=FormWindowState.Normal;Activate();BringToFront();}
    void Toggle(){
        pref.Enabled=!pref.Enabled;
        if(Desk!=null)Desk.Refresh();
        pause.Text=pref.Enabled?"暂停特效":"恢复特效";
        tray.Text=pref.Enabled?Text:"灯影 · 已暂停";
        timer.Enabled=pref.Enabled;Invalidate();
    }
    public void Quit(){quitting=true;Close();Application.ExitThread();}
    protected override void OnFormClosing(FormClosingEventArgs e){
        if(!quitting && e.CloseReason==CloseReason.UserClosing){e.Cancel=true;Hide();return;}
        base.OnFormClosing(e);
    }
    protected override void Dispose(bool disposing){
        if(disposing && !IsDisposed){
            timer.Stop();timer.Dispose();
            if(!test && hotKey && IsHandleCreated)Win.UnregisterHotKey(Handle,1);
            if(tray!=null){tray.Visible=false;tray.ContextMenuStrip.Dispose();tray.Dispose();}
            if(Desk!=null)Desk.Dispose();
            landscape.Dispose();logo.Dispose();art.Dispose();
        }
        base.Dispose(disposing);
    }
    static void LabelAt(Graphics g,string label,float x,float y,float size,int color,bool bold=false,bool centered=false){
        using(var f=new Font("Microsoft YaHei UI",size,bold?FontStyle.Bold:FontStyle.Regular,GraphicsUnit.Pixel))
        using(var b=new SolidBrush(Art.C(color)))
        using(var fmt=new StringFormat{Alignment=centered?StringAlignment.Center:StringAlignment.Near,LineAlignment=StringAlignment.Center,FormatFlags=StringFormatFlags.NoWrap})
            g.DrawString(label,f,b,x,y,fmt);
    }
    static void Switch(Graphics g,int x,int y,bool on,bool over){
        Art.Box(g,Art.C(on?(over?0xffd792:Gold):0x434b5e),x,y-10,37,20,10);
        Art.Oval(g,Art.C(on?0x29202a:0xe2e5ed),x+(on?19:3),y-7.5f,15,15);
    }
    int Value(int id){return id==0?pref.Size:id==1?pref.Radius:pref.Brightness;}
    public void Render(Graphics g,float t) {
        Art.Quality(g);g.TextRenderingHint=System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;g.Clear(BackColor);g.ScaleTransform(dpi,dpi);
        g.DrawImage(logo,20,9,30,44);
        LabelAt(g,"灯影",54,31,21,White,true);LabelAt(g,"鼠标特效",111,33,13,Muted);
        LabelAt(g,pref.Enabled?"已开启":"已暂停",292,32,13,pref.Enabled?Gold:Muted);
        Switch(g,347,32,pref.Enabled,hover==0);
        if(hover==1)Art.Box(g,Art.C(0x313747),401,16,32,32,9);
        Art.Line(g,Art.C(Muted),1.7f,412,27,422,37);Art.Line(g,Art.C(Muted),1.7f,412,37,422,27);
        var state=g.Save();
        using(var mask=Art.Round(24,64,400,170,15))g.SetClip(mask,CombineMode.Intersect);
        g.DrawImage(landscape,24,64,400,170);
        if(hover!=9 && pref.Enabled) {
            float x=212+7*(float)Math.Sin(t*1.6);
            art.DrawLamp(g,x,96,t,.29f*(float)Math.Cos(t*2.8),0,1.18f,1,0);
            Art.Pointer(g,x,96,1.18f);
        }
        string hint=!pref.Enabled?"特效已暂停":!test&&(pref.MiddleZoom||pref.Clicks)&&!Desk.Working?"鼠标监听未启动，请重新打开灯影":
            !test&&Desk.Zoomed?"再次双击滚轮中键退出放大":pref.Clicks?"在这里试试单击、双击或右键":
            pref.MiddleZoom?"双击滚轮中键试试局部放大":"移动鼠标，试试油灯的摆动";
        LabelAt(g,hint,224,215,13,0xe7ebf7,false,true);
        g.Restore(state);
        LabelAt(g,"摇曳油灯",24,269,15,White,true);Switch(g,163,269,pref.Lamps,hover==2);
        Art.Line(g,Art.C(0x353a4b),1,222,259,222,278);
        LabelAt(g,"点击提示",244,269,15,White,true);Switch(g,386,269,pref.Clicks,hover==3);
        for(int i=0;i<3;i++){
            int y=Row+i*47,v=Value(i);
            float x=122+212f*(v-Low[i])/(High[i]-Low[i]);
            LabelAt(g,Names[i],24,y,14,0xc7cddd);
            Art.Box(g,Art.C(0x343b4f),122,y-2,212,4,2);
            Art.Line(g,Art.C(Gold),4,122,y,x,y);
            if(hover==i+4||drag==i)Art.Oval(g,Art.C(Gold,48),x-13,y-13,26,26);
            Art.Oval(g,Art.C(Gold),x-7.5f,y-7.5f,15,15);
            Art.Oval(g,Art.C(0xffefcb),x-3,y-3,6,6);
            Art.Box(g,Art.C(0x242a3a),357,y-14,67,28,7);
            LabelAt(g,v+(i==1?" px":"%"),390,y,13,White,false,true);
        }
        Art.Line(g,Art.C(0x303648),1,24,439,424,439);
        LabelAt(g,"局部放大",24,465,15,White,true);
        LabelAt(g,"双击滚轮中键开启或退出",122,465,13,Muted);
        Switch(g,386,465,pref.MiddleZoom,hover==10);
        LabelAt(g,"放大倍率",24,509,14,0xc7cddd);
        Art.Box(g,Art.C(0x242a3a),119,491,305,36,9);
        for(int i=0;i<Lens.Factors.Length;i++){
            int x=119+i*61;
            bool selected=Lens.Factors[i]==pref.Zoom;
            if(selected)Art.Box(g,Art.C(pref.MiddleZoom?Gold:Muted),x+3,494,55,30,7);
            LabelAt(g,Lens.Label(Lens.Factors[i]),x+30,509,14,selected?0x241a16:Muted,selected,true);
        }
        g.TranslateTransform(0,96);
        Art.Line(g,Art.C(0x303648),1,24,450,424,450);
        if(hotKey && saved) {
            Art.Box(g,Art.C(0x252b3a),24,473,96,28,6);
            LabelAt(g,"Ctrl + Alt + L",72,487,13,0xd3d9e7,false,true);
            LabelAt(g,"暂停 / 继续",129,487,13,Muted);
        } else LabelAt(g,!saved?"设置仅本次有效":"快捷键已被占用",24,487,13,Gold);
        LabelAt(g,"退出程序",299,487,14,hover==7?White:Muted,false,true);
        Art.Box(g,Art.C(hover==8?0xffd597:Gold),349,468,75,38,10);
        LabelAt(g,"收起",386,487,14,0x291e16,true,true);
    }
    protected override void OnPaint(PaintEventArgs e){Render(e.Graphics,(float)clock.Elapsed.TotalSeconds);}
    int Zone(Point pos){
        for(int i=0;i<Areas.Length;i++)if(Areas[i].Contains((int)(pos.X/dpi),(int)(pos.Y/dpi)))return i;
        return -1;
    }
    void SavePrefs(){saved=pref.Save();Invalidate();}
    void Change(int mouseX){
        float val=Math.Min(1,Math.Max(0,(mouseX/dpi-122)/212));
        int v=Low[drag]+(int)Math.Round(val*(High[drag]-Low[drag]));
        if(drag==0)pref.Size=v;else if(drag==1)pref.Radius=v;else pref.Brightness=v;
        Invalidate();
    }
    protected override void OnMouseDown(MouseEventArgs e){
        base.OnMouseDown(e);if(e.Button!=MouseButtons.Left)return;
        int z=Zone(e.Location);pressed=z;
        if(z>=4&&z<=6){drag=z-4;Capture=true;Change(e.X);}
        else if(z==-1 && e.Y<60*dpi){Win.ReleaseCapture();Win.SendMessage(Handle,0xa1,new IntPtr(2),IntPtr.Zero);}
    }
    protected override void OnMouseUp(MouseEventArgs e){
        base.OnMouseUp(e);if(e.Button!=MouseButtons.Left)return;
        if(drag>=0){Change(e.X);drag=-1;Capture=false;SavePrefs();return;}
        if(Zone(e.Location)!=pressed)return;
        switch(pressed){
            case 0:Toggle();break;
            case 1:case 8:Hide();break;
            case 2:pref.Lamps=!pref.Lamps;Desk.Refresh();SavePrefs();break;
            case 3:pref.Clicks=!pref.Clicks;Desk.Refresh();SavePrefs();break;
            case 10:pref.MiddleZoom=!pref.MiddleZoom;Desk.Refresh();SavePrefs();break;
            case 11:pref.Zoom=Lens.Factors[((int)(e.X/dpi)-119)/61];SavePrefs();break;
            case 7:Quit();break;
        }
    }
    protected override void OnMouseMove(MouseEventArgs e){
        base.OnMouseMove(e);
        int z=Zone(e.Location);
        if(z!=hover){hover=z;Cursor=z>=0 && z!=9?Cursors.Hand:Cursors.Default;Invalidate();}
        if(drag>=0)Change(e.X);
    }
    protected override void OnMouseLeave(EventArgs e){base.OnMouseLeave(e);hover=-1;Invalidate();}
    protected override void OnKeyDown(KeyEventArgs e){if(e.KeyCode==Keys.Escape)Hide();base.OnKeyDown(e);}
}
static partial class Program {
    [STAThread] static void Main(string[] args){
        try{Win.SetProcessDpiAwarenessContext(new IntPtr(-4));}catch(EntryPointNotFoundException){Win.SetProcessDPIAware();}
        Application.EnableVisualStyles();Application.SetCompatibleTextRenderingDefault(false);
#if TEST
        if(args.Length>0 && args[0]!="--tray"){Tests.Run(args);return;}
#endif
        bool first;
        using(var single=new Mutex(true,@"Local\Lantern.MouseEffects.20261214",out first)){
            if(!first){Win.PostMessage(new IntPtr(0xffff),Controls.Reopen,IntPtr.Zero,IntPtr.Zero);return;}
            using(var app=new Controls(false)){
                if(args.Length==0 || args[0]!="--tray")app.Show();
                Application.Run();
            }
        }
    }
}
}
