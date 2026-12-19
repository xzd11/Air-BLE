using System;
using System.Linq;
using System.IO;
using System.Collections.Generic;
using System.Globalization;
using System.Windows.Forms;
partial class Air{
 DateTime[] times=new DateTime[4];
 static bool Valid(int i,double x){return x>=(i==0?-50:0)&&x<=(i==0?80:i==2?100000:100);}
 static bool Line(string l,out DateTime t,out double?[] r){
 t=DateTime.MinValue;r=new double?[4];var a=l.Trim(' ','[',']','"').Split(',');
 if(a.Length<3||a.Length>5)return false;
 long n;DateTimeOffset z;
 if(long.TryParse(a[0],out n)){
 if(n>1000000000000L)n/=1000;if(n<1262304000||n>4102444800)return false;
 t=new DateTime(1970,1,1,0,0,0,DateTimeKind.Utc).AddSeconds(n).ToLocalTime();
 }else if(DateTimeOffset.TryParse(a[0],inv,DateTimeStyles.None,out z))t=z.LocalDateTime;else return false;
 if(t.Year<2010||t>DateTime.Now.AddMinutes(5))return false;
 for(int i=0;i<a.Length-1;i++){double x;if(double.TryParse(a[i+1],NumberStyles.Float,inv,out x)&&Valid(i,x))r[i]=x;}
 return r.Any(x=>x.HasValue);}
 int ParseRecords(string raw){
 int added=0;string data=raw.Trim();
 if(data.StartsWith("{")||data.StartsWith("["))
 try{object obj=new System.Web.Script.Serialization.JavaScriptSerializer().DeserializeObject(data);return ParseJson(obj);}catch(ArgumentException){}
 foreach(string l in data.Split(';','\n','\r')){DateTime t;double?[] r;if(Line(l,out t,out r)&&Store(t,r,true))added++;}return added;}
 int ParseJson(object obj){
 var d=obj as Dictionary<string,object>;if(d!=null){
 foreach(var k in new[]{"records","data","list"})if(d.ContainsKey(k))return ParseJson(d[k]);
 Func<string[],string> val=keys=>{foreach(string k in keys)if(d.ContainsKey(k))return Convert.ToString(d[k],inv);return "";};
 obj=new object[]{val(new[]{"timestamp","time","ts"}),val(new[]{"temperature","temp"}),val(new[]{"humidity","rh"}),val(new[]{"co2","CO2"}),val(new[]{"battery"})};}
 var arr=obj as object[];if(arr==null||arr.Length==0)return 0;
 if(arr[0] is object[]||arr[0] is Dictionary<string,object>)return arr.Sum(x=>ParseJson(x));
 DateTime t;double?[] r;
 return Line(string.Join(",",arr.Select(x=>Convert.ToString(x,inv))),out t,out r)&&Store(t,r,true)?1:0;}
 void DisplayReading(DateTime t,double?[] r,bool historic){
 for(int i=0;i<4;i++)if(r[i].HasValue&&t>=times[i]){
 double x=r[i].Value;times[i]=t;v[i]=x;nums[i].Text=x.ToString("0.#");
 age[i].Text=(historic?"":"更新  ")+t.ToString(historic?"MM/dd HH:mm":"HH:mm:ss");
 if(!historic&&i==2&&x>=1200&&(DateTime.Now-alert).TotalMinutes>15){alert=DateTime.Now;tray.ShowBalloonTip(5000,"通风提醒","CO₂ "+x+" ppm",ToolTipIcon.Info);}}
 ShowData();}
 bool Store(DateTime t,double?[] r,bool hist){
 double?[] old;if(rows.TryGetValue(t,out old)){
 for(int i=0;i<4;i++)if(old[i].HasValue)r[i]=null;if(!r.Any(x=>x.HasValue))return false;}
 string dest=hist?historyFile:file;
 string line=t.ToString("o")+","+string.Join(",",r.Select(x=>x.HasValue?x.Value.ToString(inv):""))+Environment.NewLine;
 try{File.AppendAllText(dest,(!File.Exists(dest)?"time,tempC,humidity,co2ppm,battery"+Environment.NewLine:"")+line);}
 catch(IOException){state.Text="记录文件被占用";if(hist)throw;}
 if(old==null)rows[t]=r;else for(int i=0;i<4;i++)if(r[i].HasValue)old[i]=r[i];
 DisplayReading(t,r,hist);
 if(!hist&&metric.SelectedIndex>=0&&r[metric.SelectedIndex].HasValue)PlotHours();return true;} void RenderRows(){PlotHours();} void LoadArchive(){
 System.Threading.Tasks.Task.Run(()=>{
 var data=new SortedDictionary<DateTime,double?[]>();
 foreach(var path in new[]{"readings.csv","readings-v2.csv","readings-v3.csv","readings-v34.csv",file,historyFile}){
 try{var abs=Path.Combine(Application.StartupPath,path);if(!File.Exists(abs))continue;
 using(var input=new StreamReader(new FileStream(abs,FileMode.Open,FileAccess.Read,FileShare.ReadWrite))){
 string l;while((l=input.ReadLine())!=null){DateTime t;double?[] r;if(Line(l,out t,out r)){
 if(!data.ContainsKey(t))data[t]=r;else for(int i=0;i<4;i++)if(r[i].HasValue)data[t][i]=r[i];}}}
 }catch(Exception e){Log(e);}}
 Ui(()=>{foreach(var p in data)if(!rows.ContainsKey(p.Key))rows.Add(p.Key,p.Value);
 for(int i=0;i<4;i++){var p=data.LastOrDefault(x=>x.Value[i].HasValue);if(p.Value!=null&&times[i]==DateTime.MinValue){var r=new double?[4];r[i]=p.Value[i];DisplayReading(p.Key,r,true);}}
 RenderRows();});});}
 public static string Normalize(string h,ulong addr){
 if(h.Length<14)return "";int f=Convert.ToInt32(h.Substring(4,2),16);
 if((f&16)==0)h=h.Insert(14,BitConverter.ToString(BitConverter.GetBytes(addr),0,6).Replace("-",""));return h;}
}
