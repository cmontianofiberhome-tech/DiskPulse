using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Windows.Forms;
namespace DiskPulse {
  internal static class MeterTheme {
  static bool Light{get{try{using(var k=Microsoft.Win32.Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize"))return k!=null&&Convert.ToInt32(k.GetValue("SystemUsesLightTheme",0))==1;}catch{return false;}}}
  internal static bool High{get{return SystemInformation.HighContrast;}}
  internal static bool IsLight{get{return Light;}}
  internal static Color Text{get{return High?SystemColors.WindowText:Light?Color.FromArgb(32,38,46):Color.FromArgb(244,245,247);}}
  internal static Color Accent{get{return High?SystemColors.Highlight:Light?Color.FromArgb(0,116,95):Color.FromArgb(116,226,192);}}
  internal static Color Warning{get{return High?SystemColors.Highlight:Light?Color.FromArgb(157,76,4):Color.FromArgb(255,189,91);}}
  internal static Color Track{get{return High?SystemColors.GrayText:Light?Color.FromArgb(140,154,163):Color.FromArgb(93,100,108);}}
  internal static Color Background{get{return High?SystemColors.Window:Color.FromArgb(1,Light?Color.White:Color.Black);}}
  internal static Color AccentAt(int i){if(High)return SystemColors.WindowText;if(!Light)return DriveColors.At(i);Color[] c={Color.FromArgb(0,111,86),Color.FromArgb(25,99,184),Color.FromArgb(160,76,5),Color.FromArgb(117,58,151)};return c[i%c.Length];}
 }
 internal sealed class DriveCell {internal string Root;internal Sample Value;}
 internal sealed class Chip:Form {
  readonly bool hidden;ShellWatch watch;IntPtr parent;Rectangle placed;float scale=1;bool painted;string key="";
  readonly ToolTip tip=new ToolTip{ShowAlways=true};List<DriveCell> cells=new List<DriveCell>();
  public int Inset=-1;public bool OnBar=true;public bool BarActual{get{return IsHandleCreated&&parent!=IntPtr.Zero&&NativeShell.GetParent(Handle)==parent&&NativeShell.IsWindowVisible(Handle)&&painted;}}
  public string Status="Waiting for a confirmed free taskbar gap.";
  public event EventHandler Opened,PositionChanged,PressBegan;public bool PressActive{get{return pressed;}}
  bool pressed,dragged;int firstX,firstLeft;
  internal Chip(bool test){hidden=test;AutoScaleMode=AutoScaleMode.None;Text="DiskPulse";FormBorderStyle=FormBorderStyle.None;ShowInTaskbar=false;StartPosition=FormStartPosition.Manual;DoubleBuffered=true;Cursor=Cursors.Hand;AccessibleRole=AccessibleRole.PushButton;if(!test)watch=new ShellWatch();var ignored=Handle;
   MouseDown+=(s,e)=>{if(e.Button!=MouseButtons.Left)return;pressed=true;dragged=false;if(PressBegan!=null)PressBegan(this,e);firstX=MousePosition.X;firstLeft=NativeShell.Bounds(Handle).Left;Capture=true;};
   MouseMove+=(s,e)=>{if(!pressed||hidden)return;int dx=MousePosition.X-firstX;if(!dragged&&Math.Abs(dx)<4)return;dragged=true;var b=NativeShell.Bounds(parent);Inset=Math.Max(0,b.Right-Width-firstLeft-dx);Arrange(true);};
   MouseUp+=(s,e)=>{if(!pressed||e.Button!=MouseButtons.Left)return;pressed=false;Capture=false;if(dragged){if(PositionChanged!=null)PositionChanged(this,e);}else if(Opened!=null)Opened(this,e);};
  }
  protected override bool ShowWithoutActivation{get{return true;}}
  protected override CreateParams CreateParams{get{var p=base.CreateParams;p.ExStyle|=0x08000080;if(parent!=IntPtr.Zero){p.Parent=parent;p.Style=(p.Style&0x7fffffff)|0x40000000;p.ExStyle|=0x80000;}return p;}}
  protected override void OnHandleCreated(EventArgs e){base.OnHandleCreated(e);painted=false;}
  internal static Size Desired(int n,float s,int barHeight){return Desired(n,s,barHeight,new MeterLook());}
  internal static Size Desired(int n,float s,int barHeight,MeterLook look){int col=6*look.FontSize+look.BarLength+22;int w=NativeShell.Px(n<=2?col:2*col+6,s);int requested=n==1?Math.Max(28,look.FontSize+10):Math.Max(34,2*(look.FontSize+5)+look.RowSpacing);int h=Math.Min(barHeight-2,NativeShell.Px(requested,s));return new Size(w,Math.Max(0,h));}
  internal static Rectangle[] Cells(int n,Size size){return Cells(n,size,1,0);}
  internal static Rectangle[] Cells(int n,Size size,float scale,int rowSpacing){n=Math.Max(1,Math.Min(4,n));var arr=new Rectangle[n];int rows=n==1?1:2,cols=n<=2?1:2;int gap=rows==1?0:Math.Min(Math.Max(0,size.Height-24),NativeShell.Px(rowSpacing,scale));int h=size.Height-gap;
   for(int i=0;i<n;i++){int c=i/rows,r=i%rows;arr[i]=Rectangle.FromLTRB(c*size.Width/cols,r*h/rows+r*gap,(c+1)*size.Width/cols,(r+1)*h/rows+r*gap);}return arr;}
  internal void Display(List<DriveCell> data,int lowGiB,MeterLook appearance){cells=data.Take(4).ToList();LowGiB=lowGiB;look=appearance.Copy();look.Normalize();string k=string.Join("|",cells.Select(c=>c.Root+":"+(c.Value==null?"?":c.Value.Free+"/"+c.Value.Total)))+":"+lowGiB+":"+MeterTheme.IsLight+":"+MeterTheme.High+":"+look.Key();if(k!=key){key=k;painted=false;tip.SetToolTip(this,string.Join("\n",cells.Select(c=>c.Root+" "+(c.Value==null?"Unavailable":Core.Size(c.Value.Free)+" free")))+"\nClick to open DiskPulse; drag to reposition.");AccessibleName="DiskPulse; "+string.Join(", ",cells.Select(c=>c.Root+" "+(c.Value==null?"unavailable":Core.Size(c.Value.Free)+" free")));}}
  int LowGiB=10;MeterLook look=new MeterLook();
  internal void Arrange(bool enabled){
   if(hidden){Status="Test mode; no live taskbar changes.";return;}
   if(!enabled){Remove();Status="Hidden by preference; tray remains active.";return;}
   var bar=NativeShell.FindWindow("Shell_TrayWnd",null);var r=NativeShell.Bounds(bar);
   if(bar==IntPtr.Zero||!NativeShell.IsWindow(bar)||r.Height<20||cells.Count==0){Remove();Status="No supported visible taskbar; tray only.";return;}
   var nextScale=Math.Max(1f,NativeShell.GetDpiForWindow(bar)/96f);
   var size=Desired(cells.Count,nextScale,r.Height,look);
   if(size.Height<NativeShell.Px(cells.Count>=2?32:24,nextScale)){Remove();Status="Taskbar too short for selected drive count; tray only.";return;}
   var me=IsHandleCreated?Handle:IntPtr.Zero;var target=NativeShell.Available(bar,me,watch.Latest,size,Math.Max(3,NativeShell.Px(4,nextScale)),Inset);
   if(target.IsEmpty){Remove();Status="No verified gap for "+cells.Count+" drive(s); tray only.";return;}
   if(parent!=bar||!IsHandleCreated||NativeShell.GetParent(Handle)!=bar){
    Hide();parent=bar;var hwnd=Handle;NativeShell.SetStyle(hwnd,-16,new IntPtr((NativeShell.GetStyle(hwnd,-16).ToInt64()&~0x80000000L)|0x40000000L));NativeShell.SetStyle(hwnd,-20,new IntPtr((NativeShell.GetStyle(hwnd,-20).ToInt64()&~0x8L)|0x80000L|0x08000080L));NativeShell.SetParent(hwnd,bar);
    if(NativeShell.GetParent(hwnd)!=bar){Remove();Status="Could not attach native child; tray only.";return;}painted=false;
   }
   if(!Visible)Show();
   if(placed!=target||NativeShell.Bounds(Handle)!=target||!NativeShell.IsWindowVisible(Handle)){
    if(!NativeShell.SetWindowPos(Handle,IntPtr.Zero,target.Left-r.Left,target.Top-r.Top,target.Width,target.Height,0x50)){Remove();Status="Could not position taskbar child; tray only.";return;}placed=target;painted=false;
   }
   if(nextScale!=scale){scale=nextScale;painted=false;}
   if(!painted){painted=NativeLayer.Paint(Handle,target.Size,g=>DrawMeter(g,target.Size,scale,cells,LowGiB,look));if(!painted){Remove();Status="Taskbar composition unavailable; tray only.";return;}}
   Status=BarActual?"Native taskbar child; "+cells.Count+" drive(s).":"Taskbar child not visible; tray remains active.";
  }
  void Remove(){Hide();if(parent!=IntPtr.Zero){var hwnd=Handle;NativeShell.SetParent(hwnd,IntPtr.Zero);NativeShell.SetStyle(hwnd,-16,new IntPtr((NativeShell.GetStyle(hwnd,-16).ToInt64()&~0x40000000L)|0x80000000L));parent=IntPtr.Zero;}placed=Rectangle.Empty;painted=false;}
  internal static void DrawMeter(Graphics g,Size size,float scale,List<DriveCell> values,int low){DrawMeter(g,size,scale,values,low,new MeterLook());}
  internal static void DrawMeter(Graphics g,Size size,float scale,List<DriveCell> values,int low,MeterLook look){
   if(values.Count==0||size.Width<30||size.Height<10)return;g.SmoothingMode=SmoothingMode.AntiAlias;g.TextRenderingHint=System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
   if(look.Background||MeterTheme.High){Color fill=MeterTheme.High?SystemColors.Window:MeterTheme.IsLight?Color.FromArgb(238,241,246):Color.FromArgb(28,37,46);int alpha=MeterTheme.High?255:Math.Max(1,(int)Math.Round(255*(100-look.Transparency)/100.0));using(var bg=new SolidBrush(Color.FromArgb(alpha,fill)))using(var shape=Style.Round(new RectangleF(0,0,size.Width,size.Height),NativeShell.Px(4,scale)))g.FillPath(bg,shape);}
   var boxes=Cells(values.Count,size,scale,look.RowSpacing);float px=Math.Max(8,Math.Min(NativeShell.Px(look.FontSize,scale),boxes.Min(b=>b.Height)-2));
   using(var f=new Font("Segoe UI",px,FontStyle.Bold,GraphicsUnit.Pixel))using(var fmt=new StringFormat(StringFormat.GenericTypographic)){fmt.Alignment=StringAlignment.Near;fmt.LineAlignment=StringAlignment.Center;fmt.FormatFlags|=StringFormatFlags.NoWrap;
    for(int i=0;i<values.Count;i++){var b=boxes[i];var c=values[i];var v=c.Value;bool danger=v!=null&&v.Free<low*Core.GiB;Color accent=danger?MeterTheme.Warning:MeterTheme.AccentAt(i);
     float pad=NativeShell.Px(7,scale),label=Math.Max(NativeShell.Px(24,scale),px*1.8f),barW=NativeShell.Px(look.BarLength,scale),barH=Math.Max(2,Math.Min(NativeShell.Px(look.BarThickness,scale),b.Height/2f));float by=b.Y+(b.Height-barH)/2f;string name=c.Root.TrimEnd('\\');string read=v==null?"N/A":Compact(v.Free);
     using(var ink=new SolidBrush(accent)){g.DrawString(name,f,ink,new RectangleF(b.X+pad,b.Y,label,b.Height),fmt);float rx=b.X+pad+label,available=b.Width-pad*2-label-barW-NativeShell.Px(4,scale);float fitted=Math.Max(7,Math.Min(px,px*available/Math.Max(1,g.MeasureString(read,f).Width)));
      using(var vf=new Font(f.FontFamily,fitted,FontStyle.Bold,GraphicsUnit.Pixel)){fmt.Alignment=StringAlignment.Far;g.DrawString(read,vf,ink,new RectangleF(rx,b.Y,Math.Max(2,available),b.Height),fmt);fmt.Alignment=StringAlignment.Near;}
      float bx=b.Right-pad-barW;Color track=MeterTheme.High?SystemColors.GrayText:Color.FromArgb(85,accent);using(var rail=new SolidBrush(track))using(var path=Style.Round(new RectangleF(bx,by,barW,barH),barH/2))g.FillPath(rail,path);
      if(v!=null&&v.Total>0){float w=Math.Max(barH,barW*(float)Math.Min(1,v.Free/(double)v.Total));using(var fill=Style.Round(new RectangleF(bx,by,w,barH),barH/2))g.FillPath(ink,fill);}
     }
    }
   }
  }
  static string Compact(long b){double n=b/(double)Core.GiB;if(n>=1024)return (n/1024).ToString("0.0")+" TiB";if(n>=100)return n.ToString("0")+" GiB";if(n>=1)return n.ToString("0.0")+" GiB";return (b/1048576.0).ToString("0")+" MiB";}
  protected override void OnPaint(PaintEventArgs e){base.OnPaint(e);if(cells.Count>0)DrawMeter(e.Graphics,ClientSize,scale,cells,LowGiB,look);}
  protected override void Dispose(bool disposing){if(disposing){if(watch!=null)watch.Dispose();if(tip!=null)tip.Dispose();}base.Dispose(disposing);}
 }
}
