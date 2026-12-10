using System;
using System.ComponentModel;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;
using Timer=System.Windows.Forms.Timer;

namespace ChatGPTZen {
internal sealed class Matte:Form {
    [DllImport("user32",EntryPoint="SetWindowLongPtrW",SetLastError=true)]static extern IntPtr SetLong(IntPtr h,int index,IntPtr val);
    [DllImport("gdi32")]static extern int CombineRgn(IntPtr dest,IntPtr a,IntPtr b,int mode);
    internal Matte(Color color){AutoScaleMode=AutoScaleMode.None;StartPosition=FormStartPosition.Manual;FormBorderStyle=FormBorderStyle.None;ShowInTaskbar=false;BackColor=color;Text="ChatGPT Zen margin";}
    protected override bool ShowWithoutActivation{get{return true;}}
    protected override CreateParams CreateParams{get{var c=base.CreateParams;c.ExStyle|=0x08000080;return c;}}
    protected override void WndProc(ref Message m){if(m.Msg==0x21){m.Result=new IntPtr(4);return;}base.WndProc(ref m);}
    internal void Display(IntPtr owner,Box mon,Box body){IntPtr h=Handle;SetLong(h,-8,owner);if(N.GetWindow(h,4)!=owner)throw new Exception("无法关联背景窗口。");
        N.Position(h,mon);var inner=body.Inter(mon).Move(-mon.L,-mon.T);var outer=N.CreateRectRgn(0,0,mon.W,mon.H);var hole=N.CreateRectRgn(inner.L,inner.T,inner.R,inner.B);
        try{N.Check(outer!=IntPtr.Zero&&hole!=IntPtr.Zero&&CombineRgn(outer,outer,hole,4)!=0,"margin region");var transfer=outer;outer=IntPtr.Zero;N.ApplyRegion(h,transfer);}finally{if(outer!=IntPtr.Zero)N.DeleteObject(outer);if(hole!=IntPtr.Zero)N.DeleteObject(hole);}
        N.Check(N.SetWindowPos(h,new IntPtr(-1),mon.L,mon.T,mon.W,mon.H,N.NoAct|N.NoOwner|N.Show),"show margins");
        if(!N.Rect(h).Same(mon))throw new Exception("背景窗口没有对齐目标显示器。");Update();}
}
internal sealed class MessageWindow:NativeWindow,IDisposable {
    internal Action<int> Key;
    internal MessageWindow(){CreateHandle(new CreateParams{Caption="ChatGPT Zen hotkeys",Parent=new IntPtr(-3)});}
    internal bool Register(int id,uint key,bool shift){return N.RegisterHotKey(Handle,id,0x4003u|(shift?4u:0u),key);}
    protected override void WndProc(ref Message m){if(m.Msg==0x312 && Key!=null){Key(m.WParam.ToInt32());return;}base.WndProc(ref m);}
    public void Dispose(){for(int i=1;i<=3;i++)N.UnregisterHotKey(Handle,i);DestroyHandle();}
}
internal static class Guard {
    internal static int Run(int pid,long start,string token){using(var p=Process.GetProcessById(pid))using(var ready=EventWaitHandle.OpenExisting(State.Prefix+"ready."+token))using(var cancel=EventWaitHandle.OpenExisting(State.Prefix+"cancel"))using(var w=new MessageWindow())using(var t=new Timer()){
        if(p.StartTime.ToUniversalTime().Ticks!=start||p.HasExited)return 2;
        bool ok=false;for(int i=0;i<8&&!ok;i++){ok=w.Register(2,0x1b,false);if(!ok)Thread.Sleep(90);}if(!ok){State.Log("Ctrl+Alt+Esc is occupied; host will stay off");return 3;}
        w.Key=delegate(int id){if(id==2){cancel.Set();try{State.Recover("emergency hotkey");}catch(Exception e){State.Log("emergency: "+e.Message);}}};
        t.Interval=200;t.Tick+=delegate{if(p.HasExited){try{using(var g=new State.Gate()){var s=State.Read();if(s!=null&&s.OwnerPid==pid)State.RecoverLocked("watchdog: host exited");}}catch(Exception e){State.Log("watchdog: "+e.Message);}Application.ExitThread();}};
        t.Start();ready.Set();Application.Run();return 0;}}
}
internal sealed class Host:IDisposable {
    MessageWindow keys;NotifyIcon tray;Timer timer;Matte mask;Snapshot active;EventWaitHandle quit,cancel;Process guard;
    readonly string trialMode;readonly int trialSec;bool startedTrial,stopping,busy;int ticks;DateTime end;internal int ExitCode;
    internal Host(string mode,int sec){trialMode=mode;trialSec=sec;}
    internal void Start(){State.Recover("startup");keys=new MessageWindow();if(!keys.Register(1,0x5a,false))throw new Exception("Ctrl+Alt+Z 已被其他程序占用，未更改 ChatGPT。");
        quit=new EventWaitHandle(false,EventResetMode.AutoReset,State.Prefix+"quit");cancel=new EventWaitHandle(false,EventResetMode.ManualReset,State.Prefix+"cancel");
        var token=Guid.NewGuid().ToString("N");using(var ready=new EventWaitHandle(false,EventResetMode.ManualReset,State.Prefix+"ready."+token))using(var self=Process.GetCurrentProcess()){
            guard=Process.Start(new ProcessStartInfo(Application.ExecutablePath,"--guard "+self.Id+" "+self.StartTime.ToUniversalTime().Ticks+" "+token){UseShellExecute=false,CreateNoWindow=true,WindowStyle=ProcessWindowStyle.Hidden});
            if(!ready.WaitOne(5500)||guard.HasExited)throw new Exception("无法启用独立紧急恢复热键 Ctrl+Alt+Esc，请检查热键冲突。");}
        keys.Key=delegate(int id){if(id==1)Toggle(null);};
        tray=new NotifyIcon();tray.Icon=SystemIcons.Application;tray.Text="ChatGPT Zen · Ctrl+Alt+Z";var menu=new ContextMenuStrip();menu.Items.Add("使用 Ctrl+Alt+Z 切换专注模式").Enabled=false;menu.Items.Add("紧急恢复    Ctrl+Alt+Esc",null,delegate{SafeRestore("tray");});menu.Items.Add("打开设置文件",null,delegate{string f=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"settings.ini");if(File.Exists(f))Process.Start("notepad.exe","\""+f+"\"");});menu.Items.Add("恢复并退出",null,delegate{Stop();});tray.ContextMenuStrip=menu;tray.Visible=true;
        timer=new Timer();timer.Interval=160;timer.Tick+=delegate{Tick();};timer.Start();State.Log("ready pid="+Process.GetCurrentProcess().Id+" keys=Ctrl+Alt+Z,Ctrl+Alt+Esc");
    }
    void Hint(string m){State.Log(m);if(tray!=null){tray.BalloonTipTitle="ChatGPT Zen";tray.BalloonTipText=m;tray.ShowBalloonTip(5000);}}
    void ClearLocal(){active=null;if(mask!=null){mask.Dispose();mask=null;}if(tray!=null)tray.Text="ChatGPT Zen · Ctrl+Alt+Z";}
    void SafeRestore(string why){try{State.Recover(why);ClearLocal();}catch(Exception e){Hint(e.Message);if(trialMode!=null)ExitCode=1;}}
    internal void Stop(){if(stopping)return;stopping=true;SafeRestore("exit");Application.ExitThread();}
    void Tick(){if(stopping||busy)return;try{if(quit.WaitOne(0)){Stop();return;}
        if(guard.HasExited){SafeRestore("watchdog stopped");Hint("独立恢复进程已停止，窗口已尝试还原。请重新启动工具。");Stop();return;}
        if(trialMode!=null&&!startedTrial){startedTrial=true;Toggle(trialMode);if(active==null){ExitCode=1;Stop();return;}end=DateTime.UtcNow.AddSeconds(trialSec);return;}
        if(active!=null){var s=active;IntPtr h=new IntPtr(s.Hwnd);if(!File.Exists(State.FileName)){ClearLocal();if(trialMode!=null)Stop();return;}
            var fg=N.GetForegroundWindow();bool left=fg!=h&&N.GetAncestor(fg,3)!=h;
            if(cancel.WaitOne(0)||left||!N.IsWindowVisible(h)||N.IsIconic(h)||N.GetDpiForWindow(h)!=s.Dpi||!N.Rect(h).Same(s.Expected)||(++ticks%4==0&&(N.Topology()!=s.Topology||s.Shape&&!N.ClipIs(h,s.Body.Move(-s.Expected.L,-s.Expected.T))))){
                SafeRestore("window, focus or display changed");if(trialMode!=null){ExitCode=1;Stop();}return;}
            if(trialMode!=null&&DateTime.UtcNow>=end){Stop();return;}}
        }catch(Exception e){Hint(e.Message);SafeRestore("monitor error");if(trialMode!=null){ExitCode=1;Stop();}}}
    void Toggle(string requested){if(busy||stopping)return;IntPtr retryKeep=IntPtr.Zero;busy=true;try{
        if(active!=null){SafeRestore("toggle");return;}if(File.Exists(State.FileName)){SafeRestore("pending transaction");return;}
        cancel.Reset();IntPtr h=N.Target();Settings cfg=Settings.Load();string mode=requested??cfg.Mode;
        Body body=Layout.Get(h,cfg);if(N.Target()!=h||cancel.WaitOne(0))return;
        Box frame=N.Rect(h);var mon=N.Info(N.MonitorFromWindow(h,2));var p=N.Placement(h);uint dpi=N.GetDpiForWindow(h);
        if((N.Style(h,-20)&0x00400000)!=0)throw new Exception("当前窗口使用镜像坐标，已跳过。");
        if(mode=="fill"){
            Box extent=Layout.Fill(mon.area,frame,body.Area);
            bool reachesOther=Layout.CrossesOther(mon,extent,N.Monitors());
            bool knownFullscreen=frame.Same(mon.area)&&p.show==3&&(N.Style(h,-16)&0x00c40000)==0;
            if(reachesOther||(knownFullscreen&&trialMode==null)){mode="keep";State.Log("using keep: "+(reachesOther?"oversize frame would cross another monitor":"borderless fullscreen would constrain resizing"));}
        }
        if(mode=="keep"&&!mon.area.Contains(body.Area))throw new Exception("正文横跨屏幕。请将窗口移到一块屏幕内，再进入专注模式。");
        var color=N.EdgeColor(body.Area.Inter(mon.area));int pid;long birth;string family;if(!N.Identity(h,out pid,out birth,out family))throw new Exception("目标窗口已改变。");
        var intended=mode=="fill"?Layout.Fill(mon.area,frame,body.Area):frame;var visible=mode=="fill"?mon.area:body.Area;
        var s=new Snapshot{Hwnd=h.ToInt64(),Pid=pid,Birth=birth,Family=family,Mark=Guid.NewGuid().GetHashCode()&0x7fffffff,OwnerPid=Process.GetCurrentProcess().Id,Mode=mode,Monitor=mon.area,Device=mon.device,Topology=N.Topology(),Dpi=(int)dpi,Placement=p,Frame=frame,Expected=intended,Body=visible,OriginalRegion=N.Region(h),Style=N.Style(h,-16),ExStyle=N.Style(h,-20),Shape=mode=="fill"||!mon.area.Contains(frame),Move=mode=="fill"&&!frame.Same(intended)};
        if(s.Mark==0)s.Mark=1;
        if(s.OriginalRegion!=null&&s.Shape)throw new Exception("目标原有自定义窗口区域。此模式不会覆盖它，请单屏使用原位模式。");
        if(mode=="keep"&&!visible.Same(mon.area)){mask=new Matte(color);s.Mask=mask.Handle.ToInt64();N.Check(N.SetProp(mask.Handle,State.Marker,new IntPtr(s.Mark)),"mark helper");}
        using(var g=new State.Gate()){if(cancel.WaitOne(0)||N.Target()!=h)throw new Exception("目标或焦点发生变化，已取消。");
            if(State.Read()!=null||N.GetProp(h,State.Marker)!=IntPtr.Zero)throw new Exception("窗口存在未完成的恢复记录。");
            State.Write(s);N.Check(N.SetProp(h,State.Marker,new IntPtr(s.Mark)),"mark target");
            State.Log("enter "+mode+" hwnd=0x"+s.Hwnd.ToString("X")+" dpi="+dpi+" source="+body.Via+" frame="+frame+" body="+body.Area+" desired="+intended+" scroll="+body.Scroll);
            try{
                if(s.Move){N.Clip(h,new Box());N.Position(h,intended);N.DwmFlush();Thread.Sleep(80);
                    Box read=N.Rect(h);if(!read.Same(intended)){
                        State.Log("normal placement clamped to "+read+"; trying SWP_NOSENDCHANGING with empty visible region");
                        N.Check(N.SetWindowPos(h,IntPtr.Zero,intended.L,intended.T,intended.W,intended.H,N.NoAct|N.NoZ|N.NoOwner|0x0400),"SetWindowPos no-changing");
                        N.DwmFlush();Thread.Sleep(105);read=N.Rect(h);}
                    if(!read.Same(intended))throw new Exception("系统限制了铺满尺寸。请求 "+intended+"，实际 "+read+"。请使用原位模式。");}
                if(s.Shape)N.Clip(h,visible.Move(-intended.L,-intended.T));
                if(mask!=null)mask.Display(h,mon.area,visible);
                N.DwmFlush();Thread.Sleep(95);
                if(N.Target()!=h||!N.Rect(h).Same(intended)||N.GetDpiForWindow(h)!=dpi||N.Topology()!=s.Topology||cancel.WaitOne(0))throw new Exception("窗口、屏幕或焦点在切换中改变。");
                if(s.Shape&&!N.ClipIs(h,visible.Move(-intended.L,-intended.T)))throw new Exception("目标未保留请求的可见区域。");
                if(mode=="fill"){var after=Layout.Get(h,cfg);if(!after.Area.Same(mon.area))throw new Exception("铺满后正文未对齐整块屏幕。实际 "+after.Area+"，已撤销。");}
                foreach(var xy in new[]{new[]{.50,.5},new[]{.50,.97},new[]{.15,.88}}){var pt=new Pt(visible.L+(int)(visible.W*xy[0]),visible.T+(int)(visible.H*xy[1]));if(N.Root(N.WindowFromPoint(pt))!=h)throw new Exception("原生内容区未通过鼠标命中测试。");}
                if(mode=="keep"&&mask!=null){foreach(var pt in new[]{new Pt(mon.area.L+2,mon.area.T+2),new Pt(mon.area.L+2,mon.area.T+mon.area.H/2)}){if(!(pt.X>=visible.L&&pt.X<visible.R&&pt.Y>=visible.T&&pt.Y<visible.B)&&N.Root(N.WindowFromPoint(pt))!=mask.Handle)throw new Exception("边缘遮罩未覆盖目标位置。");}}
                if(mode=="fill"){foreach(var pt in new[]{new Pt(mon.area.L+2,mon.area.T+2),new Pt(mon.area.R-3,mon.area.T+2),new Pt(mon.area.L+2,mon.area.B-3),new Pt(mon.area.R-3,mon.area.B-3),new Pt(mon.area.L+mon.area.W/2,mon.area.B-3)})if(N.Root(N.WindowFromPoint(pt))!=h)throw new Exception("整屏边缘被任务栏或其他窗口遮挡。");}
                active=s;ticks=0;tray.Text="ChatGPT Zen · "+(mode=="keep"?"原位":"铺满")+" · Ctrl+Alt+Esc";State.Log("active "+mode+" actual="+N.Rect(h)+" visible="+visible+" native hit-tests passed, focus=0x"+N.Focus(h).focus.ToInt64().ToString("X"));
            }catch(Exception cause){State.Log("entry check failed: "+cause.GetBaseException().Message);string result=State.RecoverLocked("enter failed");if(trialMode==null&&mode=="fill"&&result=="restored"&&mon.area.Contains(body.Area))retryKeep=h;throw;}}
        }catch(Exception e){if(active==null&&mask!=null){mask.Dispose();mask=null;}if(retryKeep==IntPtr.Zero)Hint(e.GetBaseException().Message);else State.Log("verified rollback; retrying with the original viewport");if(trialMode!=null)ExitCode=1;}
        finally{busy=false;}
        if(retryKeep!=IntPtr.Zero&&!cancel.WaitOne(0)&&N.GetForegroundWindow()==retryKeep)Toggle("keep");}
    public void Dispose(){if(timer!=null)timer.Dispose();if(tray!=null){tray.Visible=false;tray.Dispose();}if(mask!=null)mask.Dispose();if(keys!=null)keys.Dispose();if(quit!=null)quit.Dispose();if(cancel!=null)cancel.Dispose();if(guard!=null)guard.Dispose();}
}
}
