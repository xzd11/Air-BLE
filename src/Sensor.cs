using System;
using System.Linq;
using System.Threading;
using Windows.Devices.Bluetooth;
partial class Ultra{
 public bool sensor,history,done;
 public BluetoothAddressType addressType=BluetoothAddressType.Public;
 public Action<int,double> measurement;
 public Action<string> record;
 int sequence,received;
 void Command(byte[] b){
 byte[] it=BitConverter.GetBytes(sequence++);
 b[2]=(byte)sequence;b[3]=(byte)(sequence>>8);
 var data=Ccm(Cut(keys,16,16),Join(Cut(keys,36,4),new byte[4],it),b,true);
 Send(Tx,0,Join(Cut(it,0,2),data));}
 public uint startIndex;
 public System.Collections.Generic.HashSet<DateTimeOffset> known;
 public static uint ResumeIndex(System.Collections.Generic.IEnumerable<Hour> list){
 uint next=0;bool first=true;
 foreach(var h in list){
 if(!first && h.id<next)next=h.id;
 if(!first && h.id>next)return next;
 first=false;next=unchecked(h.id+1);}
 return next;}
 public static byte[] HistoryRequest(uint index=0){
 byte[] req={16,32,0,0,5,9,1,1,1,0,4,80,0,0,0,0};
 BitConverter.GetBytes(index).CopyTo(req,12);return req;}
  public string stage="连接与认证";
 public bool acknowledged;
 public int reports;
 public void Trace(string t){
 if(!history)return;
 try{System.IO.File.AppendAllText(System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"Air41-sync.log"),DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss.fff")+"  "+t+Environment.NewLine);}catch(System.IO.IOException){}catch(UnauthorizedAccessException){}
 }
 void Mark(string text){stage=text;Trace(text);if(status!=null)status(text);}
 void HistoryLoop(){
 Trace("认证完成");
 Trace("start index="+startIndex);Command(HistoryRequest(startIndex));Mark("索引 "+startIndex+" · 请求已发送，等待设备应答");
 var watch=System.Diagnostics.Stopwatch.StartNew();long last=0,draw=-1;
 while(!stop&&!done){
 if(watch.Elapsed.TotalSeconds>600)throw new TimeoutException();
 if(q[Rx].Count!=0){int count=reports;bool ack=acknowledged;Listen();if(reports!=count||acknowledged!=ack)last=watch.ElapsedMilliseconds;continue;}
 long elapsed=(watch.ElapsedMilliseconds-last)/1000;
 if(elapsed>=25)throw new TimeoutException();
 if(draw!=elapsed){draw=elapsed;status(stage+"  ·  "+elapsed+" 秒");}
 Thread.Sleep(10);}
 Trace("结束 / 收到 "+reports+" 包 / 完成标志 "+done);}
 void ReadSensor(){
 if(history){HistoryLoop();return;}
 var clock=System.Diagnostics.Stopwatch.StartNew();
 long enough=-1;int attempts=0;
 while(!stop && clock.ElapsedMilliseconds<10000){
 long ms=clock.ElapsedMilliseconds;
 if((fields&3)==3 && enough<0)enough=ms+650;
 if(fields==15 || (enough>=0 && ms>=enough))return;
 if(q[Rx].Count>0){Listen();continue;}
 if((attempts==0 && enough<0) || (attempts==1 && ms>=4500 && enough<0)){
 Mark(attempts++==0?"正在请求实时数据":"等待读数，重试一次");
 Command(new byte[]{18,32,0,0,2,4,7,233,3,7,234,3,8,5,4,4,235,3});}
 Thread.Sleep(15);}
 if(!stop && received==0)throw new TimeoutException();}
 public int fields;
 public void SensorFrame(byte[] b){
  if(b.Length<5)return;
 if(history)Trace("op="+b[4]+" bytes="+b.Length+" tid="+BitConverter.ToUInt16(b,2)+(b[4]==7&&b.Length>=8?" service="+b[5]+" event="+BitConverter.ToUInt16(b,6):""));
  if(history&&b[4]==6&&b.Length>=7)Trace("reply "+BitConverter.ToString(b));
 if(b.Length<6)return;
 if(b[4]==6&&b.Length>=7&&BitConverter.ToUInt16(b,5)==0){acknowledged=true;Mark("设备已应答，等待历史数据");return;}
 if(b[4]==6&&b.Length>=7&&BitConverter.ToUInt16(b,5)!=0)throw new InvalidOperationException("设备拒绝同步 · "+BitConverter.ToUInt16(b,5));
 if(b[4]==7&&b.Length>=8&&b[5]==9){
 int eid=BitConverter.ToUInt16(b,6);if(eid==2){done=true;return;}
 if(eid!=1)return;
 reports++;stage="已接收 "+reports+" 个历史包";
 if(history){
 var rows=Hour.Decode(Hour.Payload(b)).ToArray();
 if(known!=null && rows.Length>0 && rows.All(h=>known.Contains(h.time))){
 if(reports==1 && rows.Last().id<startIndex && rows.First().id==0)
 throw new InvalidOperationException("设备从头返回，已停止重复下载。Shift 点击可全量读取");
 return;}
 if(known!=null)foreach(var h in rows)known.Add(h.time);
 System.IO.File.AppendAllText(System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"Air42-history.dat"),Convert.ToBase64String(b)+Environment.NewLine);
 if(reports==1)Trace("event header "+BitConverter.ToString(b,0,Math.Min(18,b.Length)));
 }
 int best=8;
 for(int offset=8;offset<=Math.Min(22,b.Length-2);offset++){
 int tl=BitConverter.ToUInt16(b,offset);
 if((tl&4095)==b.Length-offset-2&&(tl>>12)==10){best=offset+2;break;}}
 string text=System.Text.Encoding.UTF8.GetString(b,best,b.Length-best).TrimEnd((char)0);
 int first=text.IndexOfAny(new char[]{'[','{'});
 if(first>=0&&first<12)text=text.Substring(first);
 record(text);return;} if(b[4]!=3&&b[4]!=4)return;
 int pos=6;
 for(int j=0;j<b[5]&&pos+3<=b.Length;j++){
 int s=b[pos],id=BitConverter.ToUInt16(b,pos+1);pos+=3;
 if(b[4]==3){if(pos+2>b.Length||BitConverter.ToUInt16(b,pos)!=0)return;pos+=2;}
 if(pos+2>b.Length)return;int n=BitConverter.ToUInt16(b,pos)&4095;pos+=2;if(n==0||pos+n>b.Length)return;
 int i=s==7&&id==1001?0:s==7&&id==1002?1:s==8&&id==1029?2:s==4&&id==1003?3:-1;
 if(i>=0&&(n==1||n==2||n==4)){
 double x=n==4?BitConverter.ToSingle(b,pos):n==2?BitConverter.ToUInt16(b,pos):b[pos];
 if(x>=(i==0?-50:0)&&x<=(i==0?80:i==2?100000:100)){fields|=1<<i;measurement(i,x);received++;}}
 pos+=n;}
 }
}
