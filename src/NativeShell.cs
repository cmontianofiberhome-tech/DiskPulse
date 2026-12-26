using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Imaging;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Windows.Automation;
using System.Windows.Forms;
namespace DiskPulse {
 // Only our own form is reparented; Explorer is never injected into or modified.
 internal static class NativeShell {
  [StructLayout(LayoutKind.Sequential)]internal struct R {internal int L,T,Ri,B;}
  internal delegate bool Visit(IntPtr w,IntPtr u);
  [DllImport("user32.dll",CharSet=CharSet.Unicode)]internal static extern IntPtr FindWindow(string c,string n);
  [DllImport("user32.dll")]internal static extern bool EnumChildWindows(IntPtr w,Visit v,IntPtr u);
  [DllImport("user32.dll")]internal static extern bool IsWindowVisible(IntPtr w);
  [DllImport("user32.dll")]internal static extern bool IsWindow(IntPtr w);
  [DllImport("user32.dll")]internal static extern IntPtr GetParent(IntPtr w);
  [DllImport("user32.dll")]internal static extern IntPtr SetParent(IntPtr w,IntPtr p);
  [DllImport("user32.dll")]internal static extern int GetWindowThreadProcessId(IntPtr w,out int pid);
  [DllImport("user32.dll")]internal static extern uint GetDpiForWindow(IntPtr w);
  [DllImport("user32.dll",CharSet=CharSet.Unicode)]internal static extern int GetClassName(IntPtr w,StringBuilder b,int len);
  [DllImport("user32.dll")]static extern bool GetWindowRect(IntPtr w,out R r);
  [DllImport("user32.dll",EntryPoint="GetWindowLongPtrW")]internal static extern IntPtr GetStyle(IntPtr w,int f);
  [DllImport("user32.dll",EntryPoint="SetWindowLongPtrW")]internal static extern IntPtr SetStyle(IntPtr w,int f,IntPtr v);
  [DllImport("user32.dll")]internal static extern bool SetWindowPos(IntPtr w,IntPtr z,int x,int y,int cx,int cy,uint flags);
  [DllImport("user32.dll")]internal static extern bool SetProcessDpiAwarenessContext(IntPtr c);
  [DllImport("user32.dll")]internal static extern IntPtr GetForegroundWindow();
  [DllImport("user32.dll")]static extern short GetAsyncKeyState(int key);
  [DllImport("user32.dll")]static extern bool GetCursorPos(out Point point);
  internal static bool PointerPosition(out Point point){return GetCursorPos(out point);}
  internal static bool PointerState(out Point point,out int down,out int recent){down=recent=0;int[] keys={1,2,4};for(int i=0;i<keys.Length;i++){short state=GetAsyncKeyState(keys[i]);if((state&0x8000)!=0)down|=1<<i;if((state&1)!=0)recent|=1<<i;}return GetCursorPos(out point);}
  internal static Rectangle Bounds(IntPtr w){R r;return w!=IntPtr.Zero&&GetWindowRect(w,out r)?Rectangle.FromLTRB(r.L,r.T,r.Ri,r.B):Rectangle.Empty;}
  internal static string Class(IntPtr w){var b=new StringBuilder(120);GetClassName(w,b,b.Capacity);return b.ToString();}
  internal static int Px(float v,float scale){return (int)Math.Round(v*scale);}
  internal static Rectangle SelectGap(Rectangle bar,int end,List<Rectangle> occupied,Size sz,int gap,int inset){
   if(bar.Width<bar.Height||bar.Height<sz.Height+2||sz.Width<=0||end>bar.Right||end<=bar.Left)return Rectangle.Empty;
   var free=new List<Rectangle>();int left=bar.Left;foreach(var r in occupied.OrderBy(x=>x.Left)){
    if(r.Right<=left||r.Left>=end||!r.IntersectsWith(bar))continue;
    int right=Math.Min(end,r.Left);if(right-left>=sz.Width+gap*2)free.Add(new Rectangle(left+gap,bar.Top+(bar.Height-sz.Height)/2,right-left-2*gap,sz.Height));
    left=Math.Max(left,r.Right);
   }
   if(end-left>=sz.Width+gap*2)free.Add(new Rectangle(left+gap,bar.Top+(bar.Height-sz.Height)/2,end-left-gap*2,sz.Height));
   if(free.Count==0)return Rectangle.Empty;
   var pref=inset<0?bar.Right:bar.Right-sz.Width-inset;Rectangle pick=Rectangle.Empty;long best=long.MaxValue;
   foreach(var f in free){var x=Math.Min(f.Right-sz.Width,Math.Max(f.Left,pref));long dist=Math.Abs((long)x-pref);if(dist<best){best=dist;pick=new Rectangle(x,f.Top,sz.Width,sz.Height);}}
   return pick;
  }
  internal static Rectangle Available(IntPtr bar,IntPtr own,ShellButtons map,Size size,int gap,int inset){
   Rectangle b=Bounds(bar);if(map==null||!map.Fits(bar,b)||!IsWindowVisible(bar))return Rectangle.Empty;
   int end=b.Right;bool tray=false;int explorer;GetWindowThreadProcessId(bar,out explorer);
   var taken=new List<Rectangle>(map.Items);
   EnumChildWindows(bar,(w,u)=>{
    if(w==own||!IsWindowVisible(w))return true;var r=Bounds(w);if(!r.IntersectsWith(b)||r.Width<2)return true;
    var cls=Class(w);if(cls=="TrayNotifyWnd"){end=Math.Min(end,r.Left);tray=true;}
    else if(GetParent(w)==bar){int pid;GetWindowThreadProcessId(w,out pid);if(pid!=explorer&&r.Width<b.Width/2)taken.Add(r);}return true;
   },IntPtr.Zero);
   return tray?SelectGap(b,end,taken,size,gap,inset):Rectangle.Empty;
  }
 }
 internal sealed class ShellButtons {
  readonly IntPtr bar;readonly Rectangle bounds;readonly Stopwatch age=Stopwatch.StartNew();internal readonly List<Rectangle> Items=new List<Rectangle>();
  ShellButtons(IntPtr b,Rectangle r){bar=b;bounds=r;}
  internal bool Fits(IntPtr b,Rectangle r){return bar==b&&bounds==r&&age.ElapsedMilliseconds<3500&&Items.Count>0;}
  internal static ShellButtons Read(){
   var b=NativeShell.FindWindow("Shell_TrayWnd",null);var rect=NativeShell.Bounds(b);if(b==IntPtr.Zero||rect.IsEmpty)return null;
   IntPtr site=IntPtr.Zero;
   NativeShell.EnumChildWindows(b,(w,u)=>{if(NativeShell.IsWindowVisible(w)&&NativeShell.Class(w)=="Windows.UI.Input.InputSite.WindowClass"){site=w;return false;}return true;},IntPtr.Zero);
   if(site==IntPtr.Zero)return null;var root=AutomationElement.FromHandle(site);if(root==null)return null;var result=new ShellButtons(b,rect);bool found=false;
   // Read only bounding geometry/control classes, not window titles or text.
   var req=new CacheRequest{AutomationElementMode=AutomationElementMode.None,TreeScope=TreeScope.Element};req.Add(AutomationElement.BoundingRectangleProperty);req.Add(AutomationElement.IsOffscreenProperty);req.Add(AutomationElement.ClassNameProperty);
   using(req.Activate()){
    var controls=root.FindAll(TreeScope.Descendants,new OrCondition(new PropertyCondition(AutomationElement.ControlTypeProperty,ControlType.Button),new PropertyCondition(AutomationElement.ControlTypeProperty,ControlType.ListItem),new PropertyCondition(AutomationElement.ControlTypeProperty,ControlType.Edit)));
    foreach(AutomationElement e in controls){var c=e.Cached;if(c.IsOffscreen)continue;var q=c.BoundingRectangle;if(q.IsEmpty||q.Width<=0||q.Height<=0)continue;var r=Rectangle.FromLTRB((int)Math.Floor(q.Left),(int)Math.Floor(q.Top),(int)Math.Ceiling(q.Right),(int)Math.Ceiling(q.Bottom));if(!r.IntersectsWith(rect))continue;if(c.ClassName.StartsWith("Taskbar.TaskList",StringComparison.Ordinal))found=true;result.Items.Add(r);}
   }
   if(found)return result;
   // Some supported desktop builds expose an actual legacy task-list window.
   // Its full rectangle is occupied; no guessing if it cannot be found.
   return null;
  }
 }
 internal sealed class ShellWatch:IDisposable {
  readonly System.Threading.Timer timer;int running;volatile bool stop;ShellButtons current;
  internal ShellButtons Latest{get{return Volatile.Read(ref current);}}
  internal ShellWatch(){timer=new System.Threading.Timer(Tick,null,0,700);}
  void Tick(object s){if(stop||Interlocked.Exchange(ref running,1)!=0)return;try{Volatile.Write(ref current,ShellButtons.Read());}catch{Volatile.Write(ref current,null);}finally{Interlocked.Exchange(ref running,0);}}
  public void Dispose(){stop=true;timer.Dispose();}
 }
 internal static class NativeLayer {
  [StructLayout(LayoutKind.Sequential,Pack=1)]struct Blend{public byte Operation,Flags,Opacity,AlphaFormat;}
  [StructLayout(LayoutKind.Sequential)]struct Info{public int Header,Width,Height;public ushort Planes,Depth;public int Compression,Bytes,X,Y,Used,Important;}
  [DllImport("user32.dll")]static extern bool UpdateLayeredWindow(IntPtr w,IntPtr dest,IntPtr origin,ref Size size,IntPtr source,ref Point at,int key,ref Blend blend,int flags);
  [DllImport("gdi32.dll")]static extern IntPtr CreateCompatibleDC(IntPtr source);
  [DllImport("gdi32.dll")]static extern IntPtr CreateDIBSection(IntPtr dc,ref Info info,int usage,out IntPtr bits,IntPtr section,int offset);
  [DllImport("gdi32.dll")]static extern IntPtr SelectObject(IntPtr dc,IntPtr o);
  [DllImport("gdi32.dll")]static extern bool DeleteObject(IntPtr o);
  [DllImport("gdi32.dll")]static extern bool DeleteDC(IntPtr dc);
  internal static bool Paint(IntPtr w,Size size,Action<Graphics> draw){
   if(size.Width<=0||size.Height<=0)return false;var dc=CreateCompatibleDC(IntPtr.Zero);if(dc==IntPtr.Zero)return false;IntPtr dib=IntPtr.Zero,old=IntPtr.Zero;
   try{var info=new Info{Header=40,Width=size.Width,Height=-size.Height,Planes=1,Depth=32};IntPtr pixels;dib=CreateDIBSection(dc,ref info,0,out pixels,IntPtr.Zero,0);if(dib==IntPtr.Zero||pixels==IntPtr.Zero)return false;
    using(var b=new Bitmap(size.Width,size.Height,size.Width*4,PixelFormat.Format32bppPArgb,pixels))using(var g=Graphics.FromImage(b)){g.Clear(MeterTheme.Background);draw(g);}
    old=SelectObject(dc,dib);var blend=new Blend{Opacity=255,AlphaFormat=1};var p=Point.Empty;return UpdateLayeredWindow(w,IntPtr.Zero,IntPtr.Zero,ref size,dc,ref p,0,ref blend,2);
   }finally{if(old!=IntPtr.Zero)SelectObject(dc,old);if(dib!=IntPtr.Zero)DeleteObject(dib);DeleteDC(dc);}
  }
 }
}
