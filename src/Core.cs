using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Threading;
using System.Diagnostics;
using System.Xml;
using System.Xml.Serialization;

namespace DiskPulse {
 public class Sample { public string Drive; public long Utc; public long Free; public long Total; }
 public class Watch {
  public string Path, Status="Not scanned"; public long BaselineBytes=-1, BaselineUtc, LastBytes=-1, LastUtc, Delta, ComparedUtc;
  public bool HasDelta, Complete; public int Issues, Links; public long Files;
 }
 public class MeterLook {
  public int FontSize=13,BarLength=28,BarThickness=4,RowSpacing=2,Transparency=18; public bool Background=true;
  public MeterLook Copy(){return (MeterLook)MemberwiseClone();}
  public void Normalize(){FontSize=Math.Max(10,Math.Min(16,FontSize));BarLength=Math.Max(12,Math.Min(48,BarLength));BarThickness=Math.Max(2,Math.Min(7,BarThickness));RowSpacing=Math.Max(0,Math.Min(6,RowSpacing));Transparency=Math.Max(0,Math.Min(100,Transparency));}
  public string Key(){return FontSize+":"+BarLength+":"+BarThickness+":"+RowSpacing+":"+Transparency+":"+Background;}
 }
 public class Model {
  public MeterLook Look=new MeterLook(); public bool OnBar=true, RecordHistory=true, PrivateAlerts=true; public List<string> DisplayDrives=new List<string>(); public int RightInset=-1;
  public string Drive="C:\\"; public int LowGiB=10,GrowthGiB=2; public bool Alerts=true, Chip=true, AutoScan=false;
  public List<string> Warned=new List<string>(); public List<Watch> Folders=new List<Watch>(); public List<Sample> History=new List<Sample>();
 }
 public static class Core {
  public const long GiB=1073741824L;
  public static string Size(long b){if(b<0)return "—";if(b>=GiB)return (b/(double)GiB).ToString("0.0")+" GiB";if(b>=1048576)return (b/1048576.0).ToString("0.0")+" MiB";if(b>=1024)return (b/1024.0).ToString("0.0")+" KiB";return b+" B";}
  public static string Change(long b){return b==0?"No change":(b>0?"+":"−")+Size(Math.Abs(b));}
  public static string Stamp(long t){return t==0?"—":new DateTime(t,DateTimeKind.Utc).ToLocalTime().ToString("MMM d, HH:mm");}
  public static string[] Drives(){try{return DriveInfo.GetDrives().Where(d=>{try{return d.DriveType==DriveType.Fixed&&d.IsReady;}catch{return false;}}).Select(d=>d.Name).ToArray();}catch{return new string[0];}}
  public static Sample ReadDrive(string root){if(string.IsNullOrWhiteSpace(root))return null;try{var d=new DriveInfo(root); if(d.DriveType!=DriveType.Fixed||!d.IsReady||d.TotalSize<=0)return null;return new Sample{Drive=d.Name,Total=d.TotalSize,Free=d.AvailableFreeSpace,Utc=DateTime.UtcNow.Ticks};}catch{return null;}}
  public static bool AddSample(Model m,Sample s){if(s==null)return false;int removed=m.History.RemoveAll(x=>x.Utc<s.Utc-TimeSpan.FromDays(30).Ticks||x.Utc>s.Utc);if(!m.RecordHistory)return removed>0;var prev=m.History.LastOrDefault(x=>x.Drive==s.Drive);if(prev!=null&&s.Utc>=prev.Utc&&s.Utc-prev.Utc<TimeSpan.FromMinutes(5).Ticks)return removed>0;m.History.Add(s);return true;}
  public static bool LowCross(Model m,Sample s){if(s==null)return false;bool low=s.Free<m.LowGiB*GiB; bool was=m.Warned.Contains(s.Drive);if(!low)m.Warned.Remove(s.Drive);else if(!was)m.Warned.Add(s.Drive);return low&&!was;}
  public static bool ValidFolder(string path){try{if(string.IsNullOrEmpty(path)||path.Length<3||!Char.IsLetter(path[0])||path[1]!=':'||(path[2]!='\\'&&path[2]!='/'))return false;var full=Path.GetFullPath(path);var root=Path.GetPathRoot(full);if(!Path.IsPathRooted(path)||string.IsNullOrWhiteSpace(root)||root.StartsWith(@"\\")||String.Equals(full.TrimEnd('\\'), root.TrimEnd('\\'),StringComparison.OrdinalIgnoreCase)||new DriveInfo(root).DriveType!=DriveType.Fixed)return false;return true;}catch{return false;}}
  public static ScanResult Scan(string path,CancellationToken cancel){return Scan(path,cancel,1000000,TimeSpan.FromSeconds(90));}
  public static ScanResult Scan(string path,CancellationToken cancel,int max, TimeSpan budget) {
   var r=new ScanResult(); var sw=Stopwatch.StartNew(); if(!ValidFolder(path)){r.State="Unsupported folder";return r;}
   try{
    // Reject reparse-point ancestors too: a child path may pass through a junction.
    for(var dir=new DirectoryInfo(path);dir!=null;dir=dir.Parent){var a=File.GetAttributes(dir.FullName);if((a&FileAttributes.ReparsePoint)!=0){r.State="Linked folder skipped";return r;}}
   }catch(DirectoryNotFoundException){r.State="Missing";return r;}catch(FileNotFoundException){r.State="Missing";return r;}catch(UnauthorizedAccessException){r.State="Access denied";return r;}catch(IOException){r.State="Unavailable";return r;}catch(System.Security.SecurityException){r.State="Access denied";return r;}
   var stack=new Stack<string>();stack.Push(path);int visited=0;
   while(stack.Count>0){
    if(cancel.IsCancellationRequested){r.State="Cancelled";return r;}
    var current=stack.Pop();
    try{if((File.GetAttributes(current)&FileAttributes.ReparsePoint)!=0){r.Links++;continue;}
     foreach(string entry in Directory.EnumerateFileSystemEntries(current)){
      if(cancel.IsCancellationRequested){r.State="Cancelled";return r;}
      if(++visited>max||sw.Elapsed>budget){r.State="Partial · scan limit";return r;}
      try{var attr=File.GetAttributes(entry);if((attr&FileAttributes.ReparsePoint)!=0){r.Links++;continue;}
       if((attr&FileAttributes.Directory)!=0){stack.Push(entry);continue;}
       r.Bytes+=new FileInfo(entry).Length;r.Files++;
      }catch(UnauthorizedAccessException){r.Issues++;}catch(IOException){r.Issues++;}catch(System.Security.SecurityException){r.Issues++;}
     }
    }catch(UnauthorizedAccessException){r.Issues++;}catch(IOException){r.Issues++;}catch(System.Security.SecurityException){r.Issues++;}
   }
   r.Complete=r.Issues==0;r.State=r.Complete?"Complete":"Partial · unreadable";return r;
  }
  public static bool Apply(Watch w,ScanResult r,long utc,int threshold){
   w.LastUtc=utc;w.Complete=r.Complete;w.LastBytes=r.Complete||r.State.StartsWith("Partial")?r.Bytes:-1;w.Files=r.Files;w.Issues=r.Issues;w.Links=r.Links;w.Status=r.State;w.HasDelta=false;w.ComparedUtc=0;w.Delta=0;
   if(!r.Complete)return false;
   if(w.BaselineBytes>=0){w.HasDelta=true;w.ComparedUtc=w.BaselineUtc;w.Delta=r.Bytes-w.BaselineBytes;}
   w.BaselineBytes=r.Bytes;w.BaselineUtc=utc;return w.HasDelta&&w.Delta>=threshold*GiB;
  }
 }
 public class ScanResult{public long Bytes,Files;public int Links,Issues;public bool Complete;public string State="Not scanned";}
 public sealed class Store {
  readonly string file; public string Error="";
  public Store(string dir){file=Path.Combine(dir,"state.xml");}
  public Model Load(){if(!File.Exists(file))return new Model();try{using(var xr=XmlReader.Create(file,new XmlReaderSettings{DtdProcessing=DtdProcessing.Prohibit,XmlResolver=null,MaxCharactersInDocument=12000000})){
    var m=(Model)new XmlSerializer(typeof(Model)).Deserialize(xr);if(m==null||m.History==null||m.Folders==null||m.Warned==null)throw new InvalidDataException();
    m.LowGiB=Math.Max(1,Math.Min(1024,m.LowGiB));m.GrowthGiB=Math.Max(1,Math.Min(1024,m.GrowthGiB));m.Folders.RemoveAll(w=>w==null||!Core.ValidFolder(w.Path));m.Folders=m.Folders.Take(20).ToList();if(m.Look==null)m.Look=new MeterLook();m.Look.Normalize();if(m.DisplayDrives==null)m.DisplayDrives=new List<string>();m.DisplayDrives=m.DisplayDrives.Where(d=>!string.IsNullOrEmpty(d)&&d.Length==3&&Char.IsLetter(d[0])&&d[1]==':'&&d[2]=='\\').Distinct(StringComparer.OrdinalIgnoreCase).Take(4).ToList();m.History.RemoveAll(s=>s==null||s.Utc<=0||s.Utc>DateTime.MaxValue.Ticks||s.Total<=0||s.Free<0||s.Free>s.Total);return m;
   }}catch{Error="Saved state could not be read. Writes are disabled to preserve it.";return new Model();}}
  public bool Save(Model m){if(Error.StartsWith("Saved state"))return false;try{Directory.CreateDirectory(Path.GetDirectoryName(file));var tmp=file+".new";using(var f=new FileStream(tmp,FileMode.Create,FileAccess.Write,FileShare.None)){new XmlSerializer(typeof(Model)).Serialize(f,m);f.Flush(true);}if(File.Exists(file))File.Replace(tmp,file,null);else File.Move(tmp,file);Error="";return true;}catch(Exception e){Error="History not saved: "+e.GetType().Name;return false;}}
 }
}