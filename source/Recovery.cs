using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Security.Principal;
using System.Text;
using System.Threading;
using System.Xml;
using System.Xml.Serialization;

namespace ChatGPTZen {
public sealed class Snapshot {
    public int Version=1,Pid,Mark,OwnerPid,Dpi;public long Hwnd,Birth,Mask;
    public string Family,Mode,Topology,Device;
    public Box Frame,Monitor,Body,Expected;public Place Placement;
    public uint Style,ExStyle;public bool Shape,Move;public byte[] OriginalRegion;
}
internal static class State {
    internal const string Marker="ChatGPTZen.OriginalWindow.1";
    static readonly string Suffix=WindowsIdentity.GetCurrent().User.Value+"."+Process.GetCurrentProcess().SessionId;
    internal static readonly string Prefix="Local\\ChatGPTZen.v1."+Suffix+".";
    internal static readonly string Dir=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"ChatGPTZen");
    internal static readonly string FileName=Path.Combine(Dir,"window-"+Process.GetCurrentProcess().SessionId+".xml");
    internal static readonly string LogName=Path.Combine(Dir,"zen.log");
    [DllImport("user32")]static extern bool ShowWindowAsync(IntPtr h,int show);
    internal sealed class Gate:IDisposable {Mutex m;internal Gate(){m=new Mutex(false,Prefix+"state");try{if(!m.WaitOne(12000)){m.Dispose();m=null;throw new Exception("窗口操作正在进行，请稍后重试恢复。");}}catch(AbandonedMutexException){}}
        public void Dispose(){if(m!=null){m.ReleaseMutex();m.Dispose();m=null;}}}
    internal static void Log(string msg){try{Directory.CreateDirectory(Dir);if(File.Exists(LogName)&&new FileInfo(LogName).Length>262144){File.Copy(LogName,LogName+".previous",true);File.Delete(LogName);}
        File.AppendAllText(LogName,DateTimeOffset.Now.ToString("yyyy-MM-dd HH:mm:ss.fff zzz")+"  "+msg+Environment.NewLine,new UTF8Encoding(false));}catch(IOException){}catch(UnauthorizedAccessException){}}
    internal static void Write(Snapshot s){Directory.CreateDirectory(Dir);string tmp=FileName+"."+Guid.NewGuid().ToString("N")+".tmp";try{using(var f=new FileStream(tmp,FileMode.CreateNew,FileAccess.Write,FileShare.None)){new XmlSerializer(typeof(Snapshot)).Serialize(f,s);f.Flush(true);}File.Move(tmp,FileName);}finally{if(File.Exists(tmp))File.Delete(tmp);}}
    internal static Snapshot Read(){if(!File.Exists(FileName))return null;
        using(var f=File.OpenRead(FileName))using(var x=XmlReader.Create(f,new XmlReaderSettings{DtdProcessing=DtdProcessing.Prohibit,XmlResolver=null,MaxCharactersInDocument=2000000})){var s=(Snapshot)new XmlSerializer(typeof(Snapshot)).Deserialize(x);if(s.Version!=1)throw new Exception("无法识别恢复文件的版本。");return s;}}
    internal static bool Matches(Snapshot s){IntPtr h=new IntPtr(s.Hwnd);int pid;long birth;string family;return N.Identity(h,out pid,out birth,out family)&&s.Pid==pid&&s.Birth==birth&&s.Family==family&&N.GetProp(h,Marker).ToInt64()==s.Mark;}
    internal static void HideMask(Snapshot s){IntPtr overlay=new IntPtr(s.Mask);int pid;
        if(overlay!=IntPtr.Zero&&N.IsWindow(overlay)&&N.GetWindowThreadProcessId(overlay,out pid)!=0&&pid==s.OwnerPid&&N.GetProp(overlay,Marker).ToInt64()==s.Mark)ShowWindowAsync(overlay,0);}
    static void RestoreGeometry(Snapshot s,IntPtr h,bool same){if(!s.Move)return;
        Place p=s.Placement;
        if(same){var cur=N.Placement(h);if(!cur.Same(p)){if(cur.min.X!=p.min.X||cur.min.Y!=p.min.Y)p.flags|=1;N.Check(N.SetWindowPlacement(h,ref p),"SetWindowPlacement restore");}
            var saved=s.Placement;cur=N.Placement(h);
            if(saved.show==3&&saved.min.X==-32000&&saved.min.Y==-32000&&cur.min.X==-1&&cur.min.Y==-1&&N.GetForegroundWindow()==h){
                // Windows generates its own parked-icon coordinates on a minimize/restore round trip.
                // Only repair this exact mismatch in a window that we moved and that is still foreground.
                var park=saved;park.show=2;park.flags=2;N.Check(N.SetWindowPlacement(h,ref park),"restore minimized placement history");
                N.Check(N.SetWindowPlacement(h,ref saved),"restore visible placement");
            }
            if(!N.Rect(h).Same(s.Frame))N.Position(h,s.Frame);}
        else{
            // Let the shell remap workspace coordinates first. Never replay old desktop pixels on an unplugged monitor.
            N.Check(N.SetWindowPlacement(h,ref p),"SetWindowPlacement remap");
            var ms=N.Monitors();var m=ms.FirstOrDefault(z=>z.device==s.Device);if(!m.area.Valid)m=N.Info(N.MonitorFromWindow(h,2));Box r=N.Rect(h);
            if(s.Frame.Same(s.Monitor)){N.Position(h,m.area);}
            else if(!N.IsZoomed(h)){Box w=m.work;int width=Math.Min(r.W,w.W),height=Math.Min(r.H,w.H);int x=Math.Max(w.L,Math.Min(r.L,w.R-width));int y=Math.Max(w.T,Math.Min(r.T,w.B-height));N.Position(h,new Box(x,y,x+width,y+height));}
        }}
    internal static string Recover(string why){using(var g=new Gate())return RecoverLocked(why);}
    internal static string RecoverLocked(string why){Snapshot s=Read();if(s==null)return "idle";HideMask(s);
        IntPtr h=new IntPtr(s.Hwnd);
        if(!Matches(s)){
            int currentPid=0;long currentBirth;string currentFamily;bool gone=!N.IsWindow(h)||N.GetWindowThreadProcessId(h,out currentPid)==0||currentPid!=s.Pid;
            bool recycled=!gone&&N.Identity(h,out currentPid,out currentBirth,out currentFamily)&&(currentBirth!=s.Birth||currentFamily!=s.Family);
            if(gone||recycled){File.Delete(FileName);Log("discarded stale transaction; original window gone ("+why+")");return "stale";}
            if(N.GetProp(h,Marker)==IntPtr.Zero&&N.Rect(h).Same(s.Frame)&&N.Placement(h).Same(s.Placement)&&N.SameBytes(N.Region(h),s.OriginalRegion)){File.Delete(FileName);Log("unchanged target, no transaction marker ("+why+")");return "unchanged";}
            throw new Exception("无法确认恢复文件所对应的窗口身份。未操作此窗口，已保留恢复记录。");}
        bool same=N.Topology()==s.Topology&&N.GetDpiForWindow(h)==s.Dpi;bool regionOK=!s.Shape;
        try{
            try{if(s.Move&&s.Shape&&!N.Rect(h).Same(s.Frame))N.Clip(h,new Box());RestoreGeometry(s,h,same);}
            finally{if(s.Shape){N.RestoreRegion(h,s.OriginalRegion);regionOK=N.SameBytes(N.Region(h),s.OriginalRegion);}}
            N.DwmFlush();Thread.Sleep(35);
            bool geomOK=!s.Move||(!same?N.Monitors().Any(m=>m.area.Inter(N.Rect(h)).Valid):N.Rect(h).Same(s.Frame)&&N.Placement(h).Same(s.Placement));
            if(!regionOK||!geomOK)throw new Exception("恢复回读与记录不一致。恢复记录已保留，可再次运行 Restore.cmd。");
            N.RemoveProp(h,Marker);File.Delete(FileName);Log("restored ("+why+") frame="+N.Rect(h)+" placement="+N.Placement(h).show+" region="+(s.OriginalRegion==null?"none":"original")+" topology="+(same?"same":"remapped"));return same?"restored":"remapped";
        }catch(Exception e){Log("restore pending ("+why+"): "+e.Message);throw;}
    }
}
}
