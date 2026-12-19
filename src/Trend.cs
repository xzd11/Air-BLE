using System;
using System.Linq;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using System.Collections.Generic;
sealed class Trend:Control{
 Hour[] samples=new Hour[0]; int metric,range,hover=-1;bool low;bool live{get{return range<0;}} public int SizeOfData{get{return samples.Length;}}
 const int LeftPad=57,TopPad=76;
 int EndX{get{return Width-34;}} int EndY{get{return Height-35;}}
 Color grey=Color.FromArgb(108,124,138),dark=Color.FromArgb(37,51,63);
 bool night;Color[] shades;public void Theme(bool n,Color bg,Color fg,Color muted,Color[] colors){night=n;BackColor=bg;dark=fg;grey=muted;shades=colors;Invalidate();} Color Accent{get{if(night)return shades[metric];return new[]{Color.FromArgb(250,126,53),Color.FromArgb(44,151,244),Color.FromArgb(0,175,144),Color.FromArgb(130,100,214)}[metric];}}
 string Unit{get{return new[]{"°C","%"," ppm","%"}[metric];}}
 string Val(double? v){return v.HasValue?v.Value.ToString(metric==0?"0.0":"0")+Unit:"—";}
 double? Value(int k){return low?samples[k].lo[metric]:samples[k].hi[metric];}
 public Trend(){DoubleBuffered=true;BackColor=Color.White;Font=new Font("Microsoft YaHei UI",10);AccessibleName="逐小时环境记录";TabStop=true;}
 public void SetData(IEnumerable<Hour> points,int index,int days){var held=live&&days<0&&index==metric&&hover>=0?samples[hover].time:DateTimeOffset.MinValue;samples=points.ToArray();metric=index;range=days;hover=held==DateTimeOffset.MinValue?-1:Array.FindIndex(samples,p=>p.time==held);Invalidate();}
 float X(int i){return samples.Length<2?(LeftPad+EndX)/2f:LeftPad+(float)((samples[i].time-samples[0].time).TotalMinutes/(samples.Last().time-samples[0].time).TotalMinutes)*(EndX-LeftPad);}
 void Pick(int x){if(samples.Length==0)return;int i=0,j=samples.Length-1;while(i<j){int m=(i+j)/2;if(X(m)<x)i=m+1;else j=m;}if(i>0&&Math.Abs(x-X(i-1))<Math.Abs(x-X(i)))i--;if(i!=hover){hover=i;Invalidate();}}
 protected override void OnMouseMove(MouseEventArgs e){base.OnMouseMove(e);Cursor=!live&&e.Y<50&&e.X>=Width-146?Cursors.Hand:Cursors.Cross;
 if(e.Y>=TopPad-5&&e.Y<=EndY+6)Pick(e.X);else if(hover!=-1){hover=-1;Invalidate();}}
 protected override void OnMouseDown(MouseEventArgs e){base.OnMouseDown(e);Focus();if(!live&&e.Y<50&&e.X>=Width-146){low=e.X>Width-81;Invalidate();}else Pick(e.X);}
 protected override void OnMouseLeave(EventArgs e){base.OnMouseLeave(e);hover=-1;Invalidate();}
 protected override bool IsInputKey(Keys k){return k==Keys.Left||k==Keys.Right||base.IsInputKey(k);}
 protected override void OnKeyDown(KeyEventArgs e){base.OnKeyDown(e);if(samples.Length==0)return;hover=Math.Max(0,Math.Min(samples.Length-1,(hover<0?samples.Length-1:hover)+(e.KeyCode==Keys.Left?-1:1)));Invalidate();}
 void TextAt(Graphics g,string text,int x,int y,int width,Color c,TextFormatFlags align){TextRenderer.DrawText(g,text,Font,new Rectangle(x,y,width,22),c,align|TextFormatFlags.VerticalCenter|TextFormatFlags.NoPadding|TextFormatFlags.SingleLine);}
 static void Pill(Graphics g,int x,int y,int w,int h,Color color){using(var b=new SolidBrush(color))using(var p=new GraphicsPath()){p.AddArc(x,y,h,h,90,180);p.AddArc(x+w-h,y,h,h,-90,180);p.CloseFigure();g.FillPath(b,p);}}
 static GraphicsPath Curve(List<PointF> p){
 var path=new GraphicsPath();for(int i=1;i<p.Count;i++){
 var a=p[i-1];var b=p[i];float w=(b.X-a.X)/3f;
 float d=b.Y-a.Y,prev=i==1?d:a.Y-p[i-2].Y,next=i==p.Count-1?d:p[i+1].Y-b.Y;
 float dx=b.X-a.X; if(i>1)prev*=dx/Math.Max(.001f,a.X-p[i-2].X);if(i+1<p.Count)next*=dx/Math.Max(.001f,p[i+1].X-b.X);float m=d*prev<=0?0:2*d*prev/(d+prev);float n=d*next<=0?0:2*d*next/(d+next);
 path.AddBezier(a.X,a.Y,a.X+w,a.Y+m/3,b.X-w,b.Y-n/3,b.X,b.Y);}
 return path;}
 void Stroke(Graphics g,List<PointF> points){
 if(points.Count==0)return;
 using(var pen=new Pen(Accent,points.Count>500?1.4f:2.8f)){
 pen.LineJoin=LineJoin.Round;pen.StartCap=pen.EndCap=LineCap.Round;
 if(points.Count==1){g.DrawEllipse(pen,points[0].X-1,points[0].Y-1,2,2);return;}
 using(var path=Curve(points))using(var area=(GraphicsPath)path.Clone())using(var fill=new LinearGradientBrush(new Rectangle(0,TopPad,1,EndY-TopPad+1),Color.FromArgb(92,Accent),Color.FromArgb(0,Accent),90f)){
 area.AddLine(points.Last(),new PointF(points.Last().X,EndY));area.AddLine(points.Last().X,EndY,points[0].X,EndY);area.CloseFigure();g.FillPath(fill,area);if(points.Count<500)using(var glow=new Pen(Color.FromArgb(16,Accent),6)){glow.LineJoin=LineJoin.Round;g.DrawPath(glow,path);}g.DrawPath(pen,path);}
 }}
 protected override void OnPaint(PaintEventArgs e){
 base.OnPaint(e);var g=e.Graphics;g.SmoothingMode=SmoothingMode.AntiAlias;
 var center=TextFormatFlags.HorizontalCenter;
 if(!live){Pill(g,Width-146,17,130,30,night?Color.FromArgb(37,53,70):Color.FromArgb(242,245,247));Pill(g,Width-144+(low?63:0),19,63,26,Accent);
 TextAt(g,"最高",Width-144,21,63,low?grey:night?BackColor:Color.White,center);TextAt(g,"最低",Width-81,21,63,low?(night?BackColor:Color.White):grey,center);
 } var valid=samples.Where(h=>h.hi[metric].HasValue&&h.lo[metric].HasValue).ToArray();
 if(valid.Length==0){TextAt(g,"该时段暂无有效记录",0,Height/2,Width,grey,center);return;}
 double min=valid.Min(h=>h.lo[metric].Value),max=valid.Max(h=>h.hi[metric].Value);
 bool picking=hover>=0;
 int selected=picking?hover:samples.Length-1;
 string time=samples[selected].time.ToString(live&&range>=-1440?"HH:mm:ss":"MM/dd HH:mm");
 string[] labels={picking?"选中读数":live?"最新读数":low?"末小时最低":"末小时最高","时段最高","时段最低"};
 string[] data={Val(Value(selected)),Val(max),Val(min)};
 if(!live&&picking){labels[1]="该小时最高";labels[2]="该小时最低";data[1]=Val(samples[selected].hi[metric]);data[2]=Val(samples[selected].lo[metric]);}
 using(var f=new Font("Segoe UI Semibold",14,FontStyle.Regular))
 using(var separator=new Pen(night?Color.FromArgb(48,65,83):Color.FromArgb(233,237,240))){
 for(int j=0;j<3;j++){
 int x=22+j*Math.Min(210,(Width-300)/3);
 TextAt(g,labels[j],x,5,140,grey,TextFormatFlags.Left);
 TextRenderer.DrawText(g,data[j],f,new Rectangle(x-1,23,143,33),j==0?night?Accent:Color.FromArgb(Accent.R*4/5,Accent.G*4/5,Accent.B*4/5):dark,TextFormatFlags.Left|TextFormatFlags.NoPadding|TextFormatFlags.VerticalCenter);
 if(j>0)g.DrawLine(separator,x-12,16,x-12,46);}
 g.DrawLine(separator,21,60,Width-22,60);}
 if(live){Pill(g,Width-158,17,136,28,Color.FromArgb(20,Accent));TextAt(g,(picking?"选中  ":"更新  ")+time,Width-158,20,136,dark,center);}
 else TextAt(g,time,Width-269,20,112,grey,center); double step=new[]{0.1,0.2,0.5,1,2,2.5,5,10,20,25,50,100,200,250,500,1000,2000,5000,10000,25000,50000}.First(x=>x>=(max-min)/4&&x>=(metric==0?.1:1));
 double bottom=Math.Floor(Math.Round(min/step,5))*step,top=Math.Ceiling(Math.Round(max/step,5))*step;if(live&&metric==0){bottom-=step;top+=step;}if(top==bottom){top+=step;bottom-=step;}
 Func<double,float> Y=v=>EndY-3-(float)((v-bottom)/(top-bottom))*(EndY-TopPad-6);
 using(var grid=new Pen(night?Color.FromArgb(49,66,84):Color.FromArgb(228,234,239))){grid.DashPattern=new float[]{3,5};
 for(double v=bottom;v<=top+.00001;v+=step){float y=Y(v);g.DrawLine(grid,LeftPad,y,EndX,y);TextAt(g,v.ToString("0.#"),1,(int)y-11,44,grey,TextFormatFlags.Right);}}
 if(live){double seconds=(samples.Last().time-samples[0].time).TotalSeconds;int nt=seconds==0?1:5;for(int j=0;j<nt;j++){double q=nt==1?.5:j/4.0;TextAt(g,samples[0].time.AddSeconds(seconds*q).ToString(seconds<300?"HH:mm:ss":seconds>86400?"MM/dd HH:mm":"HH:mm"),LeftPad+(int)((EndX-LeftPad)*q)-45,EndY+3,90,grey,center);}}else{ int ticks=Math.Min(6,samples.Length);for(int j=0;j<ticks;j++){int i=(int)Math.Round((samples.Length-1)*j/(double)Math.Max(1,ticks-1));TextAt(g,samples[i].time.ToString(range==1||samples.Length<=24?"HH:mm":"MM/dd"),(int)X(i)-25,EndY+3,50,grey,center);}
 }var line=new List<PointF>();
 for(int i=0;i<samples.Length;i++){var v=Value(i);if(!v.HasValue||i>0&&(samples[i].time-samples[i-1].time).TotalMinutes>(live?(metric==3 && range < -1440?360:15):61)){Stroke(g,line);line.Clear();}if(v.HasValue)line.Add(new PointF(X(i),Y(v.Value)));}
 Stroke(g,line);
 int k=hover<0?samples.Length-1:hover;float x0=X(k);
 using(var pen=new Pen(Accent,2)){
 if(hover>=0){using(var marker=new Pen(Color.FromArgb(150,Accent),1))g.DrawLine(marker,x0,TopPad,x0,EndY);}
 if(Value(k).HasValue){float y=Y(Value(k).Value);using(var halo=new SolidBrush(Color.FromArgb(36,Accent)))g.FillEllipse(halo,x0-10,y-10,20,20);g.FillEllipse(Brushes.White,x0-4,y-4,8,8);g.DrawEllipse(pen,x0-4,y-4,8,8);}}
 }
}
