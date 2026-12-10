// Read-only measurement. The title is counted as pixels; no image or text is saved.
using System;using System.Drawing;using System.Drawing.Imaging;using System.Runtime.InteropServices;using ChatGPTZen;
class MaskProbe {
  static int Main(){N.SetProcessDpiAwarenessContext(new IntPtr(-4));var h=N.Target();var mon=N.Info(N.MonitorFromWindow(h,2)).area;var body=Layout.Get(h,Settings.Load()).Area;
    int top=mon.T+(int)Math.Round(36*N.GetDpiForWindow(h)/96.0);int w=mon.R-body.L,z=body.T-top;int ink=0;
    if(w<=0||z<=0||z>500)return 2;using(var bmp=new Bitmap(w,z,PixelFormat.Format32bppRgb)){using(var g=Graphics.FromImage(bmp))g.CopyFromScreen(body.L,top,0,0,bmp.Size);for(int y=0;y<z;y++)for(int x=0;x<w;x++){var c=bmp.GetPixel(x,y);if(Math.Min(c.R,Math.Min(c.G,c.B))<205)ink++;}}
    var s=State.Read();Console.WriteLine("whole title band="+new Box(body.L,top,mon.R,body.T)+" darkPixels="+ink);
    var pt=new Pt(body.L+body.W/2,body.T-10);var hit=N.Root(N.WindowFromPoint(pt));
    Console.WriteLine("title-row hit="+(hit==h?"native ChatGPT":s!=null&&hit.ToInt64()==s.Mask?"Zen margin":"other"));
    if(s!=null&&s.Mask!=0){var mask=new IntPtr(s.Mask);var r=N.Region(mask);var m=N.Rect(mask);Console.WriteLine("actual mask frame="+m);int count=BitConverter.ToInt32(r,8);for(int i=0;i<count;i++){int k=32+i*16;Console.WriteLine("  visible mask rectangle="+new Box(BitConverter.ToInt32(r,k),BitConverter.ToInt32(r,k+4),BitConverter.ToInt32(r,k+8),BitConverter.ToInt32(r,k+12)).Move(m.L,m.T));}
        if(ink!=0||hit!=mask)return 3;}return 0;}
}
