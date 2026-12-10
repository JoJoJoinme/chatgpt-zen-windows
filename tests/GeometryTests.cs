// Uses the production geometry and region routines. Only the test's own hidden HWND is changed.
using System;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using ChatGPTZen;
class GeometryTests {
    static int n;
    static void Check(bool ok,string name){if(!ok)throw new Exception("FAILED "+name);n++;Console.WriteLine("PASS "+name);}
    static MonitorInfo M(string device,Box area,Box work){return new MonitorInfo{device=device,area=area,work=work};}
    [DllImport("gdi32")]static extern int CombineRgn(IntPtr target,IntPtr left,IntPtr right,int mode);
    [STAThread]static int Main(){N.SetProcessDpiAwarenessContext(new IntPtr(-4));
        var primary=M("P",new Box(0,0,3840,2160),new Box(0,0,3840,2088));
        var left=M("L",new Box(-2560,-240,0,1200),new Box(-2500,-200,0,1200));
        var above=M("A",new Box(600,-1080,2520,0),new Box(600,-1040,2520,0));var displays=new[]{primary,left,above};
        foreach(int dpi in new[]{96,120,144,168,192}){Box c=left.area,b=Layout.Insets(c,dpi,52,90,0,0),w=Layout.Fill(c,c,b);int[] widths={52,65,78,91,104},tops={90,113,135,158,180};int i=(dpi-96)/24;
            Check(b.L-c.L==widths[i]&&b.T-c.T==tops[i],"DIP to physical pixels at "+dpi);
            Check(w.L==c.L-widths[i]&&w.T==c.T-tops[i]&&w.R==c.R&&w.B==c.B,"fill overhang and signed origin at "+dpi);
            Check(b.Move(w.L-c.L,w.T-c.T).L==c.L&&b.Move(w.L-c.L,w.T-c.T).T==c.T,"body origin after move at "+dpi);}
        var body=Layout.Insets(primary.area,144,52,90,0,0);var target=Layout.Fill(primary.area,primary.area,body);
        Check(Layout.CrossesOther(primary,target,displays),"left and upper neighbours force safe mode");
        Check(!Layout.CrossesOther(primary,primary.area,displays),"touching edges without overlap");
        Check(!Layout.CrossesOther(primary,target,new[]{primary}),"single-monitor offscreen overhang");
        Check(!left.work.Same(left.area)&&Layout.Fill(left.area,left.area,Layout.Insets(left.area,144,52,90,0,0)).B==1200,"top/left taskbars do not shrink the fullscreen target");
        Check(!primary.area.Contains(new Box(-1,135,3840,2160)),"straddling content is detected");
        using(var form=new Form()){var h=form.Handle;var initial=N.Region(h);var place=N.Placement(h);var rect=N.Rect(h);
            var l=N.CreateRectRgn(3,2,100,60);var r=N.CreateRectRgn(75,24,120,90);if(CombineRgn(l,l,r,2)==0)throw new Exception("test setup failed");N.DeleteObject(r);N.ApplyRegion(h,l);var complex=N.Region(h);
            Check(complex!=null&&BitConverter.ToInt32(complex,8)>1,"read complex HRGN on native test HWND");
            N.Clip(h,new Box());Check(BitConverter.ToInt32(N.Region(h),8)==0,"empty region hides transition");
            N.Clip(h,new Box(10,12,110,90));Check(N.ClipIs(h,new Box(10,12,110,90)),"exact window-relative rectangle");
            N.RestoreRegion(h,complex);Check(N.SameBytes(N.Region(h),complex),"complex region round trip");N.RestoreRegion(h,initial);Check(N.SameBytes(initial,N.Region(h)),"original region round trip");
            N.Position(h,new Box(rect.L+21,rect.T+24,rect.R+75,rect.B+82));N.Position(h,rect);Check(N.Rect(h).Same(rect),"normal test window SetWindowPos round trip");
            int pid;long birth;string fam;Check(!N.Identity(h,out pid,out birth,out fam),"unrelated app is rejected");
        }
        Console.WriteLine(n+" checks passed. No physical second monitor simulated as hardware.");return 0;}
}
