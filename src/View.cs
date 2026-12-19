using System;
using System.Drawing;
using System.Windows.Forms;
using System.Linq;
using System.IO;
using System.Collections.Generic;
partial class Air {
 bool night,laying;
 Button themeButton,settingsBtn,startButton;
 Label startInfo;
 CheckBox startModel;
 void UpdateStartup(){
 bool available=startModel.Enabled, active=startModel.Checked,old=object.Equals(startModel.Tag,true);
 startButton.Enabled=available;
 startButton.Text=!available?"不可用":active?"关闭自启动":old?"改用当前版本":"开启自启动";
 startInfo.Text=!available?"无法访问启动项":active?"已开启":old?"旧版已设置":"未开启";
 startInfo.ForeColor=active?(night?Color.FromArgb(78,219,190):teal):prefs.ForeColor;
 startButton.BackColor=active?(night?Color.FromArgb(49,55,66):Color.FromArgb(218,233,237)):(night?Color.FromArgb(78,219,190):teal);
 startButton.ForeColor=active?prefs.ForeColor:night?BackColor:Color.White;
 }
 void RepaintView(){
 if(IsDisposed||!IsHandleCreated)return;
 Invalidate(true);Refresh();
 }
 
 string themeFile=Path.Combine(Application.StartupPath,"air-theme.txt");
 Color surface;
 Dictionary<Control,Rectangle> layout=new Dictionary<Control,Rectangle>();
 Dictionary<Control,Color[]> originals=new Dictionary<Control,Color[]>();
 int dx,dy,grow;
 int Shift(int i){return i*grow/4;}
 void InitView(CheckBox startup){
 AutoScaleMode=AutoScaleMode.None;AutoScroll=false;
 startup.Visible=false;startModel=startup;
 prefs.Controls.Add(L("开机自启动",40,31,125,37,12,ink,true));
 startButton=Btn("",174,32,165,()=>{startup.Checked=!startup.Checked;UpdateStartup();});
 prefs.Controls.Add(startButton);
 startInfo=L("",355,31,255,37,11,muted);prefs.Controls.Add(startInfo);
 prefs.Controls.Add(L("外观",675,32,80,36,11,ink));themeButton=Btn("深色模式",760,32,186,()=>Palette(!night,true));prefs.Controls.Add(themeButton);
 
 chart.Visible=false;
  foreach(Control c in Controls.Cast<Control>().Concat(prefs.Controls.Cast<Control>())){
 if(c is Button||c is ComboBox||c is Label&&c.Font.Size<=10)c.Font=new Font("Microsoft YaHei UI",14,FontStyle.Regular,GraphicsUnit.Pixel);
 if(c is Label&&c.Font.Bold&&c.Font.Size>=11)c.Font=new Font("Microsoft YaHei UI",c.Font.Size,FontStyle.Regular);
 }
 for(int i=0;i<4;i++)nums[i].Font=new Font("Segoe UI Semibold",31,FontStyle.Regular,GraphicsUnit.Pixel);
 total.Font=new Font("Segoe UI Semibold",34,FontStyle.Regular,GraphicsUnit.Pixel);
 foreach(Control c in Controls)layout[c]=c.Bounds;
 foreach(var c in Controls.Cast<Control>().Concat(prefs.Controls.Cast<Control>()))originals[c]=new[]{c.BackColor,c.ForeColor};
 bool useDark=true;
 try{if(File.Exists(themeFile))useDark=File.ReadAllText(themeFile)!="light";}catch(IOException){}
 Palette(useDark,false);
 MinimumSize=SizeFromClientSize(new Size(1030,640));
 Resize+=delegate{Fit();};Fit();
 }
 [System.Runtime.InteropServices.DllImport("dwmapi.dll")]static extern int DwmSetWindowAttribute(IntPtr h,int id,ref int val,int size);
 void Palette(bool on,bool persist){
 SuspendLayout();prefs.SuspendLayout();try{night=on;surface=on?Color.FromArgb(31,35,43):Color.White;
 Color text=on?Color.FromArgb(239,244,250):ink;
 Color soft=on?Color.FromArgb(186,200,217):muted;
 Color aqua=on?Color.FromArgb(78,219,190):teal;
 BackColor=on?Color.FromArgb(16,18,23):bg;ForeColor=text;
 foreach(var kv in originals){
 var c=kv.Key;var b=kv.Value[0];var f=kv.Value[1];
 if(c==chart||c==startModel)continue;
 if(c is Button){
 bool main=c==sync||c==connect;
 c.BackColor=main?aqua:on?Color.FromArgb(49,55,66):Color.FromArgb(218,233,237);
 c.ForeColor=main?(on?BackColor:Color.White):text;continue;}
 if(c is TextBox||c is ComboBox){c.BackColor=on?Color.FromArgb(46,52,63):Color.White;c.ForeColor=text;if(c is ComboBox)((ComboBox)c).FlatStyle=FlatStyle.Flat;continue;}
 if(c is Label || c==prefs || c is CheckBox){
 c.BackColor=b==Color.White||c==prefs?surface:c==state||c==phase||c is CheckBox?BackColor:c.Parent==prefs?surface:b;
 c.ForeColor=f==muted?soft:f==teal||c==total?aqua:text;
 }}
 hues=on?new[]{Color.FromArgb(255,163,94),Color.FromArgb(105,183,255),aqua,Color.FromArgb(190,158,255)}:new[]{Color.FromArgb(215,98,31),Color.FromArgb(39,102,181),teal,Color.FromArgb(112,83,162)};
 for(int i=0;i<4;i++)nums[i].ForeColor=hues[i];
 hourly.Theme(on,surface,text,soft,hues);
 themeButton.Text=on?"切换至浅色模式":"切换至深色模式";
 int flag=on?1:0;if(IsHandleCreated)DwmSetWindowAttribute(Handle,20,ref flag,4);
 UpdateStartup();}finally{prefs.ResumeLayout(false);ResumeLayout(false);}RepaintView();
 if(persist)try{File.WriteAllText(themeFile,on?"dark":"light");}catch(Exception ex){Log(ex);}
 }
 void Fit(){
 if(AutoScrollPosition!=Point.Empty)AutoScrollPosition=Point.Empty;if(laying||WindowState==FormWindowState.Minimized)return;
 laying=true;SuspendLayout();
 try{
 dx=Math.Max(-90,ClientSize.Width-1120);dy=Math.Max(-54,ClientSize.Height-694);grow=dx*73/100;
 int right=dx-grow;
 foreach(var kv in layout){
 var c=kv.Key;var r=kv.Value;int x=r.X,y=r.Y;
 if(c==prefs){r.X=Math.Max(0,r.X+dx/2);r.Y+=dy/2;r.Width=Math.Min(1080,ClientSize.Width);}
 else if(y<60){if(x>600)r.X+=dx;}
 else if(c==hourly){r.Width+=grow;r.Height+=dy;using(var p=RoundBox(0,0,r.Width,r.Height,17))c.Region=new Region(p);}
 else if(y>=600){r.Y+=dy;if(x>=730)r.X+=grow;if(c==syncInfo)r.Width+=grow;}
 else if(x>=730){
 r.X+=grow;
 if(y>=268){int j=(x-752)/82;r.X+=j*right/4;r.Width+=right/4;r.Y+=dy*(y-210)/358;}
 else r.Width+=right;
 }
 else if(y>=120&&y<234){int j=(x-24)/174;r.X+=Shift(j);r.Width+=Shift(j+1)-Shift(j);}
 else if(c is ComboBox)r.X+=grow;
 else if(c==amount||c==state)r.Width+=grow;
 if(c.Bounds!=r)c.Bounds=r;
 }
 }finally{ResumeLayout(false);laying=false;Invalidate(true);}
 }
}
sealed class AirSelect:ComboBox{
 public AirSelect(){DrawMode=DrawMode.OwnerDrawFixed;ItemHeight=26;FlatStyle=FlatStyle.Flat;}
 protected override void OnDrawItem(DrawItemEventArgs e){
 if(e.Index<0)return;
 bool hot=(e.State&DrawItemState.Selected)!=0&&(e.State&DrawItemState.ComboBoxEdit)==0;
 using(var b=new SolidBrush(hot?Color.FromArgb(0,118,110):BackColor))e.Graphics.FillRectangle(b,e.Bounds);
 TextRenderer.DrawText(e.Graphics,Items[e.Index].ToString(),Font,new Rectangle(e.Bounds.X+6,e.Bounds.Y,e.Bounds.Width-6,e.Bounds.Height),hot?Color.White:ForeColor,TextFormatFlags.VerticalCenter|TextFormatFlags.Left|TextFormatFlags.NoPadding);
 }
 protected override void WndProc(ref Message m){
 base.WndProc(ref m);
 if(m.Msg!=15&&m.Msg!=792&&m.Msg!=791)return;if(m.Msg!=15&&m.WParam==IntPtr.Zero)return;
 using(var g=m.Msg==15?Graphics.FromHwnd(Handle):Graphics.FromHdc(m.WParam)){
 using(var bg=new SolidBrush(BackColor))g.FillRectangle(bg,ClientRectangle);
 TextRenderer.DrawText(g,Text,Font,new Rectangle(8,0,Width-28,Height),ForeColor,TextFormatFlags.VerticalCenter|TextFormatFlags.Left|TextFormatFlags.NoPadding);
 int x=Width-15,y=Height/2;
 g.SmoothingMode=System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
 using(var pen=new Pen(ForeColor,1.5f))g.DrawLines(pen,new[]{new Point(x-4,y-2),new Point(x,y+2),new Point(x+4,y-2)});
 if(Focused)using(var p=new Pen(Color.FromArgb(57,182,167)))g.DrawRectangle(p,0,0,Width-1,Height-1);
 }}
}
