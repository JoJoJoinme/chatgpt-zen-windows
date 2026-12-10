using System;using System.IO;using System.Linq;using System.Collections.Generic;using System.Diagnostics;using System.Threading;using System.Runtime.InteropServices;using System.Drawing;using System.Drawing.Imaging;using System.Windows.Automation;using ChatGPTZen;
class Acceptance {
 static string bin,folder;static IntPtr hwnd;static Box body,screen;static long birth;static string log,mode;
 static void Say(string s){Console.WriteLine(s);File.AppendAllText(log,s+Environment.NewLine,new System.Text.UTF8Encoding(false));}
 static void Must(bool e,string s){if(!e)throw new Exception(s);}
 static Process Launch(params string[] args){return Process.Start(new ProcessStartInfo(bin,String.Join(" ",args)){UseShellExecute=false,CreateNoWindow=true,WindowStyle=ProcessWindowStyle.Hidden});}
 static Bitmap Capture(Box b){Must(N.Target()==hwnd,"target lost");var bmp=new Bitmap(b.W,b.H,PixelFormat.Format32bppRgb);using(var g=Graphics.FromImage(bmp))g.CopyFromScreen(b.L,b.T,0,0,bmp.Size,CopyPixelOperation.SourceCopy);return bmp;}
 static uint Ink(Bitmap b){uint n=0;for(int y=0;y<b.Height;y++)for(int x=0;x<b.Width;x++){var c=b.GetPixel(x,y);if(Math.Min(c.R,Math.Min(c.G,c.B))<205)n++;}return n;}
 static double Diff(Bitmap a,Bitmap b){if(a.Width!=b.Width||a.Height!=b.Height)return -1;int diff=0,tot=0;for(int y=0;y<a.Height;y+=3)for(int x=0;x<a.Width;x+=3){Color ka=a.GetPixel(x,y),kb=b.GetPixel(x,y);if(Math.Abs(ka.R-kb.R)+Math.Abs(ka.G-kb.G)+Math.Abs(ka.B-kb.B)>18)diff++;tot++;}return 100.0*diff/tot;}
 static string Editors(){var root=AutomationElement.FromHandle(hwnd);var found=root.FindAll(TreeScope.Descendants,new PropertyCondition(AutomationElement.ControlTypeProperty,ControlType.Edit));
     var ss=new List<string>();foreach(AutomationElement e in found){Box b=Layout.FromUI(e.Current.BoundingRectangle);if(b.Valid&&b.B>body.T+body.H*.68 && body.Contains(b)){string id=String.Join(".",e.GetRuntimeId().Select(x=>x.ToString()).ToArray());ss.Add("Edit "+b+" runtime="+id+" enabled="+e.Current.IsEnabled+" focusable="+e.Current.IsKeyboardFocusable);}}
     if(ss.Count==0){var buttons=root.FindAll(TreeScope.Descendants,new PropertyCondition(AutomationElement.ControlTypeProperty,ControlType.Button));foreach(AutomationElement e in buttons){var v=e.Current;Box b=Layout.FromUI(v.BoundingRectangle);if(b.Valid&&b.B>body.B-185&&body.Contains(b)&&(v.ClassName??"").Split(' ').Any(k=>k=="h-token-button-composer"||k=="size-token-button-composer"))ss.Add("composerButton "+b+" runtime="+String.Join(".",e.GetRuntimeId().Select(x=>x.ToString()).ToArray()));}}
     return ss.Count==0?"unavailable":String.Join(" | ",ss.ToArray());}
 static Dictionary<string,int> Anchors(){var root=AutomationElement.FromHandle(hwnd);var all=root.FindAll(TreeScope.Descendants,new PropertyCondition(AutomationElement.ControlTypeProperty,ControlType.Text));var a=new Dictionary<string,int>();foreach(AutomationElement e in all){var b=Layout.FromUI(e.Current.BoundingRectangle);if(b.Valid&&b.W>50&&b.T>=body.T+10&&b.B<body.B-220&&b.L>=body.L+80&&b.R<=body.R-80)a[String.Join(".",e.GetRuntimeId().Select(x=>x.ToString()).ToArray())]=b.T;}return a;}
 static string AnchorDiff(Frame a,Frame b){var ys=a.anchors.Keys.Intersect(b.anchors.Keys).Select(k=>b.anchors[k]-a.anchors[k]).OrderBy(k=>k).ToArray();return ys.Length==0?"no common visible text geometry":("same-position="+ys.Count(k=>k==0)+"/"+ys.Length+"; median vertical shift="+ys[ys.Length/2]+" physical px");}
 sealed class Frame:IDisposable {public Bitmap band,rail,icon,text,editor;public string edits,scroll,runtime;public Dictionary<string,int> anchors;public IntPtr focus,renderer; public Place placement;public Box frame,client,view;public byte[] region;public uint style,exstyle;
   public void Dispose(){foreach(var x in new[]{band,rail,icon,text,editor})if(x!=null)x.Dispose();}}
 static Frame Take(string label){var f=new Frame();f.frame=N.Rect(hwnd);f.client=N.Client(hwnd);f.placement=N.Placement(hwnd);f.region=N.Region(hwnd);f.focus=N.Focus(hwnd).focus;f.style=N.Style(hwnd,-16);f.exstyle=N.Style(hwnd,-20);
     N.EnumChildWindows(hwnd,delegate(IntPtr ch,IntPtr z){if(N.Class(ch)=="Chrome_RenderWidgetHostHWND")f.renderer=ch;return true;},IntPtr.Zero);
     var a=Layout.Get(hwnd,Settings.Load());f.view=a.Area;f.scroll=a.Scroll;f.runtime=a.Runtime;f.edits=Editors();f.anchors=Anchors();
     // Only edge fragments are saved on disk. Other samples remain in memory and are compared as pixels.
     f.band=Capture(new Box(screen.L,screen.T,screen.L+520,screen.T+54));f.rail=Capture(new Box(screen.L,screen.T+54,screen.L+78,screen.T+449));f.icon=Capture(new Box(screen.L+80,screen.T+58,screen.L+136,screen.T+128));
     f.text=Capture(new Box(body.L+body.W/2-465,body.T+body.H/2-160,body.L+body.W/2+465,body.T+body.H/2+160));
     f.editor=Capture(new Box(body.L+body.W/2-450,body.B-155,body.L+body.W/2+450,body.B-15));
     Say(label+" frame="+f.frame+" client="+f.client+" body="+f.view+" bodyRuntime="+f.runtime+" scrollPercent="+f.scroll+" focus=0x"+f.focus.ToInt64().ToString("X")+" renderer=0x"+f.renderer.ToInt64().ToString("X")+" ink(menu/rail/titleIcon)="+Ink(f.band)+"/"+Ink(f.rail)+"/"+Ink(f.icon)+" editor="+f.edits);return f;}
 static void Sheet(Frame a,Frame b){using(var sheet=new Bitmap(1112,472))using(var g=Graphics.FromImage(sheet))using(var h=new Font("Microsoft YaHei UI",14,FontStyle.Bold))using(var font=new Font("Microsoft YaHei UI",10)){g.Clear(Color.FromArgb(243,246,248));for(int i=0;i<2;i++){var f=i==0?a:b;int x=16+i*550;g.DrawString(i==0?"进入前":"原位专注模式",h,Brushes.Black,x,8);g.DrawImageUnscaled(f.band,x,46);g.DrawImageUnscaled(f.rail,x,100);g.DrawImageUnscaled(f.icon,x+80,104);g.DrawString("会话标题、正文与输入内容未收录",font,Brushes.DimGray,x+110,240);}sheet.Save(Path.Combine(folder,"window-edges.png"),ImageFormat.Png);}}
 [StructLayout(LayoutKind.Sequential)]struct KEYBD{public ushort vk,scan;public uint flags,time;public IntPtr extra;}
 [StructLayout(LayoutKind.Explicit,Size=32)]struct UNION{[FieldOffset(0)]public KEYBD key;}
 [StructLayout(LayoutKind.Sequential)]struct INPUT{public uint type;public UNION u;}
 [DllImport("user32",SetLastError=true)]static extern uint SendInput(uint count,INPUT[] v,int size);
 [DllImport("user32")]static extern short GetAsyncKeyState(int k);
 static void Chord(ushort key){Must(N.Target()==hwnd,"focus changed");foreach(int k in new[]{16,17,18,91,92})Must((GetAsyncKeyState(k)&0x8000)==0,"physical modifier held");
     // Test only the tool's two pre-registered global hotkeys. Never type into the app.
     var keys=new ushort[]{17,18,key,key,18,17};var input=keys.Select((k,i)=>new INPUT{type=1,u=new UNION{key=new KEYBD{vk=k,flags=(uint)(i>=3?2:0)}}}).ToArray();Must(SendInput(6,input,Marshal.SizeOf(typeof(INPUT)))==6,"SendInput failed");}
 static bool Until(Func<bool> test,int ms){var sw=Stopwatch.StartNew();do{if(test())return true;Thread.Sleep(60);}while(sw.ElapsedMilliseconds<ms);return false;}
 static bool LogSince(long off,string str){try{using(var fs=new FileStream(State.LogName,FileMode.Open,FileAccess.Read,FileShare.ReadWrite)){fs.Position=off;using(var rd=new StreamReader(fs))return rd.ReadToEnd().Contains(str);}}catch(IOException){return false;}}
 static bool Same(Frame a,Frame b){return a.frame.Same(b.frame)&&a.client.Same(b.client)&&a.placement.Same(b.placement)&&N.SameBytes(a.region,b.region)&&a.style==b.style&&a.exstyle==b.exstyle&&a.renderer==b.renderer&&a.focus==b.focus;}
 static void CheckAfter(Frame a,Frame b){int p;long cur;string family;Must(N.Identity(hwnd,out p,out cur,out family)&&cur==birth&&Same(a,b),"target identity, geometry, state, styles, region or focus changed");Must(!File.Exists(State.FileName),"journal remains");}
 static int Main(string[] args){N.SetProcessDpiAwarenessContext(new IntPtr(-4));bin=Path.GetFullPath(args[0]);folder=Path.GetFullPath(args[1]);mode=args[2];log=Path.Combine(folder,"acceptance-"+mode+".txt");Directory.CreateDirectory(folder);Process child=null;
     try{hwnd=N.Target();int p;string family;N.Identity(hwnd,out p,out birth,out family);screen=N.Info(N.MonitorFromWindow(hwnd,2)).area;body=Layout.Get(hwnd,Settings.Load()).Area;Must(body.W>1000&&body.H>700&&N.Rect(hwnd).Same(screen),"this live acceptance fixture expects the original large fullscreen window");Must(!File.Exists(State.FileName),"pending journal");Must(Process.GetProcessesByName("ChatGPTZen").Length==0,"an existing helper is running");
       Must(screen.W==3840&&screen.H==2160&&N.GetDpiForWindow(hwnd)==144&&body.Same(new Box(screen.L+78,screen.T+135,screen.R,screen.B)),"pixel evidence requires the calibrated 4K/150% layout");
       Say(DateTimeOffset.Now.ToString("o")+" mode="+mode+" target=0x"+hwnd.ToInt64().ToString("X")+" pid="+p+" package="+family);
       using(var a=Take("before")){long off=File.Exists(State.LogName)?new FileInfo(State.LogName).Length:0;
         if(mode=="rgn-crash"){child=Launch("--trial","fill","8");bool saw=false;var sw=Stopwatch.StartNew();
           while(sw.ElapsedMilliseconds<12000&&!child.HasExited){if(File.Exists(State.FileName)){var rr=N.Region(hwnd);if(rr!=null&&BitConverter.ToInt32(rr,8)==0){saw=true;break;}}Thread.Sleep(4);}
           Must(saw,"empty temporary window region not observed");child.Kill();child.WaitForExit(5000);Must(Until(()=>LogSince(off,"watchdog: host exited")&&!File.Exists(State.FileName),7000),"watchdog did not restore interrupted geometry");Thread.Sleep(360);
           using(var c=Take("watchdog restored")){CheckAfter(a,c);Must(c.runtime==a.runtime&&c.view.Same(a.view),"chat layout changed");
               string after=c.edits;if(after!=a.edits){Until(()=>{after=Editors();return after==a.edits;},2700);Say("post-settle composer="+after);}
               Must(after!="unavailable"&&after==a.edits,"native composer identity was not stable in this observation");
               Say("PASS killed only our trial process while the real target had an empty region; original region, WINDOWPLACEMENT, renderer and native composer verified");}return 0;}
         child=Launch("--start");Must(Until(()=>LogSince(off,"ready pid="+child.Id+" keys=Ctrl+Alt+Z,Ctrl+Alt+Esc"),7500),"host did not register both hotkeys");Chord(0x5a);Must(Until(()=>LogSince(off,"active keep actual="),14000),"toggle did not enter");Thread.Sleep(340);
         using(var b=Take("zen")){Must(Same(a,b),"keep changed native window");Must(a.edits!="unavailable"&&a.edits==b.edits,"native editor identity/geometry changed");Must(Ink(b.band)<Ink(a.band)*.03 && Ink(b.rail)<Ink(a.rail)*.03&&Ink(b.icon)<Ink(a.icon)*.03,"chrome still visible in actual pixels");
           Say("native sample difference: discussion="+Diff(a.text,b.text).ToString("F5")+"%, editor area="+Diff(a.editor,b.editor).ToString("F5")+"%; unchanged-content check: "+AnchorDiff(a,b));
           if(mode=="keys")Sheet(a,b);
           if(mode=="crash"){child.Kill();child.WaitForExit(4000);Must(Until(()=>LogSince(off,"watchdog: host exited")&&!File.Exists(State.FileName),6500),"watchdog did not restore");}
           else if(mode=="keys"){Chord(0x1b);Must(Until(()=>LogSince(off,"emergency hotkey")&&!File.Exists(State.FileName),6500),"emergency failed");}
           else if(mode=="toggle"){Chord(0x5a);Must(Until(()=>LogSince(off,"restored (toggle)")&&!File.Exists(State.FileName),6500),"toggle exit failed");}
           else throw new Exception("unknown mode");
           Thread.Sleep(310);using(var c=Take("restored")){CheckAfter(a,c);Must(a.edits==c.edits,"native editor did not survive");Must(Ink(c.band)>Ink(a.band)*.75&&Ink(c.rail)>Ink(a.rail)*.75,"original chrome did not return");
               Say("post-restore sample difference: discussion="+Diff(a.text,c.text).ToString("F5")+"%, editor area="+Diff(a.editor,c.editor).ToString("F5")+"%; unchanged-content check: "+AnchorDiff(a,c));Say("PASS real desktop / "+mode);}
         }}return 0;
     }catch(Exception e){Say("FAIL "+e.GetBaseException().Message);return 1;}finally{if(child!=null&&!child.HasExited){using(var q=Launch("--quit"))q.WaitForExit(12000);child.WaitForExit(12000);}if(child!=null&&File.Exists(State.FileName)){using(var r=Launch("--restore"))r.WaitForExit(12000);}if(child!=null)child.Dispose();}}
}
