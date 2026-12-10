using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Automation;

namespace ChatGPTZen {
internal sealed class Settings {
    internal string Mode="keep",Layout="auto";internal int Left=52,Top=90,Right=0,Bottom=0;
    internal static Settings Load(){var s=new Settings();var f=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"settings.ini");if(!File.Exists(f))return s;
        foreach(var line in File.ReadAllLines(f)){var v=line.Trim();if(v.Length==0||v.StartsWith("#")||v.StartsWith(";"))continue;var kv=v.Split(new[]{'='},2);if(kv.Length!=2)throw new Exception("settings.ini 有一行缺少等号。");var k=kv[0].Trim().ToLowerInvariant();v=kv[1].Trim().ToLowerInvariant();
            if(k=="mode"&&(v=="keep"||v=="fill"))s.Mode=v;
            else if(k=="layout"&&(v=="auto"||v=="manual"))s.Layout=v;
            else if(k=="left"||k=="top"||k=="right"||k=="bottom"){int n;if(!Int32.TryParse(v,out n)||n<0||n>1200)throw new Exception("裁剪边距超出范围。");if(k=="left")s.Left=n;if(k=="top")s.Top=n;if(k=="right")s.Right=n;if(k=="bottom")s.Bottom=n;}
            else throw new Exception("settings.ini 中有未知设置：" + k);}
        return s;}
}
internal sealed class Body {
    internal Box Area;internal string Via;internal string Scroll="unavailable",Runtime="unavailable";
    internal Body(Box b,string via){Area=b;Via=via;}
}
internal static class Layout {
    internal static Box FromUI(System.Windows.Rect r){if(r.IsEmpty||Double.IsInfinity(r.Width)||Double.IsInfinity(r.Height))return new Box();return new Box((int)Math.Ceiling(r.Left-.001),(int)Math.Ceiling(r.Top-.001),(int)Math.Floor(r.Right+.001),(int)Math.Floor(r.Bottom+.001));}
    internal static bool Plausible(Box body,Box client){return body.Valid&&body.W>=Math.Min(client.W*.35,640)&&body.H>=client.H*.42&&body.Inter(client).Same(body)&&body.B>=client.B-Math.Max(24,client.H*.035);}
    static Body Read(IntPtr h,Box c,Box visible){if(!visible.Valid)return null;
        var watch=Stopwatch.StartNew();
        foreach(var v in new[]{new[]{.50,.52},new[]{.38,.64},new[]{.66,.38},new[]{.48,.77},new[]{.33,.47}}){
            Pt p=new Pt(visible.L+(int)(visible.W*v[0]),visible.T+(int)(visible.H*v[1]));if(N.Root(N.WindowFromPoint(p))!=h)continue;
            try{var e=AutomationElement.FromPoint(new System.Windows.Point(p.X,p.Y));Body best=null;string scroll="unavailable";
                for(int i=0;e!=null&&i<52&&watch.ElapsedMilliseconds<2600;i++,e=TreeWalker.RawViewWalker.GetParent(e)){
                    var v0=e.Current;if(v0.ControlType==ControlType.Window)break;string cls=v0.ClassName??"";
                    bool pane=cls.Split(' ').Any(x=>x=="group/thread-scroll-layout"||x.StartsWith("thread-scroll-layout",StringComparison.Ordinal));
                    bool sc=cls.Split(' ').Any(x=>x.StartsWith("scrollContainer-",StringComparison.Ordinal));
                    if(!sc&&!pane)continue;Box b=FromUI(v0.BoundingRectangle);if(!Plausible(b,c))continue;
                    object pattern;if(sc&&e.TryGetCurrentPattern(ScrollPattern.Pattern,out pattern)){var ss=((ScrollPattern)pattern).Current;if(ss.VerticallyScrollable)scroll=ss.VerticalScrollPercent.ToString("F5",CultureInfo.InvariantCulture);}
                    if(pane){best=new Body(b,"UIA thread-scroll-layout");best.Runtime=String.Join(".",e.GetRuntimeId().Select(k=>k.ToString()).ToArray());break;}
                    // A generic scroller could be a file preview or a side pane. Never use it on its own.
                }
                if(best!=null){best.Scroll=scroll;return best;}
            }catch(ElementNotAvailableException){}catch(InvalidOperationException){}catch(System.Runtime.InteropServices.COMException){}
            if(watch.ElapsedMilliseconds>=2600)break;
        }
        return ReadShell(h,c);}
    sealed class Shell {internal Box Rail,Header;internal bool ChatActions;internal int Count;}
    static void InspectShell(AutomationElement e,Shell s,Box c,int depth,int dpi){
        if(e==null||depth>5||s.Count++>160)return;var v=e.Current;Box b=FromUI(v.BoundingRectangle);string cl=v.ClassName??"";
        var tokens=cl.Split(' ');if(tokens.Contains("group/sidebar-rail"))s.Rail=b;if(tokens.Contains("shell-header-controls"))s.Header=b;if(tokens.Contains("conversation-header-control"))s.ChatActions=true;
        if(s.Rail.Valid&&s.Header.Valid&&s.ChatActions)return;
        if(!b.Valid||b.T>c.T+200*dpi/96||b.B<c.T||tokens.Any(x=>x.StartsWith("scrollContainer-",StringComparison.Ordinal)||x=="group/thread-scroll-layout"))return;
        if(v.ControlType==ControlType.Text||v.ControlType==ControlType.Button||v.ControlType==ControlType.Edit||v.ControlType==ControlType.Hyperlink)return;
        var walker=TreeWalker.ControlViewWalker;var ch=walker.GetFirstChild(e);while(ch!=null&&s.Count<160&&!(s.Rail.Valid&&s.Header.Valid&&s.ChatActions)){InspectShell(ch,s,c,depth+1,dpi);ch=walker.GetNextSibling(ch);}
    }
    static Body ReadShell(IntPtr h,Box c){try{
        var top=AutomationElement.FromHandle(h);var root=top.FindFirst(TreeScope.Descendants,new PropertyCondition(AutomationElement.AutomationIdProperty,"root"));if(root==null)return null;
        var s=new Shell();int dpi=(int)N.GetDpiForWindow(h);InspectShell(root,s,c,0,dpi);
        if(!s.Rail.Valid||!s.Header.Valid||!s.ChatActions||s.Header.L<s.Rail.R-2||s.Header.B<=c.T||s.Header.B>c.T+200*dpi/96)return null;
        // Header buttons end a few pixels before the right edge even without a side panel.
        int right=c.R-s.Header.R<=12*dpi/96?c.R:s.Header.R;
        var b=new Box(s.Header.L,s.Header.B,right,c.B);return Plausible(b,c)?new Body(b,"UIA conversation header + navigation rail"):null;
        }catch(ElementNotAvailableException){return null;}catch(InvalidOperationException){return null;}catch(System.Runtime.InteropServices.COMException){return null;}}
    internal static Body ShellProbe(IntPtr h){return ReadShell(h,N.Client(h));}
    internal static Body Get(IntPtr h,Settings cfg){Box c=N.Client(h),m=N.Info(N.MonitorFromWindow(h,2)).area;int dpi=(int)N.GetDpiForWindow(h);if(dpi<=0)throw new Exception("无法读取目标窗口的 DPI。");
        if(cfg.Layout=="manual"){var b=Insets(c,dpi,cfg.Left,cfg.Top,cfg.Right,cfg.Bottom);if(!PlausibleManual(b,c))throw new Exception("手动边距留下的正文区域过小。");return new Body(b,"manual DIP");}
        var task=Task.Factory.StartNew(()=>{N.SetThreadDpiAwarenessContext(new IntPtr(-4));return Read(h,c,c.Inter(m));},CancellationToken.None,TaskCreationOptions.None,TaskScheduler.Default);
        if(task.Wait(3500)&&task.Result!=null)return task.Result;
        // Chromium may expose only its root on the first cold UIA query.
        var retry=Task.Factory.StartNew(()=>{N.SetThreadDpiAwarenessContext(new IntPtr(-4));Thread.Sleep(180);return Read(h,c,c.Inter(m));},CancellationToken.None,TaskCreationOptions.None,TaskScheduler.Default);
        if(retry.Wait(3400)&&retry.Result!=null)return retry.Result;
        throw new Exception("没有识别出会话正文，未猜测边界。请打开对话并关闭遮挡窗口，或在 settings.ini 中校准手动边距。");}
    static bool PlausibleManual(Box b,Box c){return c.Contains(b)&&b.W>=280&&b.H>=200;}
    internal static Box Insets(Box client,int dpi,int l,int t,int r,int b){Func<int,int> scale=k=>(int)Math.Round(k*dpi/96.0,MidpointRounding.AwayFromZero);return new Box(client.L+scale(l),client.T+scale(t),client.R-scale(r),client.B-scale(b));}
    internal static bool CrossesOther(MonitorInfo target,Box extent,IEnumerable<MonitorInfo> displays){return displays.Any(m=>m.device!=target.device&&m.area.Inter(extent).Valid);}
    internal static Box Fill(Box mon,Box window,Box body){return new Box(mon.L-(body.L-window.L),mon.T-(body.T-window.T),mon.R+(window.R-body.R),mon.B+(window.B-body.B));}
}
}
