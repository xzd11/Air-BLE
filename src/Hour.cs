using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Globalization;
using System.Windows.Forms;
using System.Windows.Forms.DataVisualization.Charting;
class Hour{
 public uint id;public DateTimeOffset time;public double?[] lo,hi;
 public static IEnumerable<Hour> Decode(string raw){
 if(string.IsNullOrEmpty(raw)||raw.Length%36!=0||!System.Text.RegularExpressions.Regex.IsMatch(raw,"^[0-9A-Fa-f]+$"))yield break;
 byte[] b=new byte[raw.Length/2];for(int j=0;j<b.Length;j++)b[j]=Convert.ToByte(raw.Substring(j*2,2),16);
 for(int i=0;i<b.Length;i+=18){
 var t=new DateTimeOffset(1970,1,1,0,0,0,TimeSpan.Zero).AddSeconds(BitConverter.ToUInt32(b,i+4)).ToOffset(TimeSpan.FromHours(8));
 if(t.Year<2018||t>DateTimeOffset.UtcNow.AddHours(1))continue;
 var a=new Hour{id=BitConverter.ToUInt32(b,i),time=t};
 a.hi=new double?[]{BitConverter.ToInt16(b,i+8)/10.0,b[i+10],BitConverter.ToUInt16(b,i+11)};
 a.lo=new double?[]{BitConverter.ToInt16(b,i+13)/10.0,b[i+15],BitConverter.ToUInt16(b,i+16)};
 if(a.lo[0]<-50||a.hi[0]>80||a.hi[1]>100||a.lo[0]>a.hi[0]||a.lo[1]>a.hi[1])continue;
 if(a.lo[2]<=0||a.hi[2]>10000||a.lo[2]>a.hi[2])a.lo[2]=a.hi[2]=null;
 yield return a;}}
 public static string Payload(byte[] b){
 if(b.Length<13||b[4]!=7||b[5]!=9||b[6]!=1||b[7]!=0||b[8]!=1||((BitConverter.ToUInt16(b,11)&4095)!=b.Length-13))return "";
 return System.Text.Encoding.ASCII.GetString(b,13,b.Length-13);}
 public string Csv(){return time.ToString("o")+","+id+","+string.Join(",",Enumerable.Range(0,3).SelectMany(i=>new[]{lo[i],hi[i]}).Select(x=>x.HasValue?x.Value.ToString(CultureInfo.InvariantCulture):""));}
 public static void Export(IEnumerable<Hour> data,string path){
 var lines=data.Select(x=>x.Csv()).ToArray();if(lines.Length==0)return;
 string tmp=path+"."+Guid.NewGuid().ToString("N")+".tmp";
 try{File.WriteAllLines(tmp,new[]{"time,index,temp_min_C,temp_max_C,humidity_min_pct,humidity_max_pct,co2_min_ppm,co2_max_ppm"}.Concat(lines));
 if(File.Exists(path))File.Replace(tmp,path,null);else File.Move(tmp,path);}finally{if(File.Exists(tmp))File.Delete(tmp);}}
 public static SortedDictionary<DateTimeOffset,Hour> ReadAll(string path){
 var data=new SortedDictionary<DateTimeOffset,Hour>();if(!File.Exists(path))return data;
 using(var f=new StreamReader(new FileStream(path,FileMode.Open,FileAccess.Read,FileShare.ReadWrite))){
 string line;while((line=f.ReadLine())!=null){try{foreach(var a in Decode(Payload(Convert.FromBase64String(line))))data[a.time]=a;}catch(FormatException){}}}return data;}
}
partial class Air{
 SortedDictionary<DateTimeOffset,Hour> hours=new SortedDictionary<DateTimeOffset,Hour>();
 ComboBox windowBox=new AirSelect();ComboBox metric=new AirSelect(),span=new AirSelect();Trend hourly=new Trend();
 string exportPath=Path.Combine(Application.StartupPath,"Air-hourly.csv");
 void HourUI(){
 metric.Items.AddRange(new object[]{"温度","湿度","CO₂","电量"});
 windowBox.DropDownStyle=ComboBoxStyle.DropDownList;
 windowBox.Items.AddRange(new object[]{"近 15 分钟","近 1 小时","近 6 小时","近 24 小时","近 7 天","近 30 天","全部记录"});
 windowBox.SetBounds(568,279,139,32); Controls.AddRange(new Control[]{hourly,windowBox});
 hourly.SetBounds(24,320,683,269);
 windowBox.SelectedIndex=1;metric.SelectedIndex=0;
 windowBox.SelectedIndexChanged+=(s,e)=>PlotHours();
 metric.SelectedIndexChanged+=(s,e)=>{PlotHours();Invalidate();};
 Shown+=(s,e)=>{try{var restored=Hour.ReadAll(Path.Combine(Application.StartupPath,"Air42-history.dat"));foreach(var p in restored)hours[p.Key]=p.Value;PlotHours();if(hours.Count>0)syncInfo.Text="已恢复 "+hours.Count+" 条设备历史    ·    "+hours.First().Key.ToString("yyyy/MM/dd HH:mm")+" 至 "+hours.Last().Key.ToString("MM/dd HH:mm");}catch(Exception ex){Log(ex);syncInfo.Text="设备历史读取失败";}};
 }
 void PlotHours(){
 int i=metric.SelectedIndex,j=windowBox.SelectedIndex;
 if(i<0||j<0||prefs!=null&&prefs.Visible)return;
 chart.Visible=false;hourly.Visible=windowBox.Visible=true;
 heading.Text=metric.Items[i]+" 趋势";
 int m=new[]{15,60,360,1440,10080,43200,0}[j];
 var since=m==0?DateTime.MinValue:DateTime.Now.AddMinutes(-m);
 var liveRows=rows.Reverse().TakeWhile(p=>p.Key>=since).Where(p=>p.Value[i].HasValue).Reverse();
 if(i==3||j<3){
 var points=liveRows.Select(p=>new Hour{time=new DateTimeOffset(p.Key),hi=p.Value,lo=p.Value}).ToArray();
 hourly.SetData(points,i,m==0?-5256000:-m);
 amount.Text=points.Length==0?"该时段暂无读数":points.Length+" 条读数    "+points.Last().time.ToString("MM/dd HH:mm");
 return;}
 var map=new SortedDictionary<DateTimeOffset,Hour>();
 foreach(var h in hours.Values)if(h.time.LocalDateTime>=since&&h.hi[i].HasValue)map[h.time]=h;
 foreach(var p in liveRows){
 var key=new DateTimeOffset(p.Key.Date.AddHours(p.Key.Hour));
 Hour h;
 if(!map.TryGetValue(key,out h))map[key]=h=new Hour{time=key,lo=new double?[4],hi=new double?[4]};
 else if(hours.ContainsKey(key)&&Object.ReferenceEquals(h,hours[key]))continue;
 double v=p.Value[i].Value;
 h.lo[i]=Math.Min(h.lo[i]??v,v);h.hi[i]=Math.Max(h.hi[i]??v,v);}
 hourly.SetData(map.Values,i,new[]{1,7,30,0}[j-3]);
 amount.Text=map.Count==0?"该时段暂无记录":map.Count+" 小时    "+map.First().Key.ToString("MM/dd")+" – "+map.Last().Key.ToString("MM/dd");
 }
}
