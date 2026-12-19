using System;
using System.Linq;
using System.Collections.Concurrent;
using System.Security.Cryptography;
using System.Threading;
using Windows.Devices.Bluetooth;
using Windows.Devices.Bluetooth.GenericAttributeProfile;
using B=Windows.Security.Cryptography.CryptographicBuffer;
static class Bridge{
 public static T WaitValue<T>(this Windows.Foundation.IAsyncOperation<T> a){
 var info=(Windows.Foundation.IAsyncInfo)a;
 for(int i=0;i<1250 && info.Status==Windows.Foundation.AsyncStatus.Started;i++)Thread.Sleep(8);
 if(info.Status==Windows.Foundation.AsyncStatus.Started){info.Cancel();throw new TimeoutException();}return a.GetResults();}
}
partial class Ultra {
 const int Ctrl=16,Auth=25,Tx=26,Rx=27;
 GattCharacteristic[] ch=new GattCharacteristic[32];
 BlockingCollection<byte[]>[] q=new BlockingCollection<byte[]>[32];
 public volatile bool stop;
 public Action<int,double,double> update;
 public Action<string> status;
 static byte[] Cut(byte[] b,int i,int n){return b.Skip(i).Take(n).ToArray();}
 static byte[] Join(params byte[][] parts){return parts.SelectMany(x=>x).ToArray();}
 static byte[] H(byte[] k,byte[] b){using(var m=new HMACSHA256(k))return m.ComputeHash(b);}
 static void Check(bool ok){if(!ok)throw new FormatException();}
 static Guid Id(int i){return new Guid(i,0,4096,128,0,0,128,95,155,52,251);}
 void Subscribe(int i){
 q[i]=new BlockingCollection<byte[]>(256);
 ch[i].ValueChanged+=(s,e)=>{byte[] b;B.CopyToByteArray(e.CharacteristicValue,out b);q[i].TryAdd(b);};
 Check(ch[i].WriteClientCharacteristicConfigurationDescriptorAsync(GattClientCharacteristicConfigurationDescriptorValue.Notify).WaitValue()==GattCommunicationStatus.Success);}
 void Write(int i,params byte[] b){
 if(stop)throw new OperationCanceledException();
 Check(ch[i].WriteValueAsync(B.CreateFromByteArray(b),GattWriteOption.WriteWithoutResponse).WaitValue()==GattCommunicationStatus.Success);}
 byte[] Take(int i){byte[] b;for(int j=0;j<60&&!stop;j++)if(q[i].TryTake(out b,100))return b;throw new TimeoutException();}
 void Expect(int i,byte flag){for(int j=0;j<6;j++){var ack=Take(i);if(ack.Length>=4&&ack[0]==0&&ack[1]==0&&ack[2]==1&&ack[3]==flag)return;}throw new FormatException();}
  public static byte[][] Parts(byte[] payload,int size){
 int count=(payload.Length+size-1)/size;Check(count>0&&count<=256);
 byte[][] frames=new byte[count][];
 for(int k=0;k<count;k++)frames[k]=Join(BitConverter.GetBytes((ushort)(k+1)),Cut(payload,k*size,size));
 return frames;}
 void Send(int i,byte type,byte[] b){
 var frames=Parts(b,sensor&&history&&i==Tx?18:b.Length);
 if(history&&i==Tx)Mark("等待设备接收请求");
 Write(i,0,0,0,type,(byte)frames.Length,(byte)(frames.Length>>8));Expect(i,1);
 if(history&&i==Tx)Mark("发送历史请求 · "+frames.Length+" 帧");
 foreach(var part in frames)Write(i,part);
 Expect(i,0);}
 byte[] Receive(int i){
 var b=Take(i);Check(b.Length>=4);
 if(b[2]==2){Write(i,0,0,3,0);return b.Skip(4).ToArray();}
 Check(b[2]==0&&b.Length>=6);int n=BitConverter.ToUInt16(b,4);Check(n>0&&n<=256);
 Write(i,0,0,1,1);byte[] r=new byte[0];for(int j=1;j<=n;j++){b=Take(i);Check(BitConverter.ToUInt16(b,0)==j);r=Join(r,b.Skip(2).ToArray());}Write(i,0,0,1,0);return r;}
 byte[] keys;
 void Login(byte[] token){
 byte[] a;while(q[Auth].TryTake(out a)){} Write(Ctrl,164);a=Take(Auth);for(int k=0;k<4&&a.Length>=3&&a[2]!=4;k++)a=Take(Auth);Check(a.Length>=3);a[2]++;Write(Auth,a);
 for(int i=0;i<4;i++){a=Take(Auth);if(a.Length>=20)break;}Check(a.Length>=20);
 Write(Auth,Join(new byte[]{0,0,5,1},Enumerable.Repeat((byte)242,a.Length-4).ToArray()));
 Thread.Sleep(600);while(q[Auth].TryTake(out a)){}
 Subscribe(Ctrl);Thread.Sleep(60);Write(Ctrl,36,0,0,0);
 byte[] app=new byte[16];using(var rng=RandomNumberGenerator.Create())rng.GetBytes(app);
 Send(Auth,11,app);var dev=Receive(Auth);var proof=Receive(Auth);Check(dev.Length==16&&proof.Length>=32);
 var salt=Join(app,dev);var prk=H(salt,token);var info=System.Text.Encoding.ASCII.GetBytes("mible-login-info");
 var first=H(prk,Join(info,new byte[]{1}));keys=Join(first,H(prk,Join(first,info,new byte[]{2})));
 var actual=H(Cut(keys,0,16),Join(dev,app));int diff=0;for(int i=0;i<32;i++)diff|=actual[i]^proof[i];if(diff!=0)throw new InvalidOperationException("认证失败，请核对 10U Token");
 Send(Auth,10,H(Cut(keys,16,16),salt));
 for(int i=0;i<60&&q[Ctrl].Count==0;i++){
 if(!q[Auth].TryTake(out a,100))continue;
 if(a.Length>=3&&(a[2]==13||a[2]==12)){Write(Auth,0,0,3,0);if(a[2]==12){Send(Auth,10,a.Skip(2).ToArray());break;}}}
 a=Take(Ctrl);Check(a.Length>0&&(a[0]==33||a[0]==17));}
 public static byte[] Ccm(byte[] key,byte[] nonce,byte[] input,bool encrypt){
 int n=input.Length-(encrypt?0:4);Check(n>0&&n<65536);
 using(var aes=Aes.Create()){aes.Mode=CipherMode.ECB;aes.Padding=PaddingMode.None;aes.Key=key;
 using(var enc=aes.CreateEncryptor()){
 Func<byte[],byte[]> E=x=>{var y=new byte[16];enc.TransformBlock(x,0,16,y,0);return y;};
 var ctr=Join(new byte[]{2},nonce,new byte[3]);var mask=E(ctr);var b=(byte[])ctr.Clone();b[0]=10;b[14]=(byte)(n>>8);b[15]=(byte)n;var mac=E(b);var output=new byte[n+(encrypt?4:0)];
 for(int p=0;p<n;p+=16){if(++ctr[15]==0)ctr[14]++;var stream=E(ctr);for(int j=0;j<16&&p+j<n;j++){output[p+j]=(byte)(input[p+j]^stream[j]);mac[j]^=encrypt?input[p+j]:output[p+j];}mac=E(mac);}
 int diff=0;for(int i=0;i<4;i++){byte t=(byte)(mac[i]^mask[i]);if(encrypt)output[n+i]=t;else diff|=t^input[n+i];}Check(diff==0);return output;}}}
 int prev,high;
 public void Parse(byte[] b){if(sensor){SensorFrame(b);return;}if(b.Length>=15&&b[4]==4&&b[6]==2&&b[7]>=1&&b[7]<=4&&b[8]==0&&b[9]==4){update(b[7]-1,b[14]/10.0,b[13]/10.0);return;}
 if(b.Length>=17&&b[1]==32&&(b[4]==3||b[4]==4)&&b[6]==2&&b[7]>=1&&b[7]<=4&&b[8]==0&&b[9]==0&&b[10]==0&&b[11]==4)
 update(b[7]-1,b[16]/10.0,b[15]/10.0);}
 void Listen(){
 var d=Receive(Rx);int lo=BitConverter.ToUInt16(d,0);if(prev-lo>32768)high+=65536;prev=lo;
 Parse(Ccm(Cut(keys,0,16),Join(Cut(keys,32,4),new byte[4],BitConverter.GetBytes(high+lo)),d.Skip(2).ToArray(),false));}
 public void Run(ulong address,byte[] token){
 status(sensor?"正在连接 3 Pro":"正在连接 10U");
 var found=BluetoothLEDevice.FromBluetoothAddressAsync(address,addressType).WaitValue();if(found==null){var list=Windows.Devices.Enumeration.DeviceInformation.FindAllAsync(BluetoothLEDevice.GetDeviceSelectorFromBluetoothAddress(address)).WaitValue();if(list.Count>0)found=BluetoothLEDevice.FromIdAsync(list[0].Id).WaitValue();}using(var dev=found){
 if(dev==null)throw new InvalidOperationException("无法打开蓝牙设备，请检查蓝牙权限或占用");var services=dev.GetGattServicesForUuidAsync(Id(0xfe95),BluetoothCacheMode.Uncached).WaitValue();if(services.Status!=GattCommunicationStatus.Success||services.Services.Count==0)throw new InvalidOperationException("设备 GATT 服务查询失败 · "+services.Status);
 using(var service=services.Services[0]){
 var chars=service.GetCharacteristicsAsync().WaitValue();if(chars.Status!=GattCommunicationStatus.Success)throw new InvalidOperationException("特征查询失败 "+chars.Status);
 foreach(var c in chars.Characteristics)for(int i=16;i<=28;i++)if(c.Uuid==Id(i))ch[i]=c;
 foreach(int i in new[]{Rx,Tx,28,Auth})if(ch[i]!=null && (ch[i].CharacteristicProperties&GattCharacteristicProperties.Notify)!=0)Subscribe(i);if(q[Rx]==null||q[Auth]==null||q[Tx]==null||ch[Ctrl]==null)throw new InvalidOperationException("未找到完整的米家数据通道");
 Thread.Sleep(sensor?300:850);status("正在认证");Login(token);status("已认证 · 读取中");
 if(sensor){ReadSensor();return;}int count=0;DateTime next=DateTime.UtcNow;
 while(!stop){
 if(dev.ConnectionStatus!=BluetoothConnectionStatus.Connected)throw new TimeoutException();
 for(int burst=0;burst<8&&q[Rx].Count>0;burst++)Listen();
 if(DateTime.UtcNow>=next){
 byte port=(byte)(1+count%4);var it=BitConverter.GetBytes(count);
 var data=Ccm(Cut(keys,16,16),Join(Cut(keys,36,4),new byte[4],it),new byte[]{12,32,(byte)(1+count%255),0,2,1,2,port,0,1,16,0},true);
 Send(Tx,0,Join(Cut(it,0,2),data));count++;next=DateTime.UtcNow.AddMilliseconds(count<4?125:375);}
 Thread.Sleep(8);}
 }}}
}
