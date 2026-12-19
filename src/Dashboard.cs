using System;
using System.IO;
using System.Linq;
using System.Drawing;
using System.Collections.Generic;
using System.Globalization;
using System.Windows.Forms;
using System.Windows.Forms.DataVisualization.Charting;
using Windows.Devices.Bluetooth;
using B=Windows.Security.Cryptography.CryptographicBuffer;
partial class Air{
 static Color bg=Color.FromArgb(244,247,249),ink=Color.FromArgb(21,43,59),muted=Color.FromArgb(79,101,119),teal=Color.FromArgb(0,137,123);
 Color[] hues={Color.FromArgb(215,98,31),Color.FromArgb(39,102,181),teal,Color.FromArgb(112,83,162)};
 Label[] nums=new Label[4],age=new Label[4];
 Label syncInfo,amount,heading;
 TextBox auth=new TextBox();Ultra reader;ulong sensorAddress;BluetoothAddressType sensorType,chargerType;
 Button sync,live;Panel prefs; 
 SortedDictionary<DateTime,double?[]> rows=new SortedDictionary<DateTime,double?[]>();
 static CultureInfo inv=CultureInfo.InvariantCulture;
 string historyFile=Path.Combine(Application.StartupPath,"device-history.csv");
 Label L(string text,int x,int y,int width,int height,int sz,Color color,bool bold=false){
 var a=new Label(){Text=text,AutoEllipsis=true,TextAlign=ContentAlignment.MiddleLeft,BackColor=Color.Transparent,ForeColor=color,Font=new Font("Microsoft YaHei UI",sz,bold?FontStyle.Bold:FontStyle.Regular)};
 a.SetBounds(x,y,width,height);Controls.Add(a);a.BringToFront();return a;}
 Button Btn(string text,int x,int y,int width,Action run){
 var b=new Button(){Text=text};Controls.Add(b);Style(b,x,y,width);b.Click+=(s,e)=>run();return b;}
 void Style(Button b,int x,int y,int width){
 b.SetBounds(x,y,width,35);b.FlatStyle=FlatStyle.Flat;b.FlatAppearance.BorderSize=0;b.BackColor=teal;b.ForeColor=Color.White;using(var rounded=RoundBox(0,0,width,35,17))b.Region=new Region(rounded);b.Cursor=Cursors.Hand;b.BringToFront();}
 static System.Drawing.Drawing2D.GraphicsPath RoundBox(int x,int y,int w,int h,int r){
 var p=new System.Drawing.Drawing2D.GraphicsPath();int d=2*r;
 p.AddArc(x,y,d,d,180,90);p.AddArc(x+w-d,y,d,d,270,90);p.AddArc(x+w-d,y+h-d,d,d,0,90);p.AddArc(x,y+h-d,d,d,90,90);p.CloseFigure();return p;}
 void Card(int x,int y,int width,int height,Color c){
 Paint+=(s,e)=>{if(prefs!=null&&prefs.Visible)return;int j=(x-24)/174;int left=x+(x==733?grow:Shift(j)),cw=width+(x==733?dx-grow:y==320?grow:Shift(j+1)-Shift(j)),ch=height+(height>200?dy:0);e.Graphics.SmoothingMode=System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
 using(var brush=new SolidBrush(surface))using(var shadow=new SolidBrush(Color.FromArgb(13,32,53,72)))
 using(var p=RoundBox(left,y,cw,ch,17))using(var q=RoundBox(left,y+2,cw,ch,17)){
 e.Graphics.FillPath(shadow,q);e.Graphics.FillPath(brush,p);}};} Control[] regular; void ToggleSettings(){if(regular==null)regular=Controls.Cast<Control>().Where(c=>c.Visible&&c.Top>60&&c!=prefs).ToArray();bool opening=!prefs.Visible;if(opening)regular=Controls.Cast<Control>().Where(c=>c.Visible&&c.Top>60&&c!=prefs).ToArray();foreach(var c in regular)c.Visible=!opening;prefs.Visible=opening;settingsBtn.Text=opening?"返回监测":"设置";prefs.BringToFront();if(!opening)PlotHours();RepaintView();} void Design(){
 SuspendLayout();DoubleBuffered=true;BackColor=bg;ForeColor=ink;ClientSize=new Size(1120,694);Text="Air 5.3   ·   宿舍监测";
 foreach(Control c in Controls)c.Visible=false;
 L("Air    宿舍监测",24,10,300,46,17,ink,true);
 L("米家智能温湿度计 3 Pro",24,68,330,36,13,ink,true);
 L("酷态科 10 Ultra",746,68,336,36,13,ink,true);
 settingsBtn=Btn("设置",980,16,114,()=>{ToggleSettings();});
 var cb=Controls.OfType<CheckBox>().First();cb.Visible=true;cb.Location=new Point(835,24);cb.BringToFront();
 for(int i=0;i<4;i++){
 int x=24+i*174;Card(x,113,162,121,Color.White);
 var title=L(names[i],x+14,122,114,26,11,ink);title.BackColor=Color.White;
 nums[i]=L("—",x+12,148,147,48,22,hues[i],true);nums[i].BackColor=Color.White;
 age[i]=L("等待数据",x+14,200,136,25,9,muted);age[i].BackColor=Color.White;
 {int m=i;foreach(Control c in new Control[]{nums[i],age[i],title}){c.Cursor=Cursors.Hand;c.Click+=(s,e)=>metric.SelectedIndex=m;}}int mark=i;Paint+=(sender,ev)=>{using(var b=new SolidBrush(hues[mark])){ev.Graphics.SmoothingMode=System.Drawing.Drawing2D.SmoothingMode.AntiAlias;if(!prefs.Visible && metric.SelectedIndex==mark)using(var pen=new Pen(hues[mark],2))using(var edge=RoundBox(x+Shift(mark),113,162+Shift(mark+1)-Shift(mark),121,17))ev.Graphics.DrawPath(pen,edge);}};var sr=chart.Series[i];sr.Color=hues[i];sr.MarkerSize=3;sr.ToolTip="#VALX{MM/dd HH:mm:ss}   #VALY";sr.BorderWidth=2;
 }
 state.Visible=true;state.SetBounds(26,246,675,26);state.ForeColor=muted;
 heading=L("环境趋势",24,276,110,35,12,ink,true);amount=L("加载中",145,278,408,32,9,muted);Card(24,320,683,269,Color.White);HourUI();
 chart.Visible=false;chart.SetBounds(24,320,683,218);
 var axis=chart.ChartAreas[0];axis.AxisX.LabelStyle.Format="MM/dd HH:mm";axis.AxisY.MajorGrid.LineColor=bg;axis.AxisY2.MajorGrid.Enabled=false;
 foreach(var a in new[]{axis.AxisX,axis.AxisY,axis.AxisY2}){a.LabelStyle.ForeColor=muted;a.LineColor=Color.LightGray;}
 sync=Btn("增量同步历史",24,604,142,()=>ConnectMeter(true));new ToolTip().SetToolTip(sync,"默认增量补缺，按住 Shift 点击可全量同步");live=Btn("主动读取",178,604,118,()=>ConnectMeter(false));
 syncInfo=L("按一下温湿度计按键唤醒，再连接。",25,645,685,36,9,muted);
 Card(733,113,362,476,Color.White);
 total.Visible=true;total.Font=new Font("Segoe UI",24,FontStyle.Bold);total.SetBounds(752,146,323,58);total.BackColor=Color.White;
 L("总输出功率",754,122,255,28,10,muted).BackColor=Color.White;
 power.Visible=true;power.SetBounds(754,211,333,33);power.ForeColor=muted;power.BackColor=Color.White;power.Font=new Font(Font.FontFamily,9);
 for(int j=0;j<4;j++){
 int x=752+82*j;L(new[]{"端口","电压 V","电流 A","功率 W"}[j],x,268,80,32,9,muted).BackColor=Color.White;
 for(int i=0;i<4;i++){var a=j==0?L(new[]{"C1","C2","C3","A"}[i],x,317+60*i,79,40,11,ink,true):cells[i,j-1];
 a.Visible=true;a.SetBounds(x,317+60*i,80,40);a.BackColor=Color.White;a.ForeColor=j==3?teal:ink;a.TextAlign=ContentAlignment.MiddleLeft;a.BringToFront();}}
 connect.Visible=true;Style(connect,744,604,112);phase.Visible=true;phase.SetBounds(745,649,355,40);phase.ForeColor=muted;
 L("连续 12 秒未更新时隐藏旧值",863,605,235,34,9,muted);
 prefs=new Panel(){Left=20,Top=63,Width=1080,Height=565,BackColor=Color.White};Controls.Add(prefs);
 for(int i=0;i<3;i++){
 var f=new[]{box,auth,secret}[i];int y=117+i*113;
 var t=L(new[]{"3 Pro   /   广播 BindKey   ·   32 位","3 Pro   /   直连 Token   ·   24 位","10 Ultra   /   直连 Token   ·   24 位"}[i],40,y,750,32,12,ink,true);prefs.Controls.Add(t);
 f.Visible=true;f.UseSystemPasswordChar=true;f.SetBounds(40,y+47,415,33);prefs.Controls.Add(f);
 int before=Controls.Count;var old=Controls.Cast<Control>().ToArray();KeyRow(f,new[]{"3Pro","3Token","10U"}[i],480);
 foreach(Control c in Controls.Cast<Control>().Except(old).ToArray()){prefs.Controls.Add(c);c.Top=y+(c is Button?43:49);if(c is Button)Style((Button)c,c.Left,c.Top,95);}
 }
 prefs.Controls.Add(L("密钥由 Windows 当前用户加密保存。输入后，请分别点击加密保存。",40,473,800,40,10,muted));
 prefs.Visible=false;
 Shown+=(s,e)=>{regular=Controls.Cast<Control>().Where(c=>c.Visible&&c.Top>60&&c!=prefs).ToArray();LoadArchive();};FormClosing+=(s,e)=>{if(reader!=null)reader.stop=true;};
 InitView(cb);ResumeLayout(true);}
 void ConnectMeter(bool hist){
 if(reader!=null){reader.stop=true;return;}
 if(sensorAddress==0){syncInfo.Text="还未发现 3 Pro，请按一下设备按键。";return;}
 if(!System.Text.RegularExpressions.Regex.IsMatch(auth.Text,"^[a-fA-F0-9]{24}$")){syncInfo.Text="请在设置中填写 3 Pro 的 24 位 Token。";ToggleSettings();return;}
 byte[] key;B.CopyToByteArray(B.DecodeFromHexString(auth.Text),out key);
 var target=sensorAddress;var u=new Ultra(){sensor=true,history=hist,addressType=sensorType};reader=u;
 if(hist){
 bool full=(Control.ModifierKeys & Keys.Shift)!=0;
 u.startIndex=full?0:Ultra.ResumeIndex(hours.Values);
 if(!full)u.known=new System.Collections.Generic.HashSet<DateTimeOffset>(hours.Keys);
 }
 sync.Enabled=hist;live.Enabled=!hist;(hist?sync:live).Text="停止";
 int packets=0,added=0,parsed=0;u.status=t=>Ui(()=>syncInfo.Text=t);
 u.measurement=(i,x)=>Ui(()=>{var r=new double?[4];r[i]=x;Store(DateTime.Now,r,false);state.Text="3 Pro   ·   主动读取   "+DateTime.Now.ToString("HH:mm:ss");});
 u.record=raw=>{Ui(()=>{packets++;try{

 foreach(var h in Hour.Decode(raw)){parsed++;if(!hours.ContainsKey(h.time))added++;else if(u.known!=null)continue;hours[h.time]=h;}if(packets%20==1)PlotHours();syncInfo.Text="收到 "+packets+" 包，已解析 "+parsed+" 条";
 }catch(Exception ex){Log(ex);syncInfo.Text="设备记录写入失败";}});};
 System.Threading.Tasks.Task.Run(()=>{
 var elapsed=System.Diagnostics.Stopwatch.StartNew();string result="";
 try{u.Run(target,key);if(!hist)result=((u.fields&3)==3?"温湿度已读取":"仅收到部分指标")+" · "+elapsed.Elapsed.TotalSeconds.ToString("0.0")+" 秒";}catch(UnauthorizedAccessException){result="Windows 拒绝蓝牙访问";}catch(TimeoutException){result=hist?u.stage+" · 超时":"主动读取超时";u.Trace(result);}catch(Exception ex){u.Trace(u.stage+" "+ex.GetType().Name);Log(ex);result=ex is InvalidOperationException?ex.Message:u.stage+" · 通信异常 "+ex.HResult.ToString("X");}
 finally{Array.Clear(key,0,key.Length);Ui(()=>{reader=null;sync.Enabled=live.Enabled=true;sync.Text="增量同步历史";live.Text="主动读取";
 syncInfo.Text=u.stop?"已停止":result!=""?result:hist?"同步结束 · "+packets+" 包 / 解析 "+parsed+" 条 / 新增 "+added+" 条":"本次主动读取结束";RenderRows();if(hist){PlotHours();try{Hour.Export(hours.Values,exportPath);}catch(Exception err){Log(err);syncInfo.Text+=" · CSV 写入失败";}}});}
 });}
}
