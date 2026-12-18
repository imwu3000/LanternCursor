using System;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace Lantern {
// Wait for a second press before forwarding a lone middle click. This prevents
// a zoom gesture from opening links, starting auto-scroll or closing tabs.
sealed class MiddleButton {
    [DllImport("user32")] static extern IntPtr WindowFromPoint(Point p);
    [DllImport("user32")] static extern void mouse_event(uint flags,uint dx,uint dy,uint data,IntPtr tag);
    static readonly IntPtr Replay=new IntPtr(0x4c4e5452);
    bool pending,held,consumeUp;
    uint start;
    Point origin;
    IntPtr target;
    int tolerance,timeout;
    public bool Toggle;
    public void Reset(){pending=held=consumeUp=Toggle=false;}
    bool Near(Point p){
        return Math.Abs(p.X-origin.X)<=tolerance && Math.Abs(p.Y-origin.Y)<=tolerance;
    }
    public bool Handle(int message,Win.Mouse mouse) {
        if(mouse.extra==Replay)return false;
        if(message==0x208){
            if(consumeUp){consumeUp=false;return true;}
            if(!held)return false;
            held=false;return true;
        }
        if(pending && !held && unchecked(mouse.time-start)<=(uint)timeout && Near(mouse.pt)){
            pending=false;consumeUp=true;Toggle=!Toggle;return true;
        }
        pending=held=true;origin=mouse.pt;start=mouse.time;
        target=WindowFromPoint(origin);
        tolerance=Math.Max(5,SystemInformation.DoubleClickSize.Width/2);
        timeout=SystemInformation.DoubleClickTime;
        return true;
    }
    public void CancelPair(){if(!held)pending=false;}
    public void Tick() {
        if(!pending)return;
        Point p=Cursor.Position;
        bool near=Near(p);
        if(near && unchecked((uint)Environment.TickCount-start)<=(uint)timeout)return;
        pending=false;
        // Never replay a released click onto a different control after a move.
        if((held||near) && target!=IntPtr.Zero && WindowFromPoint(p)==target){
            bool drag=held;held=false;
            mouse_event(drag?0x20u:0x60u,0,0,0,Replay);
        }
    }
}
}
