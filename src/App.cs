using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using System.IO;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Runtime.InteropServices;
using System.Reflection;
[assembly: AssemblyTitle("DiskPulse")]
[assembly: AssemblyDescription("Local Windows storage and folder growth monitor")]
[assembly: AssemblyProduct("DiskPulse")]
[assembly: AssemblyCompany("cmontianofiberhome-tech")]
[assembly: AssemblyCopyright("Copyright 2026 cmontianofiberhome-tech")]
[assembly: AssemblyVersion("0.5.5.0")]
[assembly: AssemblyFileVersion("0.5.5.0")]
namespace DiskPulse{
 internal sealed class App:ApplicationContext{
  [DllImport("user32.dll",SetLastError=true)]static extern bool DestroyIcon(IntPtr hIcon);
  public Store Data;public Model M;public Sample Current;public List<Sample> DriveReadings=new List<Sample>();public string[] Available=new string[0];public bool Quitting,Scanning;public string ScanStatus;
  internal Dashboard Dash;internal Chip Meter;internal NotifyIcon Tray;DateTime nextAuto;CancellationTokenSource token;System.Windows.Forms.Timer tick,layoutTick;Icon icon;readonly bool qa;string iconKey="";
  public App(string dir,bool test){qa=test;Data=new Store(dir);M=Data.Load();Available=Core.Drives();if(!Available.Contains(M.Drive))M.Drive=Available.FirstOrDefault()??"C:\\";if(M.DisplayDrives.Count==0)M.DisplayDrives=Available.Take(4).ToList();M.OnBar=true;
   Dash=new Dashboard(this,test);Meter=new Chip(test);Meter.PressBegan+=(s,e)=>CaptureWidgetIntent();Meter.Opened+=(s,e)=>ApplyWidgetIntent();Meter.PositionChanged+=(s,e)=>{widgetIntentKnown=false;M.RightInset=Meter.Inset;Commit();};
   var menu=new ContextMenuStrip();menu.Items.Add("Open DiskPulse",null,(s,e)=>ShowDash());menu.Items.Add("Refresh drive",null,(s,e)=>Poll());menu.Items.Add("Show / hide taskbar widget",null,(s,e)=>{M.Chip=!M.Chip;Commit();RefreshUi();});menu.Items.Add(new ToolStripSeparator());menu.Items.Add("Quit DiskPulse",null,(s,e)=>Quit());
   Tray=new NotifyIcon{Text="DiskPulse",ContextMenuStrip=menu};Tray.MouseClick+=(s,e)=>{if(e.Button==MouseButtons.Left)Toggle();};Meter.ContextMenuStrip=menu;
   ResetAuto();Poll();tick=new System.Windows.Forms.Timer{Interval=10000};tick.Tick+=(s,e)=>{Poll();if(M.AutoScan&&!Scanning&&DateTime.UtcNow>=nextAuto)BeginScan();};tick.Start();layoutTick=new System.Windows.Forms.Timer{Interval=700};layoutTick.Tick+=(s,e)=>{Meter.Arrange(M.Chip);Dash.RefreshPlacement();if(Meter.BarActual)Dash.Reanchor(NativeShell.Bounds(Meter.Handle));};layoutTick.Start();
  }
  bool widgetIntentKnown,widgetWantsOpen;internal void CaptureWidgetIntent(){widgetIntentKnown=true;widgetWantsOpen=!Dash.Visible;}internal void ApplyWidgetIntent(){bool open=widgetIntentKnown?widgetWantsOpen:!Dash.Visible;widgetIntentKnown=false;if(open)ShowDash();else if(Dash.Visible)Dash.Hide();}
  public void Toggle(){if(Dash.Visible)Dash.Hide();else ShowDash();}
  public void ShowDash(){Dash.RefreshDrive();Dash.RefreshFolders();Dash.PlaceAbove(Meter.BarActual?NativeShell.Bounds(Meter.Handle):Rectangle.Empty);Dash.Show();if(!qa)Dash.Activate();}
  public void SelectDrive(string d){M.Drive=d;Commit();Poll();}
  public bool SelectWidgetDrives(IEnumerable<string> drives){var pick=drives.Distinct(StringComparer.OrdinalIgnoreCase).ToList();if(pick.Count<1||pick.Count>4||pick.Any(d=>!Available.Contains(d)))return false;M.DisplayDrives=pick;Commit();Poll();return true;}
  public void ResetAuto(){nextAuto=DateTime.UtcNow.AddMinutes(30);}
  public void Commit(){Data.Save(M);}
  public void Poll(){Available=Core.Drives();DriveReadings=Available.Select(d=>Core.ReadDrive(d)).Where(s=>s!=null).ToList();Current=DriveReadings.FirstOrDefault(s=>s.Drive==M.Drive);bool changed=false;var lows=new List<string>();var old=M.Warned.Count;foreach(var d in Available.Concat(M.DisplayDrives).Concat(new[]{M.Drive}).Distinct(StringComparer.OrdinalIgnoreCase)){var s=DriveReadings.FirstOrDefault(t=>t.Drive==d);changed|=Core.AddSample(M,s);if(Core.LowCross(M,s))lows.Add(d+" "+Core.Size(s.Free));}if(changed||old!=M.Warned.Count)Commit();RefreshUi();if(!qa&&!Tray.Visible)Tray.Visible=true;if(lows.Count>0&&M.Alerts&&!qa)Notify("Low disk space",String.Join("; ",lows)+" available.");}
  void Notify(string title,string msg){if(qa)return;Tray.BalloonTipTitle=title;Tray.BalloonTipText=msg;Tray.BalloonTipIcon=ToolTipIcon.Warning;Tray.ShowBalloonTip(5000);}
  void TrayMeter(){var s=Current;var val=s==null?"?":((int)Math.Floor(s.Free*100.0/s.Total)).ToString();bool low=s!=null&&s.Free<M.LowGiB*Core.GiB;var key=val+"-"+low;if(key!=iconKey){iconKey=key;using(var bmp=new Bitmap(32,32))using(var g=Graphics.FromImage(bmp))using(var f=new Font("Segoe UI",val.Length>2?12:15,FontStyle.Bold,GraphicsUnit.Pixel))using(var ink=new SolidBrush(Style.Text))using(var accent=new SolidBrush(low?Style.Amber:Style.Mint))using(var fmt=new StringFormat{Alignment=StringAlignment.Center,LineAlignment=StringAlignment.Center}){g.Clear(Style.Panel);g.TextRenderingHint=System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;g.DrawString(val,f,ink,new RectangleF(0,0,32,25),fmt);g.FillRectangle(accent,2,26,Math.Max(2,s==null?2:(int)(28*s.Free/(double)s.Total)),4);IntPtr h=bmp.GetHicon();Icon cloned;try{using(var borrowed=Icon.FromHandle(h)){cloned=(Icon)borrowed.Clone();}}finally{DestroyIcon(h);}var old=icon;icon=cloned;Tray.Icon=icon;if(old!=null)old.Dispose();}}
   Tray.Text=s==null?"DiskPulse • drive unavailable":"DiskPulse • "+s.Drive+" "+Core.Size(s.Free)+" free ("+val+"%)";
  }
  public void RefreshUi(){TrayMeter();Meter.Inset=M.RightInset;Meter.Display(M.DisplayDrives.Select(d=>new DriveCell{Root=d,Value=DriveReadings.FirstOrDefault(t=>t.Drive==d)}).ToList(),M.LowGiB,M.Look);Meter.Arrange(M.Chip);Dash.RefreshDrive();}
  public void PickFolder(){if(Scanning){MessageBox.Show(Dash,"Finish or cancel the current scan first.","DiskPulse");return;}if(M.Folders.Count>=20){MessageBox.Show(Dash,"Watch up to 20 folders per workspace.","DiskPulse");return;}using(var pick=new FolderBrowserDialog{Description="Choose a local folder to monitor (not an entire drive).",ShowNewFolderButton=false}){if(pick.ShowDialog(Dash)!=DialogResult.OK)return;var p=Path.GetFullPath(pick.SelectedPath).TrimEnd('\\');if(!Core.ValidFolder(p)){MessageBox.Show(Dash,"Choose a folder on a local fixed drive, not the drive itself.","DiskPulse");return;}if(M.Folders.Any(f=>String.Equals(f.Path,p,StringComparison.OrdinalIgnoreCase)))return;M.Folders.Add(new Watch{Path=p});ScanStatus="Folder added. Select Scan now to record its baseline.";Commit();Dash.RefreshFolders();}}
  public void Unwatch(Watch w){if(Scanning)return;M.Folders.Remove(w);ScanStatus="Folder removed from the watch list. Its files were not changed.";Commit();Dash.RefreshFolders();}
  public void ScanOrCancel(){if(Scanning){if(token!=null)token.Cancel();ScanStatus="Cancelling scan…";Dash.RefreshFolders();}else BeginScan();}
  public async void BeginScan(){if(Scanning||Quitting)return;ResetAuto();if(M.Folders.Count==0){ScanStatus="Add a folder first.";Dash.RefreshFolders();return;}Scanning=true;token=new CancellationTokenSource();var ct=token.Token;var targets=M.Folders.ToArray();var grown=new List<string>();int done=0,complete=0;bool stopped=false;
   try{foreach(var w in targets){if(ct.IsCancellationRequested){stopped=true;break;}ScanStatus="Scanning "+(done+1)+" of "+targets.Length+" · "+w.Path;Dash.RefreshFolders();var r=await Task.Run(()=>Core.Scan(w.Path,ct));if(Quitting)return;if(ct.IsCancellationRequested||r.State=="Cancelled"){stopped=true;break;}if(Core.Apply(w,r,DateTime.UtcNow.Ticks,M.GrowthGiB))grown.Add(Path.GetFileName(w.Path)+" "+Core.Change(w.Delta));done++;if(r.Complete)complete++;Commit();Dash.RefreshFolders();}
    ScanStatus=stopped?"Cancelled. Finished folders were saved; no partial baseline was used.":"Scan finished  •  "+complete+" complete / "+done+" checked. Hover a row for details.";if(grown.Count>0&&M.Alerts)Notify("Watched folders grew",M.PrivateAlerts?grown.Count+" watched folder(s) grew; open DiskPulse for details.":String.Join("; ",grown.Take(3))+(grown.Count>3?" and more":""));
   }catch(Exception ex){ScanStatus="Scan stopped: "+ex.GetType().Name+". Prior baselines retained.";}finally{Scanning=false;if(token!=null){token.Dispose();token=null;}if(!Quitting)Dash.RefreshFolders();}
  }
  public void Quit(){if(Quitting)return;Quitting=true;if(token!=null)token.Cancel();if(tick!=null){tick.Stop();tick.Dispose();}if(layoutTick!=null){layoutTick.Stop();layoutTick.Dispose();}Tray.Visible=false;Commit();Tray.Dispose();if(icon!=null)icon.Dispose();Meter.Dispose();Dash.Dispose();ExitThread();}
 }
 internal static class Entry {
  [DllImport("user32.dll")]static extern bool SetProcessDPIAware();
  const string InstanceName=@"Local\CMontiano.DiskPulse.StorageMonitor";
  const string QuitSignal=@"Local\CMontiano.DiskPulse.StorageMonitor.Quit";
  [STAThread]static int Main(string[] args){
   try{if(!NativeShell.SetProcessDpiAwarenessContext(new IntPtr(-4)))SetProcessDPIAware();}catch{SetProcessDPIAware();}
   Application.EnableVisualStyles();Application.SetCompatibleTextRenderingDefault(false);
   if(args.Length==2&&args[0]=="--self-test")return Tests.Run(args[1]);
   if(args.Length==1&&args[0]=="--quit"){try{using(var signal=EventWaitHandle.OpenExisting(QuitSignal))signal.Set();return 0;}catch(WaitHandleCannotBeOpenedException){return 3;}catch{return 1;}}
   bool portable=args.Length==1&&args[0]=="--portable";
   if(args.Length!=0&&!portable){MessageBox.Show("Run DiskPulse.exe normally, or use --portable for an app-local data folder. Use --quit to request a clean exit.","DiskPulse");return 2;}
   bool owns;
   using(var mutex=new Mutex(true,InstanceName,out owns)){
    if(!owns){MessageBox.Show("DiskPulse is already running. Click its taskbar widget or notification-area icon.","DiskPulse");return 0;}
    try{
     var dir=portable?Path.Combine(Path.GetDirectoryName(Application.ExecutablePath),"DiskPulse-data"):Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"DiskPulse-StorageMonitor");
     var app=new App(dir,false);
     using(var signal=new EventWaitHandle(false,EventResetMode.AutoReset,QuitSignal))
     using(var stopWatch=new System.Windows.Forms.Timer{Interval=350}){
      stopWatch.Tick+=(s,e)=>{if(signal.WaitOne(0)){stopWatch.Stop();app.Quit();}};stopWatch.Start();Application.Run(app);
     }
     return 0;
    }catch(Exception e){MessageBox.Show("DiskPulse could not start: "+e.GetType().Name+". No monitored files were modified.","DiskPulse");return 1;}
    finally{mutex.ReleaseMutex();}
   }
  }
 }
}
