using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows.Forms;
namespace DiskPulse {
 internal static class Modern {
  internal static readonly Color Track=Color.FromArgb(50,67,79),Border=Color.FromArgb(55,71,85),Hover=Color.FromArgb(47,65,78);
  [DllImport("dwmapi.dll")]static extern int DwmSetWindowAttribute(IntPtr h,int a,ref int v,int n);
  internal static int Px(Control c,int logical){try{using(var g=c.CreateGraphics())return Math.Max(1,(int)Math.Round(logical*g.DpiX/96f));}catch{return logical;}}
  internal static void Fill(Graphics g,RectangleF r,float radius,Color c){if(r.Width<=0||r.Height<=0)return;using(var b=new SolidBrush(c))using(var p=Style.Round(r,radius))g.FillPath(b,p);}
  internal static void Text(Graphics g,string value,Font f,RectangleF r,Color color,bool path=false){if(r.Width<=0||r.Height<=0)return;using(var b=new SolidBrush(color))using(var fmt=new StringFormat{Alignment=StringAlignment.Near,LineAlignment=StringAlignment.Center,FormatFlags=StringFormatFlags.NoWrap,Trimming=path?StringTrimming.EllipsisPath:StringTrimming.EllipsisCharacter})g.DrawString(value,f,b,r,fmt);}
  internal static void Stroke(Graphics g,RectangleF r,float radius,Color c){if(r.Width<=0||r.Height<=0)return;using(var b=new Pen(c,1))using(var p=Style.Round(r,radius))g.DrawPath(b,p);}
  internal static void RoundedForm(Form f){if(!f.IsHandleCreated||f.Width<4||f.Height<4)return;int preference=2;try{DwmSetWindowAttribute(f.Handle,33,ref preference,4);}catch{}if(f.FormBorderStyle==FormBorderStyle.None){var old=f.Region;using(var p=Style.Round(new RectangleF(0,0,f.Width,f.Height),Px(f,13)))f.Region=new Region(p);if(old!=null)old.Dispose();}}
 }
 internal sealed class RoundedButton:Button {
  bool hot,down;
  public RoundedButton(){SetStyle(ControlStyles.UserPaint|ControlStyles.OptimizedDoubleBuffer|ControlStyles.AllPaintingInWmPaint,true);FlatStyle=FlatStyle.Flat;FlatAppearance.BorderSize=0;Cursor=Cursors.Hand;}
  protected override void OnMouseEnter(EventArgs e){hot=true;Invalidate();base.OnMouseEnter(e);}
  protected override void OnMouseLeave(EventArgs e){hot=down=false;Invalidate();base.OnMouseLeave(e);}
  protected override void OnMouseDown(MouseEventArgs e){down=true;Invalidate();base.OnMouseDown(e);}
  protected override void OnMouseUp(MouseEventArgs e){down=false;Invalidate();base.OnMouseUp(e);}
  protected override void OnGotFocus(EventArgs e){base.OnGotFocus(e);Invalidate();}
  protected override void OnLostFocus(EventArgs e){base.OnLostFocus(e);Invalidate();}
  protected override void OnPaint(PaintEventArgs e){var g=e.Graphics;g.Clear(Parent==null?Style.Bg:Parent.BackColor);g.SmoothingMode=SmoothingMode.AntiAlias;var r=new RectangleF(1,1,Math.Max(1,Width-2),Math.Max(1,Height-2));var c=!Enabled?Style.Panel:down?ControlPaint.Dark(BackColor,.08f):hot?ControlPaint.Light(BackColor,.14f):BackColor;Modern.Fill(g,r,8,c);if(Focused&&ShowFocusCues)Modern.Stroke(g,new RectangleF(2,2,Width-4,Height-4),8,Style.Mint);TextRenderer.DrawText(g,Text,Font,new Rectangle(4,1,Math.Max(1,Width-8),Math.Max(1,Height-2)),Enabled?ForeColor:Style.Muted,TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter|TextFormatFlags.EndEllipsis|TextFormatFlags.SingleLine);}
 }
 internal sealed class MenuSkin:ToolStripProfessionalRenderer {
  protected override void OnRenderToolStripBackground(ToolStripRenderEventArgs e){e.Graphics.SmoothingMode=SmoothingMode.AntiAlias;e.Graphics.Clear(Style.Panel);Modern.Fill(e.Graphics,e.AffectedBounds,9,Style.Panel);}
  protected override void OnRenderToolStripBorder(ToolStripRenderEventArgs e){e.Graphics.SmoothingMode=SmoothingMode.AntiAlias;Modern.Stroke(e.Graphics,new RectangleF(0,0,e.ToolStrip.Width-1,e.ToolStrip.Height-1),9,Modern.Border);}
  protected override void OnRenderMenuItemBackground(ToolStripItemRenderEventArgs e){if(e.Item.Selected){e.Graphics.SmoothingMode=SmoothingMode.AntiAlias;Modern.Fill(e.Graphics,new RectangleF(3,1,e.Item.Width-6,e.Item.Height-2),7,Modern.Hover);}}
  protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e){e.TextColor=e.Item.Enabled?Style.Text:Style.Muted;base.OnRenderItemText(e);}
 }
 internal sealed class PillSelect:Control {
  public readonly List<object> Items=new List<object>();int index=-1;bool hot,selectedThisPopup,mousePressed,popupAtPress;DateTime suppressDismissUntil,suppressReopenUntil;ToolStripDropDownMenu popup;
  public event EventHandler SelectedIndexChanged,PopupClosed;public bool IsOpen{get{return popup!=null&&popup.Visible;}}public bool BlocksDismiss{get{return popup!=null||DateTime.UtcNow<suppressDismissUntil;}}public Rectangle PopupBounds{get{return IsOpen?popup.RectangleToScreen(popup.ClientRectangle):Rectangle.Empty;}}
  public int SelectedIndex{get{return index;}set{if(value< -1||value>=Items.Count)value=-1;if(value==index)return;index=value;AccessibleDescription=SelectedItem==null?"No selection":SelectedItem.ToString();Invalidate();if(SelectedIndexChanged!=null)SelectedIndexChanged(this,EventArgs.Empty);}}
  public object SelectedItem{get{return index>=0&&index<Items.Count?Items[index]:null;}set{SelectedIndex=Items.FindIndex(x=>Object.Equals(x,value));}}
  public PillSelect(){SetStyle(ControlStyles.UserPaint|ControlStyles.OptimizedDoubleBuffer|ControlStyles.ResizeRedraw|ControlStyles.Selectable,true);TabStop=true;Height=31;Margin=new Padding(3,2,5,2);Cursor=Cursors.Hand;BackColor=Style.Bg;ForeColor=Style.Text;AccessibleRole=AccessibleRole.ComboBox;AccessibleName="Options";}
  protected override AccessibleObject CreateAccessibilityInstance(){return new SelectAccessible(this);}
  sealed class SelectAccessible:ControlAccessibleObject{readonly PillSelect c;internal SelectAccessible(PillSelect s):base(s){c=s;}public override string Value{get{return c.SelectedItem==null?"":c.SelectedItem.ToString();}set{c.SelectedItem=c.Items.FirstOrDefault(x=>x.ToString()==value);}}public override string DefaultAction{get{return c.IsOpen?"Close":"Open";}}public override void DoDefaultAction(){c.TogglePopup();}public override AccessibleStates State{get{return base.State|(c.IsOpen?AccessibleStates.Expanded:AccessibleStates.Collapsed);}}}
  protected override void OnPaint(PaintEventArgs e){var g=e.Graphics;g.Clear(Parent==null?Style.Bg:Parent.BackColor);g.SmoothingMode=SmoothingMode.AntiAlias;var r=new RectangleF(1,1,Math.Max(1,Width-2),Math.Max(1,Height-2));Modern.Fill(g,r,8,hot||IsOpen?Modern.Hover:Style.Panel);Modern.Stroke(g,r,8,Focused||IsOpen?Style.Mint:Modern.Border);TextRenderer.DrawText(g,SelectedItem==null?"Choose…":SelectedItem.ToString(),Font,new Rectangle(10,0,Math.Max(1,Width-40),Height),Style.Text,TextFormatFlags.Left|TextFormatFlags.VerticalCenter|TextFormatFlags.EndEllipsis|TextFormatFlags.SingleLine);using(var pen=new Pen(hot||Focused?Style.Mint:Style.Muted,1.6f)){pen.StartCap=pen.EndCap=LineCap.Round;float x=Width-15,y=Height/2f;g.DrawLines(pen,IsOpen?new[]{new PointF(x-4,y+2),new PointF(x,y-2),new PointF(x+4,y+2)}:new[]{new PointF(x-4,y-2),new PointF(x,y+2),new PointF(x+4,y-2)});}}
  protected override void OnMouseEnter(EventArgs e){hot=true;Invalidate();base.OnMouseEnter(e);}
  protected override void OnMouseLeave(EventArgs e){hot=false;Invalidate();base.OnMouseLeave(e);}
  protected override void OnMouseDown(MouseEventArgs e){base.OnMouseDown(e);if(e.Button==MouseButtons.Left){Focus();mousePressed=true;popupAtPress=IsOpen||DateTime.UtcNow<suppressReopenUntil;Capture=true;}} protected override void OnMouseUp(MouseEventArgs e){base.OnMouseUp(e);if(e.Button!=MouseButtons.Left||!mousePressed)return;bool activate=ClientRectangle.Contains(e.Location);mousePressed=false;Capture=false;if(activate){if(popupAtPress)ClosePopup();else if(!IsOpen)TogglePopup();}}
  protected override void OnGotFocus(EventArgs e){base.OnGotFocus(e);Invalidate();}
  protected override void OnLostFocus(EventArgs e){base.OnLostFocus(e);Invalidate();}
  protected override bool IsInputKey(Keys k){var key=k&Keys.KeyCode;return key==Keys.Up||key==Keys.Down||key==Keys.Home||key==Keys.End||key==Keys.F4||base.IsInputKey(k);}
  protected override void OnKeyDown(KeyEventArgs e){if(e.KeyCode==Keys.F4||e.Alt&&e.KeyCode==Keys.Down||e.KeyCode==Keys.Enter||e.KeyCode==Keys.Space){TogglePopup();e.Handled=true;e.SuppressKeyPress=true;}else if(e.KeyCode==Keys.Escape&&IsOpen){ClosePopup();e.Handled=true;}else if(e.KeyCode==Keys.Up||e.KeyCode==Keys.Down||e.KeyCode==Keys.Home||e.KeyCode==Keys.End){Step(e.KeyCode);e.Handled=true;}else base.OnKeyDown(e);}
  protected override void OnMouseWheel(MouseEventArgs e){if(Focused&&e.Delta!=0)Step(e.Delta>0?Keys.Up:Keys.Down);else base.OnMouseWheel(e);}
  internal void Step(Keys k){if(Items.Count==0)return;SelectedIndex=k==Keys.Home?0:k==Keys.End?Items.Count-1:Math.Max(0,Math.Min(Items.Count-1,index+(k==Keys.Up?-1:1)));}
  internal ToolStripDropDownMenu BuildPopup(){var m=new ToolStripDropDownMenu{ShowImageMargin=false,ShowCheckMargin=false,Renderer=new MenuSkin(),BackColor=Style.Panel,ForeColor=Style.Text,Font=Font,Padding=new Padding(4),AutoClose=true};for(int i=0;i<Items.Count;i++){int j=i;var row=new ToolStripMenuItem((i==index?"✓  ":"    ")+Items[i].ToString()){AutoSize=false,Size=new Size(Math.Max(Width,145),30),ForeColor=Style.Text};row.Tag=j;Action choose=()=>{selectedThisPopup=true;SelectedIndex=j;};row.MouseDown+=(s,e)=>{if(e.Button==MouseButtons.Left)choose();};row.Click+=(s,e)=>choose();m.Items.Add(row);}
   m.ItemClicked+=(s,e)=>{if(e.ClickedItem.Tag is int){selectedThisPopup=true;SelectedIndex=(int)e.ClickedItem.Tag;}};m.SizeChanged+=(s,e)=>{if(m.Width>4&&m.Height>4){var old=m.Region;using(var p=Style.Round(new RectangleF(0,0,m.Width,m.Height),9))m.Region=new Region(p);if(old!=null)old.Dispose();}};
   return m;
  }
  internal void TogglePopup(){if(IsOpen){ClosePopup();return;}if(Items.Count==0||IsDisposed)return;selectedThisPopup=false;var m=BuildPopup();popup=m;
   m.Closed+=(s,e)=>{if(e.CloseReason==ToolStripDropDownCloseReason.AppClicked&&RectangleToScreen(ClientRectangle).Contains(MousePosition))suppressReopenUntil=DateTime.UtcNow.AddMilliseconds(350);bool keep=selectedThisPopup||e.CloseReason==ToolStripDropDownCloseReason.ItemClicked||e.CloseReason==ToolStripDropDownCloseReason.Keyboard;suppressDismissUntil=keep?DateTime.UtcNow.AddMilliseconds(700):DateTime.MinValue;popup=null;Invalidate();if(keep){var owner=FindForm();if(owner!=null&&owner.Visible&&!owner.IsDisposed&&IsHandleCreated)BeginInvoke(new Action(()=>{if(!owner.IsDisposed&&owner.Visible){owner.Activate();Focus();}}));}else if(PopupClosed!=null)PopupClosed(this,EventArgs.Empty);if(IsHandleCreated&&!IsDisposed)BeginInvoke(new Action(()=>m.Dispose()));else m.Dispose();};
   m.Show(this,new Point(0,Height+3),ToolStripDropDownDirection.BelowRight);if(index>=0&&index<m.Items.Count)m.Items[index].Select();Invalidate();
  }
  internal void ClosePopup(){if(popup!=null)popup.Close(ToolStripDropDownCloseReason.Keyboard);}
  protected override void Dispose(bool disposing){if(disposing&&popup!=null){var p=popup;popup=null;p.Dispose();}base.Dispose(disposing);}
 }
 internal sealed class ToggleCheck:CheckBox {
  bool hot;
  public ToggleCheck(){SetStyle(ControlStyles.UserPaint|ControlStyles.OptimizedDoubleBuffer|ControlStyles.ResizeRedraw,true);Cursor=Cursors.Hand;AccessibleRole=AccessibleRole.CheckButton;}
  protected override void OnMouseEnter(EventArgs e){hot=true;Invalidate();base.OnMouseEnter(e);}
  protected override void OnMouseLeave(EventArgs e){hot=false;Invalidate();base.OnMouseLeave(e);}
  protected override void OnCheckedChanged(EventArgs e){Invalidate();base.OnCheckedChanged(e);}
  protected override void OnGotFocus(EventArgs e){base.OnGotFocus(e);Invalidate();}
  protected override void OnLostFocus(EventArgs e){base.OnLostFocus(e);Invalidate();}
  protected override void OnPaint(PaintEventArgs e){var g=e.Graphics;g.Clear(Parent==null?Style.Bg:Parent.BackColor);g.SmoothingMode=SmoothingMode.AntiAlias;float y=(Height-18)/2f;Modern.Fill(g,new RectangleF(2,y,32,18),9,Checked?Style.Mint:hot?Modern.Hover:Modern.Track);Modern.Fill(g,new RectangleF(Checked?18:5,y+3,12,12),6,Checked?Style.Bg:Style.Muted);if(Focused&&ShowFocusCues)Modern.Stroke(g,new RectangleF(0,y-2,36,22),11,Style.Mint);using(var ink=new SolidBrush(Enabled?Style.Text:Style.Muted))using(var layout=new StringFormat{Alignment=StringAlignment.Near,LineAlignment=StringAlignment.Center,Trimming=StringTrimming.EllipsisWord,FormatFlags=StringFormatFlags.LineLimit})g.DrawString(Text,Font,ink,new RectangleF(42,2,Math.Max(1,Width-45),Math.Max(1,Height-4)),layout);}
 }
 internal sealed class SmoothSlider:Control {
  int min,max=100,val;bool drag,hot;public event EventHandler ValueChanged;
  public int Minimum{get{return min;}set{min=value;if(max<min)max=min;Value=val;}}
  public int Maximum{get{return max;}set{max=Math.Max(min,value);Value=val;}}
  public int Value{get{return val;}set{int n=Math.Max(min,Math.Min(max,value));if(n==val)return;val=n;AccessibleDescription="Value "+val;Invalidate();if(ValueChanged!=null)ValueChanged(this,EventArgs.Empty);}}
  public int SmallChange=1,LargeChange=5;
  public SmoothSlider(){SetStyle(ControlStyles.UserPaint|ControlStyles.OptimizedDoubleBuffer|ControlStyles.Selectable|ControlStyles.ResizeRedraw,true);TabStop=true;Cursor=Cursors.Hand;AccessibleRole=AccessibleRole.Slider;BackColor=Style.Bg;}
  protected override AccessibleObject CreateAccessibilityInstance(){return new SliderAccessible(this);}
  sealed class SliderAccessible:ControlAccessibleObject{readonly SmoothSlider s;internal SliderAccessible(SmoothSlider owner):base(owner){s=owner;}public override string Value{get{return s.Value.ToString();}set{int n;if(int.TryParse(value,out n))s.Value=n;}}}
  protected override void OnPaint(PaintEventArgs e){var g=e.Graphics;g.Clear(Parent==null?Style.Bg:Parent.BackColor);g.SmoothingMode=SmoothingMode.AntiAlias;float left=10,w=Math.Max(1,Width-20),y=Height/2f,x=left+w*(val-min)/(float)Math.Max(1,max-min);Modern.Fill(g,new RectangleF(left,y-2.5f,w,5),3,Modern.Track);if(x>left)Modern.Fill(g,new RectangleF(left,y-2.5f,x-left,5),3,Enabled?Style.Mint:Style.Muted);if(Focused||hot||drag)Modern.Fill(g,new RectangleF(x-10,y-10,20,20),10,Color.FromArgb(65,Style.Mint));Modern.Fill(g,new RectangleF(x-6,y-6,12,12),6,Enabled?Style.Mint:Style.Muted);if(Focused&&ShowFocusCues)Modern.Stroke(g,new RectangleF(x-9,y-9,18,18),9,Style.Text);}
  void At(int x){Value=min+(int)Math.Round((max-min)*Math.Max(0,Math.Min(1,(x-10)/(double)Math.Max(1,Width-20))));}
  protected override void OnMouseDown(MouseEventArgs e){base.OnMouseDown(e);if(e.Button==MouseButtons.Left){Focus();drag=true;Capture=true;At(e.X);}}
  protected override void OnMouseMove(MouseEventArgs e){base.OnMouseMove(e);if(drag)At(e.X);}
  protected override void OnMouseUp(MouseEventArgs e){base.OnMouseUp(e);drag=false;Capture=false;Invalidate();}
  protected override void OnMouseEnter(EventArgs e){hot=true;Invalidate();base.OnMouseEnter(e);}
  protected override void OnMouseLeave(EventArgs e){hot=false;Invalidate();base.OnMouseLeave(e);}
  protected override void OnGotFocus(EventArgs e){base.OnGotFocus(e);Invalidate();}
  protected override void OnLostFocus(EventArgs e){base.OnLostFocus(e);Invalidate();}
  protected override bool IsInputKey(Keys k){var x=k&Keys.KeyCode;return x==Keys.Left||x==Keys.Right||x==Keys.Up||x==Keys.Down||x==Keys.Home||x==Keys.End||x==Keys.PageUp||x==Keys.PageDown||base.IsInputKey(k);}
  protected override void OnKeyDown(KeyEventArgs e){switch(e.KeyCode){case Keys.Left:case Keys.Down:Value-=SmallChange;break;case Keys.Right:case Keys.Up:Value+=SmallChange;break;case Keys.PageDown:Value-=LargeChange;break;case Keys.PageUp:Value+=LargeChange;break;case Keys.Home:Value=min;break;case Keys.End:Value=max;break;default:base.OnKeyDown(e);return;}e.Handled=true;}
  protected override void OnMouseWheel(MouseEventArgs e){if(Focused)Value+=Math.Sign(e.Delta)*SmallChange;else base.OnMouseWheel(e);}
 }
 internal abstract class SlimScrollPane:Control {
  int offset,max,viewport,dragY,dragOffset;Rectangle thumb;bool dragging,hot;
  public int ScrollOffset{get{return offset;}}public int MaximumScroll{get{return max;}}internal Rectangle ThumbBounds{get{return thumb;}}
  protected abstract int ContentHeight(int width);
  protected abstract void PaintContent(Graphics g,int width);
  protected virtual void ContentClick(Point p){} protected virtual void ContentHover(Point p){}
  public SlimScrollPane(){SetStyle(ControlStyles.UserPaint|ControlStyles.OptimizedDoubleBuffer|ControlStyles.ResizeRedraw|ControlStyles.Selectable,true);TabStop=true;Dock=DockStyle.Fill;BackColor=Style.Bg;AccessibleRole=AccessibleRole.Pane;}
  internal void Reflow(){max=Math.Max(0,ContentHeight(Math.Max(1,Width))-Height);viewport=Math.Max(1,Width-(max>0?14:0));max=Math.Max(0,ContentHeight(viewport)-Height);offset=Math.Min(max,Math.Max(0,offset));AccessibleDescription=max>0?"Scrollable list; use wheel, scrollbar, or arrow and page keys.":"All content visible.";if(max==0||Height<25){thumb=Rectangle.Empty;return;}int track=Math.Max(1,Height-8),h=Math.Max(23,(int)Math.Round(track*Height/(double)Math.Max(1,Height+max)));h=Math.Min(track,h);thumb=new Rectangle(Width-12,4+(int)Math.Round((track-h)*offset/(double)max),10,h);}
  internal void ScrollTo(int n){Reflow();offset=Math.Max(0,Math.Min(max,n));Reflow();Invalidate();}
  protected void EnsureVisible(int top,int bottom){if(top<offset)ScrollTo(top);else if(bottom>offset+Height)ScrollTo(bottom-Height);}
  protected override void OnPaint(PaintEventArgs e){Reflow();var g=e.Graphics;g.Clear(BackColor);g.SmoothingMode=SmoothingMode.AntiAlias;var state=g.Save();g.SetClip(new Rectangle(0,0,viewport,Height));g.TranslateTransform(0,-offset);PaintContent(g,viewport);g.Restore(state);
   if(!thumb.IsEmpty){Modern.Fill(g,new RectangleF(Width-8,4,4,Height-8),2,Color.FromArgb(45,Modern.Track));Color c=dragging||hot?Style.Mint:Color.FromArgb(115,177,191,204);Modern.Fill(g,new RectangleF(thumb.X+3,thumb.Y,4,thumb.Height),2,c);}
   if(Focused&&ShowFocusCues)Modern.Stroke(g,new RectangleF(0,0,viewport-1,Height-1),8,Color.FromArgb(100,Style.Mint));
  }
  protected override void OnMouseDown(MouseEventArgs e){base.OnMouseDown(e);if(e.Button!=MouseButtons.Left)return;Focus();Reflow();if(max>0&&e.X>=Width-14){if(thumb.Contains(e.Location)){dragging=true;dragY=e.Y;dragOffset=offset;Capture=true;}else ScrollTo(offset+(e.Y<thumb.Top?-Height:Height));}else ContentClick(new Point(e.X,e.Y+offset));Invalidate();}
  protected override void OnMouseMove(MouseEventArgs e){base.OnMouseMove(e);if(dragging){DragTo(e.Y);return;}hot=e.X>=Width-14;ContentHover(new Point(e.X,e.Y+offset));Invalidate();}
  internal void BeginThumbDrag(int y){Reflow();dragging=true;dragY=y;dragOffset=offset;}
  internal void DragTo(int y){if(!dragging)return;int travel=Math.Max(1,Height-8-thumb.Height);ScrollTo(dragOffset+(int)Math.Round((y-dragY)*max/(double)travel));}
  internal void EndThumbDrag(){dragging=false;Capture=false;Invalidate();}
  protected override void OnMouseUp(MouseEventArgs e){base.OnMouseUp(e);if(dragging)EndThumbDrag();}
  protected override void OnMouseLeave(EventArgs e){hot=false;Invalidate();base.OnMouseLeave(e);}
  protected override void OnMouseWheel(MouseEventArgs e){Wheel(e.Delta);}
  internal void Wheel(int delta){ScrollTo(offset-(int)Math.Round(delta/120.0*56));}
  protected override AccessibleObject CreateAccessibilityInstance(){return new ScrollAccessible(this);}
  sealed class ScrollAccessible:ControlAccessibleObject{readonly SlimScrollPane c;internal ScrollAccessible(SlimScrollPane owner):base(owner){c=owner;}public override string Value{get{return c.MaximumScroll==0?"0%":(100*c.ScrollOffset/c.MaximumScroll)+"%";}set{int pc;if(int.TryParse((value??"").TrimEnd('%'),out pc)){c.ScrollTo(c.MaximumScroll*Math.Max(0,Math.Min(100,pc))/100);}}}public override string DefaultAction{get{return "Scroll down";}}public override void DoDefaultAction(){c.ScrollByKey(Keys.PageDown);}}
  protected override bool IsInputKey(Keys k){var x=k&Keys.KeyCode;return x==Keys.Up||x==Keys.Down||x==Keys.Home||x==Keys.End||x==Keys.PageUp||x==Keys.PageDown||base.IsInputKey(k);}
  protected override void OnKeyDown(KeyEventArgs e){if(ScrollByKey(e.KeyCode)){e.Handled=true;return;}base.OnKeyDown(e);}
  internal bool ScrollByKey(Keys k){switch(k){case Keys.Up:ScrollTo(offset-28);return true;case Keys.Down:ScrollTo(offset+28);return true;case Keys.PageUp:ScrollTo(offset-Height);return true;case Keys.PageDown:ScrollTo(offset+Height);return true;case Keys.Home:ScrollTo(0);return true;case Keys.End:ScrollTo(max);return true;default:return false;}}
  protected override void OnGotFocus(EventArgs e){base.OnGotFocus(e);Invalidate();}
  protected override void OnLostFocus(EventArgs e){base.OnLostFocus(e);Invalidate();}
 }
 internal sealed class FolderRows:SlimScrollPane {
  List<Watch> rows=new List<Watch>();int selected=-1,lastTip=-1;readonly ToolTip tip=new ToolTip{ShowAlways=true};
  internal void PickRow(int i){ContentClick(new Point(12,i*71+12));}
  internal Watch Selected{get{return selected>=0&&selected<rows.Count?rows[selected]:null;}}
  internal FolderRows(){AccessibleRole=AccessibleRole.List;AccessibleName="Watched folders";}
  internal void SetRows(IEnumerable<Watch> source){lastTip=-1;var key=Selected==null?null:Selected.Path;rows=source.ToList();selected=rows.FindIndex(w=>w.Path==key);if(selected>=rows.Count)selected=-1;Invalidate();}
  protected override int ContentHeight(int width){return Math.Max(76,rows.Count*71);}
  protected override void PaintContent(Graphics g,int width){if(rows.Count==0){Modern.Fill(g,new RectangleF(3,4,width-7,66),10,Style.Panel);TextRenderer.DrawText(g,"No folders watched",Font,new Rectangle(15,10,width-30,23),Style.Text,TextFormatFlags.Left|TextFormatFlags.VerticalCenter);TextRenderer.DrawText(g,"Add a folder to start monitoring its growth.",Font,new Rectangle(15,33,width-30,23),Style.Muted,TextFormatFlags.Left|TextFormatFlags.VerticalCenter|TextFormatFlags.EndEllipsis);return;}
   for(int i=0;i<rows.Count;i++){var z=rows[i];var r=new Rectangle(3,i*71+3,width-7,64);Modern.Fill(g,r,10,i==selected?Modern.Hover:Style.Panel);if(i==selected)Modern.Stroke(g,r,10,Style.Mint);var delta=z.HasDelta?Core.Change(z.Delta):z.Complete?"Baseline":"—";var size=(z.Status.StartsWith("Partial")?"≥ ":"")+Core.Size(z.LastBytes);Modern.Text(g,z.Path,Font,new RectangleF(r.X+10,r.Y+5,r.Width-20,19),Style.Text,true);Modern.Text(g,size+"    "+delta,Font,new RectangleF(r.X+10,r.Y+24,r.Width-20,18),z.HasDelta&&z.Delta>0?Style.Amber:Style.Mint);Modern.Text(g,z.Status+" · "+Core.Stamp(z.LastUtc),Font,new RectangleF(r.X+10,r.Y+42,r.Width-20,16),Style.Muted);}
  }
  protected override void ContentClick(Point p){int i=p.Y/71;if(i>=0&&i<rows.Count){selected=i;AccessibleDescription=rows[i].Path;Invalidate();}}
  protected override void ContentHover(Point p){int i=p.Y/71;if(i==lastTip)return;lastTip=i;var z=i>=0&&i<rows.Count?rows[i]:null;tip.SetToolTip(this,z==null?"":z.Path+"\nFiles: "+z.Files+" • Links skipped: "+z.Links+" • Unreadable: "+z.Issues+(z.HasDelta?"\nCompared to "+Core.Stamp(z.ComparedUtc):""));}
  protected override void OnKeyDown(KeyEventArgs e){if((e.KeyCode==Keys.Up||e.KeyCode==Keys.Down)&&rows.Count>0){selected=Math.Max(0,Math.Min(rows.Count-1,selected+(e.KeyCode==Keys.Up?-1:1)));EnsureVisible(selected*71,(selected+1)*71);Invalidate();e.Handled=true;}else base.OnKeyDown(e);}
  protected override void Dispose(bool d){if(d)tip.Dispose();base.Dispose(d);}
 }
 internal sealed class DriveChoices:SlimScrollPane {
  readonly List<string> roots; readonly HashSet<string> chosen;int active;
  public DriveChoices(IEnumerable<string> all,IEnumerable<string> selected){roots=all.ToList();chosen=new HashSet<string>(selected,StringComparer.OrdinalIgnoreCase);AccessibleName="Taskbar drive choices";AccessibleRole=AccessibleRole.List;}
  internal IEnumerable<string> Selected{get{return roots.Where(r=>chosen.Contains(r));}}
  protected override int ContentHeight(int width){return Math.Max(44,roots.Count*46);}
  protected override void PaintContent(Graphics g,int width){for(int i=0;i<roots.Count;i++){var r=new RectangleF(2,i*46+3,width-5,40);bool yes=chosen.Contains(roots[i]);Modern.Fill(g,r,9,yes?Color.FromArgb(42,67,67):Style.Panel);if(i==active&&Focused)Modern.Stroke(g,r,9,Style.Mint);Modern.Fill(g,new RectangleF(r.X+9,r.Y+11,32,18),9,yes?Style.Mint:Modern.Track);Modern.Fill(g,new RectangleF(r.X+(yes?25:12),r.Y+14,12,12),6,yes?Style.Bg:Style.Muted);Modern.Text(g,roots[i].TrimEnd('\\')+"  Local fixed drive",Font,new RectangleF(r.X+51,r.Y,Math.Max(1,r.Width-57),r.Height),yes?Style.Mint:Style.Text);}}
  void Toggle(int i){if(i<0||i>=roots.Count)return;active=i;if(!chosen.Remove(roots[i])){if(chosen.Count<4)chosen.Add(roots[i]);}AccessibleDescription=chosen.Count+" drive(s) selected";EnsureVisible(i*46,(i+1)*46);Invalidate();}
  protected override void ContentClick(Point p){Toggle(p.Y/46);}
  protected override void OnKeyDown(KeyEventArgs e){if(e.KeyCode==Keys.Space||e.KeyCode==Keys.Enter){Toggle(active);e.Handled=true;return;}if(e.KeyCode==Keys.Up||e.KeyCode==Keys.Down){active=Math.Max(0,Math.Min(roots.Count-1,active+(e.KeyCode==Keys.Up?-1:1)));EnsureVisible(active*46,(active+1)*46);Invalidate();e.Handled=true;return;}base.OnKeyDown(e);}
 }
 internal sealed class ControlScrollHost:Panel {
  readonly Panel viewport=new Panel(),content=new Panel();readonly Rail rail;int totalHeight,offset;bool arranging;int lastWidth=-1;
  public Panel Content{get{return content;}}
  public int ViewWidth{get{return Math.Max(1,ClientSize.Width-(totalHeight>ClientSize.Height?14:0));}}
  public int ScrollOffset{get{return offset;}}public int Maximum{get{return Math.Max(0,totalHeight-ClientSize.Height);}}
  internal event EventHandler ViewportChanged;
  internal ControlScrollHost(){AutoScroll=false;BackColor=Style.Bg;Dock=DockStyle.Fill;AccessibleName="Scrollable settings";AccessibleRole=AccessibleRole.Pane;viewport.BackColor=content.BackColor=Style.Bg;viewport.AutoScroll=false;content.AutoScroll=false;viewport.Controls.Add(content);Controls.Add(viewport);rail=new Rail(this);Controls.Add(rail);Hook(content);}
  internal void ContentHeight(int h){totalHeight=Math.Max(0,h);Arrange();}
  internal void ScrollTo(int p){offset=Math.Max(0,Math.Min(Maximum,p));Arrange();}
  internal void WheelBy(int d){ScrollTo(offset-(int)Math.Round(d/120.0*52));}
  internal void EnsureVisible(Rectangle r){if(r.Top<offset)ScrollTo(r.Top);else if(r.Bottom>offset+ClientSize.Height)ScrollTo(r.Bottom-ClientSize.Height);}
  void Hook(Control c){c.ControlAdded+=(s,e)=>Hook(e.Control);if(!(c is NumericUpDown)&&!(c is PillSelect)&&!(c is SmoothSlider))c.MouseWheel+=(s,e)=>{WheelBy(e.Delta);var h=e as HandledMouseEventArgs;if(h!=null)h.Handled=true;};c.Enter+=(s,e)=>{if(c!=content&&c.CanSelect&&c.Visible){try{var r=content.RectangleToClient(c.RectangleToScreen(c.ClientRectangle));EnsureVisible(r);}catch{}}};foreach(Control child in c.Controls)Hook(child);}
  protected override void OnSizeChanged(EventArgs e){base.OnSizeChanged(e);Arrange();}
  protected override void OnMouseWheel(MouseEventArgs e){WheelBy(e.Delta);var h=e as HandledMouseEventArgs;if(h!=null)h.Handled=true;}
  void Arrange(){if(arranging||rail==null)return;arranging=true;try{int w=ViewWidth,h=Math.Max(0,ClientSize.Height);offset=Math.Max(0,Math.Min(Maximum,offset));viewport.Bounds=new Rectangle(0,0,w,h);content.Bounds=new Rectangle(0,-offset,w,Math.Max(h,totalHeight));rail.Visible=Maximum>0;rail.Bounds=new Rectangle(w,0,Math.Max(0,ClientSize.Width-w),h);rail.Invalidate();}finally{arranging=false;}if(lastWidth!=ViewWidth){lastWidth=ViewWidth;if(ViewportChanged!=null)ViewportChanged(this,EventArgs.Empty);}}
  internal Rectangle Thumb{get{if(Maximum<=0||Height<25)return Rectangle.Empty;int travel=Math.Max(1,Height-8);int h=Math.Min(travel,Math.Max(25,(int)Math.Round(travel*Height/(double)Math.Max(Height,totalHeight))));return new Rectangle(2,4+(int)Math.Round((travel-h)*offset/(double)Maximum),10,h);}}
  sealed class Rail:Control{readonly ControlScrollHost owner;int dragY,dragOffset;bool drag,hot;
   internal Rail(ControlScrollHost o){owner=o;SetStyle(ControlStyles.UserPaint|ControlStyles.OptimizedDoubleBuffer|ControlStyles.Selectable|ControlStyles.ResizeRedraw,true);TabStop=true;AccessibleRole=AccessibleRole.ScrollBar;AccessibleName="Settings scrollbar";BackColor=Style.Bg;}
   protected override void OnPaint(PaintEventArgs e){var g=e.Graphics;g.Clear(BackColor);g.SmoothingMode=SmoothingMode.AntiAlias;var t=owner.Thumb;if(t.IsEmpty)return;Modern.Fill(g,new RectangleF(5,4,4,Height-8),2,Color.FromArgb(55,Modern.Track));Modern.Fill(g,new RectangleF(5,t.Y,4,t.Height),2,drag||hot||Focused?Style.Mint:Color.FromArgb(140,177,191,204));}
   protected override void OnMouseDown(MouseEventArgs e){base.OnMouseDown(e);if(e.Button!=MouseButtons.Left)return;Focus();var t=owner.Thumb;if(t.Contains(e.Location)){drag=true;dragY=e.Y;dragOffset=owner.ScrollOffset;Capture=true;}else owner.ScrollTo(owner.ScrollOffset+(e.Y<t.Y?-owner.Height:owner.Height));}
   protected override void OnMouseMove(MouseEventArgs e){base.OnMouseMove(e);if(!drag)return;int travel=Math.Max(1,Height-8-owner.Thumb.Height);owner.ScrollTo(dragOffset+(int)Math.Round((e.Y-dragY)*owner.Maximum/(double)travel));}
   protected override void OnMouseUp(MouseEventArgs e){base.OnMouseUp(e);drag=false;Capture=false;Invalidate();}
   protected override void OnMouseEnter(EventArgs e){hot=true;Invalidate();base.OnMouseEnter(e);}
   protected override void OnMouseLeave(EventArgs e){hot=false;Invalidate();base.OnMouseLeave(e);}
   protected override void OnMouseWheel(MouseEventArgs e){owner.WheelBy(e.Delta);}
   protected override bool IsInputKey(Keys k){var x=k&Keys.KeyCode;return x==Keys.Up||x==Keys.Down||x==Keys.Home||x==Keys.End||x==Keys.PageUp||x==Keys.PageDown||base.IsInputKey(k);}
   protected override void OnKeyDown(KeyEventArgs e){switch(e.KeyCode){case Keys.Up:owner.ScrollTo(owner.ScrollOffset-28);break;case Keys.Down:owner.ScrollTo(owner.ScrollOffset+28);break;case Keys.PageUp:owner.ScrollTo(owner.ScrollOffset-owner.Height);break;case Keys.PageDown:owner.ScrollTo(owner.ScrollOffset+owner.Height);break;case Keys.Home:owner.ScrollTo(0);break;case Keys.End:owner.ScrollTo(owner.Maximum);break;default:base.OnKeyDown(e);return;}e.Handled=true;}
  }
 }
 internal static class OutsidePolicy {
  internal static bool Dismiss(bool visible,bool modal,Point point,Rectangle flyout,Rectangle widget,IEnumerable<Rectangle> popups){return visible&&!modal&&!flyout.Contains(point)&&(widget.IsEmpty||!widget.Contains(point))&&(popups==null||!popups.Any(r=>!r.IsEmpty&&r.Contains(point)));}
 }
}
