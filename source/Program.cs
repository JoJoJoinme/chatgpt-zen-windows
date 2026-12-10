using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.Windows.Forms;

namespace ChatGPTZen {
internal static class Program {
    internal static void Signal(string name){try{using(var ev=EventWaitHandle.OpenExisting(State.Prefix+name))ev.Set();}catch(WaitHandleCannotBeOpenedException){}}
    static bool Running(){try{using(var mu=Mutex.OpenExisting(State.Prefix+"host"))return true;}catch(WaitHandleCannotBeOpenedException){return false;}}
    static void Inspect(){var h=N.Target();int pid;long birth;string family;N.Identity(h,out pid,out birth,out family);Box w=N.Rect(h);var p=N.Placement(h);
        Console.WriteLine("target=0x{0:X} PID={1} package={2} class={3} GetMenu=0x{4:X} style=0x{5:X8} exStyle=0x{6:X8}",h.ToInt64(),pid,family,N.Class(h),N.GetMenu(h).ToInt64(),N.Style(h,-16),N.Style(h,-20));
        Console.WriteLine("frame={0} client={1} show={2} restored={3} zoomed={4} dpi={5} region={6} focus=0x{7:X}",w,N.Client(h),p.show,p.normal,N.IsZoomed(h),N.GetDpiForWindow(h),N.Region(h)==null?"none":"custom",N.Focus(h).focus.ToInt64());
        Console.WriteLine("placement flags={0} min=({1},{2}) max=({3},{4})",p.flags,p.min.X,p.min.Y,p.max.X,p.max.Y);
        foreach(var m in N.Monitors())Console.WriteLine("monitor={0} area={1} work={2}",m.device,m.area,m.work);
        N.EnumChildWindows(h,delegate(IntPtr ch,IntPtr dummy){Console.WriteLine("child=0x{0:X} class={1} frame={2}",ch.ToInt64(),N.Class(ch),N.Rect(ch));return true;},IntPtr.Zero);
        var b=Layout.Get(h,Settings.Load());Console.WriteLine("body={0} via={1} runtime={2} scrollPercent={3}",b.Area,b.Via,b.Runtime,b.Scroll);var shell=Layout.ShellProbe(h);Console.WriteLine("header+rail cross-check={0}",shell==null?"unavailable":shell.Area.ToString());}
    [STAThread]static int Main(string[] args){N.SetProcessDpiAwarenessContext(new IntPtr(-4));N.SetThreadDpiAwarenessContext(new IntPtr(-4));
        try{Console.SetOut(new StreamWriter(Console.OpenStandardOutput(),new UTF8Encoding(false)){AutoFlush=true});Console.SetError(new StreamWriter(Console.OpenStandardError(),new UTF8Encoding(false)){AutoFlush=true});}catch(IOException){}
        try{string a=args.Length==0?"":args[0].ToLowerInvariant();
            if(a=="--guard"&&args.Length==4)return Guard.Run(Int32.Parse(args[1]),Int64.Parse(args[2]),args[3]);
            if(a=="--inspect"){Inspect();return 0;}if(a=="--restore"){Signal("cancel");Console.WriteLine(State.Recover("standalone restore"));return 0;}
            if(a=="--quit"){Signal("cancel");Console.WriteLine(State.Recover("standalone quit"));Signal("quit");return 0;}
            if(a=="--status"){using(var g=new State.Gate()){var s=State.Read();Console.WriteLine("resident="+Running()+" state="+(s==null?"idle":s.Mode+" hwnd=0x"+s.Hwnd.ToString("X")+" original="+s.Frame+" expected="+s.Expected+" body="+s.Body));}return 0;}
            if(a=="--math-test"){Box m=new Box(-2560,-240,0,1200),w=new Box(-2510,-160,-510,1040),b=new Box(-2412,9,-510,1040);Box z=Layout.Fill(m,w,b);if(!z.Same(new Box(-2658,-409,0,1200))||!m.Move(-z.L,-z.T).Same(new Box(98,169,2658,1609)))throw new Exception("geometry check failed");Console.WriteLine("negative-origin signed geometry OK");return 0;}
            if(a!=""&&a!="--trial"&&a!="--start")throw new Exception("Unknown argument.");
            string trial=null;int sec=0;if(a=="--trial"){if(args.Length!=3||(args[1]!="fill"&&args[1]!="keep")||!Int32.TryParse(args[2],out sec)||sec<1||sec>120)throw new Exception("Use --trial keep|fill 1..120");trial=args[1];}
            bool created;using(var mu=new Mutex(true,State.Prefix+"host",out created)){if(!created){Console.WriteLine("already resident");return trial==null?0:2;}
                try{Application.EnableVisualStyles();Application.SetCompatibleTextRenderingDefault(false);
                    using(var host=new Host(trial,sec)){try{host.Start();Application.Run();return host.ExitCode;}finally{try{State.Recover("host finalizer");}catch(Exception e){State.Log(e.Message);}}}
                }finally{mu.ReleaseMutex();}}
        }catch(Exception e){string m=e.GetBaseException().Message;State.Log("error: "+m);Console.Error.WriteLine(m);if(args.Length==0)MessageBox.Show(m,"ChatGPT Zen",MessageBoxButtons.OK,MessageBoxIcon.Warning);return 1;}}
}
}
