using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;

namespace ChatGPTZen {
[StructLayout(LayoutKind.Sequential)]
public struct Pt { public int X,Y; public Pt(int x,int y){X=x;Y=y;} }
[StructLayout(LayoutKind.Sequential)]
public struct Box {
    public int L,T,R,B;
    public Box(int l,int t,int r,int b){L=l;T=t;R=r;B=b;}
    public int W {get{return R-L;}} public int H {get{return B-T;}}
    public bool Valid {get{return W>0 && H>0;}}
    public Box Move(int x,int y){return new Box(L+x,T+y,R+x,B+y);}
    public Box Inter(Box b){return new Box(Math.Max(L,b.L),Math.Max(T,b.T),Math.Min(R,b.R),Math.Min(B,b.B));}
    public bool Same(Box b){return L==b.L&&T==b.T&&R==b.R&&B==b.B;}
    public bool Contains(Box b){return b.Valid && b.Inter(this).Same(b);}
    public override string ToString(){return String.Format("[{0},{1},{2},{3}]",L,T,R,B);}
}
[StructLayout(LayoutKind.Sequential)]
public struct Place {public int length,flags,show;public Pt min,max;public Box normal;
    public bool Same(Place p){return flags==p.flags&&show==p.show&&min.X==p.min.X&&min.Y==p.min.Y&&max.X==p.max.X&&max.Y==p.max.Y&&normal.Same(p.normal);}
}
[StructLayout(LayoutKind.Sequential,CharSet=CharSet.Unicode)]
public struct MonitorInfo {public int size;public Box area,work;public int flags;[MarshalAs(UnmanagedType.ByValTStr,SizeConst=32)]public string device;}
[StructLayout(LayoutKind.Sequential)] public struct GuiInfo {public int size,flags;public IntPtr active,focus,capture,menuOwner,move,caret;public Box caretBox;}
internal static class N {
    internal const uint NoAct=0x10, NoZ=4, NoOwner=0x200, Show=0x40, NoMove=2, NoSize=1;
    internal static readonly IntPtr Zero=IntPtr.Zero;
    [DllImport("user32")]internal static extern bool SetProcessDpiAwarenessContext(IntPtr c);
    [DllImport("user32")]internal static extern IntPtr SetThreadDpiAwarenessContext(IntPtr c);
    [DllImport("user32")]internal static extern uint GetDpiForWindow(IntPtr h);
    [DllImport("user32")]internal static extern bool GetWindowRect(IntPtr h,out Box b);
    [DllImport("user32")]internal static extern bool GetClientRect(IntPtr h,out Box b);
    [DllImport("user32")]internal static extern bool ClientToScreen(IntPtr h,ref Pt p);
    [DllImport("user32",SetLastError=true)]internal static extern bool SetWindowPos(IntPtr h,IntPtr after,int x,int y,int w,int height,uint flags);
    [DllImport("user32",SetLastError=true)]internal static extern bool GetWindowPlacement(IntPtr h,ref Place p);
    [DllImport("user32",SetLastError=true)]internal static extern bool SetWindowPlacement(IntPtr h,ref Place p);
    [DllImport("user32")]internal static extern IntPtr GetForegroundWindow();
    [DllImport("user32")]internal static extern IntPtr GetAncestor(IntPtr h,int flags);
    [DllImport("user32")]internal static extern IntPtr GetWindow(IntPtr h,uint cmd);
    [DllImport("user32")]internal static extern IntPtr WindowFromPoint(Pt pt);
    [DllImport("user32")]internal static extern IntPtr GetMenu(IntPtr h);
    [DllImport("user32")]internal static extern bool IsWindow(IntPtr h);
    [DllImport("user32")]internal static extern bool IsWindowVisible(IntPtr h);
    [DllImport("user32")]internal static extern bool IsIconic(IntPtr h);
    [DllImport("user32")]internal static extern bool IsZoomed(IntPtr h);
    [DllImport("user32")]internal static extern bool IsHungAppWindow(IntPtr h);
    [DllImport("user32",EntryPoint="GetWindowLongW")]internal static extern uint Style(IntPtr h,int which);
    [DllImport("user32")]internal static extern uint GetWindowThreadProcessId(IntPtr h,out int pid);
    [DllImport("user32")]internal static extern bool GetGUIThreadInfo(uint id,ref GuiInfo info);
    [DllImport("user32",CharSet=CharSet.Unicode)]static extern int GetClassName(IntPtr h,StringBuilder b,int len);
    [DllImport("user32",CharSet=CharSet.Unicode,SetLastError=true)] internal static extern bool SetProp(IntPtr h,string k,IntPtr val);
    [DllImport("user32",CharSet=CharSet.Unicode)]internal static extern IntPtr GetProp(IntPtr h,string k);
    [DllImport("user32",CharSet=CharSet.Unicode)]internal static extern IntPtr RemoveProp(IntPtr h,string k);
    [DllImport("user32",SetLastError=true)]internal static extern int SetWindowRgn(IntPtr h,IntPtr r,bool redraw);
    [DllImport("user32",SetLastError=true)]static extern int GetWindowRgn(IntPtr h,IntPtr r);
    [DllImport("gdi32",SetLastError=true)]internal static extern IntPtr CreateRectRgn(int l,int t,int r,int b);
    [DllImport("gdi32")]static extern IntPtr ExtCreateRegion(IntPtr transform,uint size,byte[] data);
    [DllImport("gdi32")]static extern uint GetRegionData(IntPtr r,uint size,[Out] byte[] data);
    [DllImport("gdi32")]internal static extern bool DeleteObject(IntPtr h);
    [DllImport("user32")]internal static extern IntPtr MonitorFromWindow(IntPtr h,uint flags);
    [DllImport("user32",CharSet=CharSet.Unicode)]static extern bool GetMonitorInfo(IntPtr h,ref MonitorInfo m);
    internal delegate bool EnumMon(IntPtr mon,IntPtr dc,IntPtr rc,IntPtr param);
    [DllImport("user32")]static extern bool EnumDisplayMonitors(IntPtr dc,IntPtr rc,EnumMon fun,IntPtr param);
    internal delegate bool EnumWnd(IntPtr h,IntPtr param);
    [DllImport("user32")]internal static extern bool EnumChildWindows(IntPtr h,EnumWnd f,IntPtr p);
    [DllImport("dwmapi")]internal static extern int DwmGetWindowAttribute(IntPtr h,int attr,out int val,int bytes);
    [DllImport("dwmapi")]internal static extern int DwmFlush();
    [DllImport("user32",SetLastError=true)]internal static extern bool RegisterHotKey(IntPtr h,int id,uint mod,uint vk);
    [DllImport("user32")]internal static extern bool UnregisterHotKey(IntPtr h,int id);
    [DllImport("kernel32",SetLastError=true)]static extern IntPtr OpenProcess(uint rights,bool inherit,int pid);
    [DllImport("kernel32")]static extern bool CloseHandle(IntPtr h);
    [DllImport("kernel32",CharSet=CharSet.Unicode)]static extern bool QueryFullProcessImageName(IntPtr h,int flags,StringBuilder b,ref int len);
    [DllImport("kernel32",CharSet=CharSet.Unicode)]static extern int GetPackageFamilyName(IntPtr p,ref uint len,StringBuilder b);
    [DllImport("kernel32")]static extern bool GetProcessTimes(IntPtr p,out long created,out long ended,out long kernel,out long user);
    [DllImport("user32")]static extern IntPtr GetDC(IntPtr h);
    [DllImport("user32")]static extern int ReleaseDC(IntPtr h,IntPtr dc);
    [DllImport("gdi32")]static extern uint GetPixel(IntPtr dc,int x,int y);
    internal static void Check(bool ok,string reason){if(!ok)throw new Win32Exception(Marshal.GetLastWin32Error(),reason);}
    internal static string Class(IntPtr h){var s=new StringBuilder(160);GetClassName(h,s,s.Capacity);return s.ToString();}
    internal static Box Rect(IntPtr h){Box r;Check(GetWindowRect(h,out r),"GetWindowRect");return r;}
    internal static Box Client(IntPtr h){Box r;Pt p=new Pt();Check(GetClientRect(h,out r)&&ClientToScreen(h,ref p),"ClientToScreen");return r.Move(p.X,p.Y);}
    internal static Place Placement(IntPtr h){var p=new Place();p.length=Marshal.SizeOf(p);Check(GetWindowPlacement(h,ref p),"GetWindowPlacement");return p;}
    internal static void Position(IntPtr h,Box dest){Check(SetWindowPos(h,Zero,dest.L,dest.T,dest.W,dest.H,NoAct|NoZ|NoOwner),"SetWindowPos");}
    internal static IntPtr Root(IntPtr h){return GetAncestor(h,2);}
    internal static MonitorInfo Info(IntPtr h){var i=new MonitorInfo();i.size=Marshal.SizeOf(i);Check(GetMonitorInfo(h,ref i),"GetMonitorInfo");return i;}
    internal static List<MonitorInfo> Monitors(){var list=new List<MonitorInfo>();Check(EnumDisplayMonitors(Zero,Zero,delegate(IntPtr h,IntPtr dc,IntPtr rc,IntPtr p){list.Add(Info(h));return true;},Zero),"EnumDisplayMonitors");return list;}
    internal static string Topology(){return String.Join("|",Monitors().Select(m=>m.device+m.area.ToString()+m.work.ToString()).OrderBy(x=>x).ToArray());}
    internal static GuiInfo Focus(IntPtr h){int pid;var tid=GetWindowThreadProcessId(h,out pid);GuiInfo g=new GuiInfo();g.size=Marshal.SizeOf(g);GetGUIThreadInfo(tid,ref g);return g;}
    internal static bool Identity(IntPtr h,out int pid,out long birth,out string family){pid=0;birth=0;family="";if(!IsWindow(h)||Root(h)!=h||Class(h)!="Chrome_WidgetWin_1"||GetWindow(h,4)!=Zero)return false;
        GetWindowThreadProcessId(h,out pid);IntPtr p=OpenProcess(0x1000,false,pid);if(p==Zero)return false;
        try{int sz=1024;var s=new StringBuilder(sz);long a,b,c;uint cap=256;var f=new StringBuilder((int)cap);
            if(!QueryFullProcessImageName(p,0,s,ref sz)||!String.Equals(Path.GetFileName(s.ToString()),"ChatGPT.exe",StringComparison.OrdinalIgnoreCase)||!GetProcessTimes(p,out birth,out a,out b,out c)||GetPackageFamilyName(p,ref cap,f)!=0)return false;
            family=f.ToString();return family.Equals("OpenAI.Codex_2p2nqsd0c76g0",StringComparison.OrdinalIgnoreCase)||family.Equals("OpenAI.ChatGPT-Desktop_2p2nqsd0c76g0",StringComparison.OrdinalIgnoreCase);
        }finally{CloseHandle(p);}
    }
    internal static IntPtr Target(){IntPtr h=Root(GetForegroundWindow());int pid,cloaked;long birth;string f;
        if(!Identity(h,out pid,out birth,out f)||!IsWindowVisible(h)||IsIconic(h)||IsHungAppWindow(h)||(DwmGetWindowAttribute(h,14,out cloaked,4)==0&&cloaked!=0))
            throw new InvalidOperationException("请先切到当前桌面上已打开的 ChatGPT 主窗口。");return h;}
    internal static byte[] Region(IntPtr h){IntPtr r=CreateRectRgn(0,0,0,0);Check(r!=Zero,"CreateRectRgn");try{if(GetWindowRgn(h,r)==0){Check(IsWindow(h),"GetWindowRgn");return null;}uint n=GetRegionData(r,0,null);Check(n>=32&&n<=1048576,"GetRegionData size");var b=new byte[n];Check(GetRegionData(r,n,b)==n,"GetRegionData");return b;}finally{DeleteObject(r);}}
    internal static void ApplyRegion(IntPtr h,IntPtr r){if(SetWindowRgn(h,r,true)==0){if(r!=Zero)DeleteObject(r);Check(false,"SetWindowRgn");}}
    internal static void Clip(IntPtr h,Box rel){IntPtr r=CreateRectRgn(rel.L,rel.T,rel.R,rel.B);Check(r!=Zero,"CreateRectRgn");ApplyRegion(h,r);}
    internal static void RestoreRegion(IntPtr h,byte[] data){IntPtr r=Zero;if(data!=null){r=ExtCreateRegion(Zero,(uint)data.Length,data);Check(r!=Zero,"ExtCreateRegion");}ApplyRegion(h,r);}
    internal static bool SameBytes(byte[] a,byte[] b){return a==null?b==null:b!=null&&a.SequenceEqual(b);}
    internal static bool ClipIs(IntPtr h,Box rel){var b=Region(h);return b!=null&&b.Length>=48&&BitConverter.ToInt32(b,8)==1&&new Box(BitConverter.ToInt32(b,16),BitConverter.ToInt32(b,20),BitConverter.ToInt32(b,24),BitConverter.ToInt32(b,28)).Same(rel);}
    internal static Color EdgeColor(Box b){var samples=new List<int>();var dc=GetDC(Zero);if(dc==Zero)return Color.White;
        try{foreach(double v in new[]{.25,.42,.56,.71})foreach(int k in new[]{8,16,24}){var x=b.L+k;var y=b.T+(int)(b.H*v);uint c=GetPixel(dc,x,y);if(c!=0xffffffff)samples.Add(Color.FromArgb((int)(c&255),(int)((c>>8)&255),(int)((c>>16)&255)).ToArgb());}}
        finally{ReleaseDC(Zero,dc);}return samples.Count==0?Color.White:Color.FromArgb(samples.GroupBy(c=>c).OrderByDescending(g=>g.Count()).First().Key);}
}
}
