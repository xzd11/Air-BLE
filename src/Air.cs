using System;
using System.IO;
using System.Drawing;
using System.Windows.Forms;
using System.Windows.Forms.DataVisualization.Charting;
using Windows.Devices.Bluetooth.Advertisement;
using Windows.Security.Cryptography;
using Windows.Security.Cryptography.Core;
using B=Windows.Security.Cryptography.CryptographicBuffer;
partial class Air:Form{
 BluetoothLEAdvertisementWatcher w=new BluetoothLEAdvertisementWatcher();
 Label state=new Label(), values=new Label();
 TextBox box=new TextBox(); Chart chart=new Chart(); NotifyIcon tray=new NotifyIcon();
 string[] names={"温度 °C","湿度 %","CO₂ ppm","电量 %"};
 double?[] v=new double?[4]; DateTime alert; string last="",pending="";
 string file=Path.Combine(Application.StartupPath,"readings-v4.csv");
 static System.Threading.EventWaitHandle wake;
 static void Log(Exception ex){try{File.AppendAllText(Path.Combine(Application.StartupPath,"Air-errors.log"),DateTime.Now+" "+ex.GetType().Name+" "+ex.StackTrace+Environment.NewLine);}catch{}}
  [System.Runtime.InteropServices.DllImport("kernel32.dll")] static extern int GetCurrentThreadId();
 [System.Runtime.InteropServices.DllImport("user32.dll")] static extern IntPtr GetThreadDesktop(int id);
 [System.Runtime.InteropServices.DllImport("user32.dll",CharSet=System.Runtime.InteropServices.CharSet.Unicode)] static extern bool GetUserObjectInformation(IntPtr h,int index,System.Text.StringBuilder name,int length,out int needed);
 static string CurrentDesktop(){
 var name=new System.Text.StringBuilder(512);int needed;
 return GetUserObjectInformation(GetThreadDesktop(GetCurrentThreadId()),2,name,1024,out needed)?name.ToString():System.Diagnostics.Process.GetCurrentProcess().Id.ToString();}
 [STAThread] static void Main(){
 bool first;wake=new System.Threading.EventWaitHandle(false,System.Threading.EventResetMode.AutoReset,"Local\\Air46Desktop_"+CurrentDesktop(),out first);
 if(!first){wake.Set();return;}
 Application.EnableVisualStyles();Application.ThreadException+=(s,e)=>Log(e.Exception);
 Application.Run(new Air());GC.KeepAlive(wake);}
  [System.Runtime.InteropServices.DllImport("user32.dll")] static extern bool ShowWindow(IntPtr h,int cmd);
 [System.Runtime.InteropServices.DllImport("user32.dll")] static extern bool SetForegroundWindow(IntPtr h);
 [System.Runtime.InteropServices.DllImport("user32.dll")] static extern bool IsWindowVisible(IntPtr h);
 void RestoreAir(){
 ShowInTaskbar=true;Show();WindowState=FormWindowState.Normal;
 var area=Screen.PrimaryScreen.WorkingArea;
 Size=new Size(Math.Min(Width,area.Width),Math.Min(Height,area.Height));
 Location=new Point(area.Left+(area.Width-Width)/2,area.Top+(area.Height-Height)/2);
 ShowWindow(Handle,9);ShowWindow(Handle,5);BringToFront();Activate();SetForegroundWindow(Handle);
 try{File.AppendAllText(Path.Combine(Application.StartupPath,"window-status.txt"),DateTime.Now.ToString("o")+" visible="+IsWindowVisible(Handle)+" "+Bounds+" pid="+System.Diagnostics.Process.GetCurrentProcess().Id+Environment.NewLine);}catch{}
 }
 Label power=new Label(); DateTime seen; int db;Timer tick=new Timer();
 ulong charger; Ultra session;TextBox secret=new TextBox();Button connect=new Button();
 Label total,phase; Label[,] cells=new Label[4,3];DateTime[] updated=new DateTime[4];double[] watts=new double[4];
 Label Caption(string t,int x,int y,int width,int size){
 var l=new Label(){Text=t,Left=x,Top=y,Width=width,Height=38,Font=new Font(Font.FontFamily,size),ForeColor=ForeColor};Controls.Add(l);return l;}
 void RefreshPower(){
 double sum=0;bool full=true;for(int i=0;i<4;i++){if((DateTime.Now-updated[i]).TotalSeconds>12){
 full=false;for(int j=0;j<3;j++)cells[i,j].Text="—";}else sum+=watts[i];}
 total.Text=full?sum.ToString("0.00")+" W":"— W";}
 void Ui(Action a){if(!IsDisposed&&IsHandleCreated)try{BeginInvoke(a);}catch(InvalidOperationException){}}
 void StartPower(){
 if(session!=null){session.stop=true;connect.Enabled=false;phase.Text="正在断开";return;}
 if(charger==0){phase.Text="等待 10U 广播，请确认充电器通电";return;}
 if(!System.Text.RegularExpressions.Regex.IsMatch(secret.Text,"^[a-fA-F0-9]{24}$")){phase.Text="请输入 10U 的 24 位十六进制 Token";return;}
 byte[] token;B.CopyToByteArray(B.DecodeFromHexString(secret.Text),out token);
 var target=charger;var u=new Ultra(){addressType=chargerType};session=u;connect.Text="断开";secret.Enabled=false;
 u.status=t=>Ui(()=>phase.Text=t);
 u.update=(i,volt,amp)=>Ui(()=>{
 if(session!=u||u.stop)return;
 updated[i]=DateTime.Now;watts[i]=volt*amp;
 cells[i,0].Text=volt.ToString("0.0");cells[i,1].Text=amp.ToString("0.0");cells[i,2].Text=watts[i].ToString("0.00");RefreshPower();phase.Text="最近更新   "+DateTime.Now.ToString("HH:mm:ss");});
 System.Threading.Tasks.Task.Run(()=>{
 string result="已断开";
 try{u.Run(target,token);}catch(UnauthorizedAccessException){result="Windows 拒绝蓝牙访问，请检查应用权限";}
 catch(TimeoutException){result="通信超时，请退出手机控制页后重连";}
 catch(Exception err){Log(err);result=err is InvalidOperationException?err.Message:"连接中断 · "+err.HResult.ToString("X");}
 finally{Array.Clear(token,0,token.Length);Ui(()=>{session=null;secret.Enabled=true;connect.Enabled=true;connect.Text="连接";phase.Text=u.stop?"已断开":result;Array.Clear(updated,0,4);RefreshPower();});}
 });}
 void KeyRow(TextBox field,string id,int left){
 var save=new Button(){Text="加密保存",Left=left,Top=458,Width=95,Height=34};
 var forget=new Button(){Text="删除密钥",Left=left+100,Top=458,Width=95,Height=34};
 var note=Caption("未保存",left+201,465,165,9);
 Controls.AddRange(new Control[]{save,forget});
 field.TextChanged+=(s,e)=>note.Text="未保存当前输入";
 try{var value=Vault.Load(id);if(value!=""){field.Text=value;note.Text="已自动填入";}}
 catch{note.Text="读取失败，请重填";}
 save.Click+=(s,e)=>{try{Vault.Save(id,field.Text);note.Text="已加密保存";}
 catch(FormatException){note.Text=id!="3Pro"?"需 24 位十六进制":"需 32 位十六进制";}
 catch{note.Text="保存失败，请检查权限";}};
 forget.Click+=(s,e)=>{
 if(MessageBox.Show("删除 "+id+" 的本机密钥并清空输入框？","删除密钥",MessageBoxButtons.YesNo,MessageBoxIcon.Question)!=DialogResult.Yes)return;
 try{Vault.Forget(id);if(id=="10U"&&session!=null)session.stop=true;field.Clear();note.Text="已删除";}
 catch{note.Text="删除失败，请重试";}};
 }
 void SetupPower(){
 Controls.Add(new Panel(){Left=716,Top=22,Height=456,Width=1,BackColor=Color.Gainsboro});
 Caption("酷态科 10 Ultra",740,20,210,15);total=Caption("— W",965,18,150,18);total.ForeColor=Color.Teal;
 power=Caption("正在监听蓝牙",740,68,370,10);
 Caption("端口",740,115,70,10);Caption("电压 V",820,115,84,10);Caption("电流 A",915,115,84,10);Caption("功率 W",1010,115,95,10);
 for(int i=0;i<4;i++){int y=154+i*42;Caption(new[]{"C1","C2","C3","A"}[i],740,y,65,12);for(int j=0;j<3;j++)cells[i,j]=Caption("—",820+95*j,y,91,12);}
 Caption("10U Token   ·   24 位",740,335,365,10);
 secret.SetBounds(740,370,255,32);secret.UseSystemPasswordChar=true;connect.SetBounds(1004,365,90,36);connect.Text="连接";Controls.AddRange(new Control[]{secret,connect});
 connect.Click+=(s,e)=>StartPower();phase=Caption("等待连接",740,418,370,10);
 FormClosing+=(s,e)=>{if(session!=null)session.stop=true;}; tick.Interval=250;tick.Tick+=(s,e)=>{if(DateTime.UtcNow>=retryScan && (w.Status==BluetoothLEAdvertisementWatcherStatus.Aborted || w.Status==BluetoothLEAdvertisementWatcherStatus.Stopped)){retryScan=DateTime.UtcNow.AddSeconds(15);try{w.Start();}catch(Exception ex){Log(ex);}}
 RefreshPower();if(wake.WaitOne(0))RestoreAir();
 if(seen!=DateTime.MinValue) power.Text="酷态科 10 Ultra   ·   "+((DateTime.Now-seen).TotalSeconds<60?db+" dBm":"广播超时")+"   ·   "+seen.ToString("HH:mm:ss");
 };tick.Start();
 tray.MouseClick+=(s,e)=>{if(e.Button==MouseButtons.Left)RestoreAir();};
 var menu=new ContextMenuStrip();menu.Items.Add("显示面板",null,(s,e)=>RestoreAir());menu.Items.Add("退出",null,(s,e)=>Close());tray.ContextMenuStrip=menu;
 }
 DateTime retryScan=DateTime.MinValue; public Air(){
 Text="Air 5.3   /   米家 3 Pro   +   酷态科 10 Ultra";AutoScroll=true;ClientSize=new Size(1120,510);Font=new Font("Microsoft YaHei UI",10);BackColor=Color.White;ForeColor=Color.FromArgb(21,55,70);
 Controls.AddRange(new Control[]{values,state,box,chart});
 values.SetBounds(22,20,680,46);values.Font=new Font(Font.FontFamily,12,FontStyle.Bold);ShowData();
 state.SetBounds(24,75,680,32);state.Text="正在监听 3 Pro 蓝牙广播…";
 box.SetBounds(24,114,320,32);box.UseSystemPasswordChar=true;box.MaxLength=32;
 var label=new Label(){Text="BindKey · 32 位十六进制",AutoSize=true,Left=355,Top=117};Controls.Add(label);
 box.TextChanged+=(s,e)=>{if(box.Text.Length==32 && pending!="") Read(pending);};
 chart.SetBounds(10,160,695,245);chart.ChartAreas.Add("air");chart.Legends.Add("data");
 for(int i=0;i<4;i++){var a=chart.Series.Add(names[i]);a.ChartType=SeriesChartType.Line;a.BorderWidth=2;a.MarkerStyle=MarkerStyle.Circle;a.MarkerSize=4;a.XValueType=ChartValueType.DateTime;if(i==2)a.YAxisType=AxisType.Secondary;}
 chart.ChartAreas[0].AxisX.LabelStyle.Format="HH:mm";chart.ChartAreas[0].AxisX.MajorGrid.Enabled=false;
 var cb=new CheckBox(){Text="登录时启动",AutoSize=true,Left=25,Top=414};Controls.Add(cb);
 try{
 var run=Microsoft.Win32.Registry.CurrentUser.CreateSubKey(@"Software\Microsoft\Windows\CurrentVersion\Run");
 if(run==null)throw new UnauthorizedAccessException();
 FormClosed+=(s,e)=>run.Dispose();
 string target="\""+Application.ExecutablePath+"\"";
 string existing=run.GetValue("BlackholeAir") as string;
 cb.Checked=String.Equals(existing,target,StringComparison.OrdinalIgnoreCase);
 cb.Tag=!cb.Checked&&!String.IsNullOrEmpty(existing);
 bool busy=false;
 cb.CheckedChanged+=(s,e)=>{
 if(busy)return;
 try{if(cb.Checked)run.SetValue("BlackholeAir",target);else run.DeleteValue("BlackholeAir",false);
 cb.Tag=false;cb.Text="登录 Windows 时自动启动 Air";}catch(Exception err){Log(err);busy=true;cb.Checked=!cb.Checked;busy=false;MessageBox.Show("启动设置保存失败，请检查当前用户的注册表权限。");}};
 }catch(Exception err){Log(err);cb.Enabled=false;cb.Text="自动启动不可用，请检查注册表权限";}
 Controls.Add(new Label(){Text="最小化到托盘   ·   CO₂ ≥ 1200 ppm 提醒   ·   记录在 readings-v4.csv",AutoSize=true,Left=160,Top=416});
 tray.Icon=SystemIcons.Information;tray.Visible=true;tray.Text="3 Pro 监听中";tray.DoubleClick+=(s,e)=>{Show();WindowState=FormWindowState.Normal;Activate();};Resize+=(s,e)=>{ShowInTaskbar=true;};
 SetupPower();Design();FormClosed+=(s,e)=>{tick.Stop();try{w.Stop();}catch(Exception err){Log(err);}tray.Dispose();};
 w.Received+=(s,e)=>{try{foreach(var d in e.Advertisement.GetSectionsByType(22)){
 string h=B.EncodeToHexString(d.Data).ToUpperInvariant();
 if(h.Length<14||!h.StartsWith("95FE")||IsDisposed||!IsHandleCreated)continue;
 string product=h.Substring(8,4);
 if(product=="0E66"){var kind=e.BluetoothAddressType;ulong address=e.BluetoothAddress;int signal=e.RawSignalStrengthInDBm;BeginInvoke(new Action(()=>{if(seen==DateTime.MinValue)try{File.WriteAllText(Path.Combine(Application.StartupPath,"10U-status.txt"),DateTime.Now.ToString("o")+" "+signal+" dBm");}catch{} if(session==null){charger=address;chargerType=kind;}seen=DateTime.Now;db=signal;}));}
 if(product=="B99A"){var mac=e.BluetoothAddress;var kind=e.BluetoothAddressType;string normalized=Normalize(h,mac);Ui(()=>{sensorAddress=mac;sensorType=kind;if(normalized.Length>=26)Read(normalized);});}
 }}catch(Exception err){Log(err);}}; Shown+=(s,e)=>{BeginInvoke(new Action(RestoreAir));try{w.ScanningMode=BluetoothLEScanningMode.Active;w.Start();}catch(Exception ex){state.Text=ex.Message;}};
 }
 void ShowData(){string t="";for(int i=0;i<4;i++)t+=names[i]+"  "+(v[i].HasValue?v[i].Value.ToString("0.#"):"—")+"     ";values.Text=t;tray.Text=t.Trim().Substring(0,Math.Min(62,t.Trim().Length));}
 static byte[] Decode(string h,int offset,string key){
 int n=h.Length-14;
 Func<string,byte[]> hex=s=>{byte[] z;B.CopyToByteArray(B.DecodeFromHexString(s),out z);return z;};
 byte[] nonce=hex(h.Substring(14,12)+h.Substring(8,6)+h.Substring(n,6)),msg=hex(h.Substring(offset,n-offset)),tag=hex(h.Substring(n+6));
 using(var aes=System.Security.Cryptography.Aes.Create()){
 aes.Mode=System.Security.Cryptography.CipherMode.ECB;aes.Padding=System.Security.Cryptography.PaddingMode.None;aes.Key=hex(key);
 using(var enc=aes.CreateEncryptor()){
 Func<byte[],byte[]> E=x=>{var y=new byte[16];enc.TransformBlock(x,0,16,y,0);return y;};
 byte[] ctr=new byte[16];ctr[0]=2;nonce.CopyTo(ctr,1);
 var mask=E(ctr);var block=(byte[])ctr.Clone();block[0]=0x4A;block[15]=(byte)msg.Length;
 var mac=E(block);mac[1]^=1;mac[2]^=17;mac=E(mac);
 for(int p=0;p<msg.Length;p+=16){ctr[15]++;var stream=E(ctr);for(int j=0;j<16&&p+j<msg.Length;j++){msg[p+j]^=stream[j];mac[j]^=msg[p+j];}mac=E(mac);}
 int diff=0;for(int i=0;i<4;i++)diff|=tag[i]^mac[i]^mask[i];if(diff!=0)throw new FormatException();return msg;
 }}}
 void Read(string h){
 string time=DateTime.Now.ToString("HH:mm:ss");
 int f=Convert.ToInt32(h.Substring(4,2),16);
 if((f&64)==0){if(pending=="" && last=="")state.Text=time+"   已发现 3 Pro · 等待测量广播";return;}
 if(h==last)return;pending=h;
 try{
 int offset=26;if((f&32)!=0)offset+=(Convert.ToByte(h.Substring(26,2),16)&32)!=0?4:2;
 byte[] b;
 if((f&8)!=0){
 if(box.Text.Length!=32){state.Text=time+"   收到加密测量包，请在下方输入 BindKey";return;}
 b=Decode(h,offset,box.Text); }else B.CopyToByteArray(B.DecodeFromHexString(h.Substring(offset)),out b);
 bool ok=false;double?[] sample=new double?[4];
 for(int p=0;p+3<=b.Length;){int id=BitConverter.ToUInt16(b,p),len=b[p+2];p+=3;if(p+len>b.Length)break;
 int i=Array.IndexOf(new int[]{0x5c01,0x5c02,0x601d,0x5003},id);if(id==0x100A)i=3;
 if(i>=0 && (len==1||len==2||len==4)){
 double x=len==1?b[p]:len==2?BitConverter.ToUInt16(b,p):BitConverter.ToSingle(b,p);
 if(len==4 && Math.Abs(x)<1e-20)x=BitConverter.ToUInt32(b,p);
 if(x>=-50 && x<=(i==2?100000:100)){
 ok=true;sample[i]=x;
 }}p+=len;}
 if(!ok){state.Text="收到其他设备字段";return;}
 last=h;Store(DateTime.Now,sample,false);state.Text=time+"    3 Pro   ·   蓝牙广播";
 }catch(FormatException){state.Text="广播校验失败，请确认 3 Pro 的 BindKey";}catch(Exception ex){Log(ex);state.Text="读取失败 "+ex.HResult.ToString("X");}
 }
}
