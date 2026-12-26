using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Forms;
namespace DiskPulse{
 internal sealed class MeterPreview:Control{
  internal MeterLook Look=new MeterLook();internal List<DriveCell> Data=new List<DriveCell>();internal int Low=10;
  internal MeterPreview(){DoubleBuffered=true;Dock=DockStyle.Fill;BackColor=Style.Panel;}
  protected override void OnPaint(PaintEventArgs e){base.OnPaint(e);var g=e.Graphics;g.SmoothingMode=SmoothingMode.AntiAlias;using(var bg=new LinearGradientBrush(ClientRectangle,Color.FromArgb(27,36,49),Color.FromArgb(22,49,49),LinearGradientMode.Horizontal))using(var p=Style.Round(ClientRectangle,11))g.FillPath(bg,p);if(Data.Count==0)return;var native=Chip.Desired(Data.Count,1,48,Look);float s=Math.Min(1.45f,(Width-18)/(float)Math.Max(1,native.Width));var draw=Chip.Desired(Data.Count,s,NativeShell.Px(48,s),Look);g.TranslateTransform((Width-draw.Width)/2f,(Height-draw.Height)/2f);Chip.DrawMeter(g,draw,s,Data,Low,Look);}
 }
 internal sealed class AppearanceDialog:Form{
  MeterLook draft;readonly App app;readonly MeterPreview preview;readonly Label[] labels=new Label[5];readonly SmoothSlider[] sliders=new SmoothSlider[5];readonly CheckBox background;bool syncing;
  static readonly string[] titles={"Font size","Bar length","Bar thickness","Space between rows","Background transparency"};
  public AppearanceDialog(App a){app=a;draft=a.M.Look.Copy();Text="DiskPulse appearance";BackColor=Style.Bg;ForeColor=Style.Text;Font=new Font("Segoe UI",10);FormBorderStyle=FormBorderStyle.None;Padding=new Padding(1);HandleCreated+=(s,e)=>Modern.RoundedForm(this);SizeChanged+=(s,e)=>Modern.RoundedForm(this);ShowInTaskbar=false;StartPosition=FormStartPosition.CenterParent;MinimizeBox=false;MaximizeBox=false;ClientSize=new Size(435,535);
   var outer=Style.Grid(45,78,56,56,56,56,28,56,-1);outer.Padding=new Padding(14);Controls.Add(outer);outer.Controls.Add(Style.L("Widget appearance",16,Style.Text),0,0);
   preview=new MeterPreview{Look=draft,Low=a.M.LowGiB,Data=a.M.DisplayDrives.Select(d=>new DriveCell{Root=d,Value=a.DriveReadings.FirstOrDefault(x=>x.Drive==d)}).ToList()};if(preview.Data.Count==0)preview.Data.Add(new DriveCell{Root="C:\\",Value=new Sample{Free=100*Core.GiB,Total=500*Core.GiB}});outer.Controls.Add(preview,0,1);
   int[] min={10,12,2,0,0},max={16,48,7,6,100};for(int i=0;i<5;i++){int j=i;var row=Style.Grid(20,-1);row.Padding=new Padding(0);labels[i]=Style.L("",9,Style.Text);row.Controls.Add(labels[i],0,0);sliders[i]=new SmoothSlider{Minimum=min[i],Maximum=max[i],Dock=DockStyle.Fill,BackColor=Style.Bg,SmallChange=1,LargeChange=i==4?10:2,AccessibleName=titles[i]};sliders[i].ValueChanged+=(s,e)=>Changed();row.Controls.Add(sliders[i],0,1);outer.Controls.Add(row,0,i==4?7:i+2);}
   background=new ToggleCheck{Text="Show widget background",Dock=DockStyle.Fill,ForeColor=Style.Text};background.CheckedChanged+=(s,e)=>Changed();outer.Controls.Add(background,0,6);
   var actions=new TableLayoutPanel{Dock=DockStyle.Fill,ColumnCount=3,RowCount=1,Margin=new Padding(0)};actions.RowStyles.Add(new RowStyle(SizeType.Percent,100));for(int i=0;i<3;i++)actions.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100f/3));
   var reset=Style.B("Reset",(s,e)=>{draft=new MeterLook();Sync();});var cancel=Style.B("Cancel",(s,e)=>{DialogResult=DialogResult.Cancel;Close();});var apply=Style.B("Apply",(s,e)=>{ApplyDraft();DialogResult=DialogResult.OK;Close();});apply.BackColor=Style.Mint;apply.ForeColor=Style.Bg;foreach(var b in new[]{reset,cancel,apply}){b.AutoSize=false;b.Dock=DockStyle.Fill;}actions.Controls.Add(reset,0,0);actions.Controls.Add(cancel,1,0);actions.Controls.Add(apply,2,0);outer.Controls.Add(actions,0,8);CancelButton=cancel;AcceptButton=apply;Sync();
  }
  internal MeterLook Draft{get{return draft.Copy();}}
  internal void TestControls(){sliders[0].Value=15;sliders[1].Value=40;sliders[2].Value=6;sliders[3].Value=4;sliders[4].Value=70;background.Checked=true;}
  internal void ApplyDraft(){app.M.Look=draft.Copy();app.Commit();app.RefreshUi();}
  internal void SavePreview(string file){using(var b=new Bitmap(Width,Height)){DrawToBitmap(b,new Rectangle(0,0,Width,Height));b.Save(file,System.Drawing.Imaging.ImageFormat.Png);}}
  void Sync(){syncing=true;draft.Normalize();int[] v={draft.FontSize,draft.BarLength,draft.BarThickness,draft.RowSpacing,draft.Transparency};for(int i=0;i<5;i++)sliders[i].Value=v[i];background.Checked=draft.Background;syncing=false;Changed();}
  void Changed(){if(syncing||background==null)return;draft.FontSize=sliders[0].Value;draft.BarLength=sliders[1].Value;draft.BarThickness=sliders[2].Value;draft.RowSpacing=sliders[3].Value;draft.Transparency=sliders[4].Value;draft.Background=background.Checked;for(int i=0;i<5;i++)labels[i].Text=titles[i]+"   "+sliders[i].Value+(i==4?"%":" px");sliders[4].Enabled=draft.Background;preview.Look=draft.Copy();preview.Invalidate();}
 }
}
