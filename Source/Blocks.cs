using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Globalization;
namespace DirectCad {
public static class Blocks {
 record Matrix(double A,double B,double C,double D,double X,double Y){
  public Pt Map(Pt p)=>new(A*p.X+B*p.Y+X,C*p.X+D*p.Y+Y);
  public Matrix Compose(Matrix n)=>new(A*n.A+B*n.C,A*n.B+B*n.D,C*n.A+D*n.C,C*n.B+D*n.D,A*n.X+B*n.Y+X,C*n.X+D*n.Y+Y);
  public double Size=>Math.Sqrt(Math.Abs(A*D-B*C));
  public bool Similar=>Math.Abs(A*A+C*C-B*B-D*D)<1e-8*Size*Size&&Math.Abs(A*B+C*D)<1e-8*Size*Size;
 }
 class Def{public Pt Base=new(0,0);public List<string[]> Rows=new();}
 static string S(double n)=>n.ToString("G16",CultureInfo.InvariantCulture);
 static string XY(Pt p)=>S(p.X)+","+S(p.Y);
 public static string[] Expand(string[] rows){
 var defs=new Dictionary<string,Def>(StringComparer.OrdinalIgnoreCase);var model=new Def();Def cur=null;
 var output=new List<string>{rows[0]};int inserts=0,paths=0,ignored=0,visits=0;
 foreach(var line in rows.Skip(1)){
 var x=line.Split('|');if(x[0]=="DEF"){cur=new Def{Base=x[5]==""?new Pt(0,0):Pt.Parse(x[5])};defs[x[3]]=cur;}
 else if(x[0]=="MODEL")cur=model;
 else if(cur!=null&&x[0]!="END"&&line!="")cur.Rows.Add(x);
 }
 if(cur!=model)throw new Exception("Incomplete DWG model stream.");
 void Walk(Def def,Matrix parent,string inherited,int depth){
 if(depth>48||++visits>500000)throw new Exception("Block hierarchy too large or cyclic.");
 for(int i=0;i<def.Rows.Count;i++){
 var x=def.Rows[i];string k=x[0];if(k=="V")continue;
 if(x.Length<21)throw new Exception("Incomplete entity record.");
 double N(int j,double fallback=0)=>x.Length<=j||x[j]==""?fallback:Pt.Num(x[j]);
 string layer=x[1]=="0"?inherited:x[1];
 var mat=parent;
 if(k!="LINE"&&k!="DIMENSION"&&k!="MTEXT"){
 double normal=N(21,1);if(Math.Abs(Math.Abs(normal)-1)>1e-7){ignored++;continue;}
 if(normal<0)mat=parent.Compose(new Matrix(-1,0,0,1,0,0));
 }
 if(output.Count>600000)throw new Exception("Drawing is too large. Select a smaller DWG.");
 if(k=="INSERT"){
 if(!defs.TryGetValue(x[3],out var child)){ignored++;continue;}
 var pt=Pt.Parse(x[5]);var b=child.Base;
 double co=Math.Cos(N(12)),si=Math.Sin(N(12)),sx=N(10,1),sy=N(4,1);
 int cols=Math.Max(1,(int)N(13)),nr=Math.Max(1,(int)N(14));
 for(int v=0;v<nr;v++)for(int u=0;u<cols;u++){
 double dx=u*N(15)-sx*b.X,dy=v*N(16)-sy*b.Y;
 var m=mat.Compose(new Matrix(sx*co,-sy*si,sx*si,sy*co,pt.X+co*dx-si*dy,pt.Y+si*dx+co*dy));
 inserts++;Walk(child,m,layer,depth+1);
 }
 continue;
 }
 if(k=="LWPOLYLINE"||k=="POLYLINE"){
 var pts=new List<(Pt p,double b)>();
 while(i+1<def.Rows.Count&&def.Rows[i+1][0]=="V"){
 var t=def.Rows[++i];var p=mat.Map(Pt.Parse(t[1]));var bulge=Pt.Num(t[2])*Math.Sign(mat.A*mat.D-mat.B*mat.C);
 if(pts.Count>0&&pts.Last().p.D(p)<1e-9)pts.RemoveAt(pts.Count-1);
 if(pts.Count>=2&&pts.Last().b==0&&pts[pts.Count-2].b==0){
 var a=pts[pts.Count-2].p;var b=pts.Last().p;
 if(Math.Abs((b.X-a.X)*(p.Y-b.Y)-(b.Y-a.Y)*(p.X-b.X))<1e-9*a.D(b)*b.D(p)&&(b.X-a.X)*(p.X-b.X)+(b.Y-a.Y)*(p.Y-b.Y)>0)pts.RemoveAt(pts.Count-1);}
 pts.Add((p,bulge));
 }
 if(((int)N(13)&1)!=0||pts.Count<2)continue;
 if((k=="POLYLINE"&&((int)N(13)&126)!=0)||(!mat.Similar&&pts.Any(t=>t.b!=0))){ignored++;continue;}
 paths++;for(int j=1;j<pts.Count;j++)output.Add("LINE|"+layer+"||P"+paths+"|"+S(pts[j-1].b)+"|"+XY(pts[j-1].p)+"|"+XY(pts[j].p)+"||||");
 continue;
 }
 var trow=new string[11];trow[0]=k=="ATTRIB"?"TEXT":k;trow[1]=layer;trow[2]=x[2];
 if(x[5]=="")continue;
 int at=(k=="TEXT"||k=="ATTRIB")&&x[6]!=""&&(N(18)!=0||N(k=="TEXT"?19:20)!=0)&&N(18)!=3&&N(18)!=5?6:5;
 trow[5]=XY(mat.Map(Pt.Parse(x[at])));
 if(k=="LINE")trow[6]=XY(mat.Map(Pt.Parse(x[6])));
 if(k=="CIRCLE")trow[9]=S(N(9)*mat.Size);
 if(k=="DIMENSION"){
 if(x[7]==""||x[8]==""||x[4]=="")continue;
 var p=Pt.Parse(x[7]);var q=Pt.Parse(x[8]);var a=mat.Map(p);var b=mat.Map(q);
 trow[7]=XY(a);trow[8]=XY(b);
 if(mat.Similar)trow[4]=S(N(4)*mat.Size);
 else if(Math.Abs(mat.C)<1e-8&&Math.Abs(Math.Abs(p.Y-q.Y)-N(4))<.000001)trow[4]=S(Math.Abs(a.Y-b.Y));
 else {ignored++;continue;}
 }
 output.Add(string.Join("|",trow));
 }
 }
 Walk(model,new Matrix(1,0,0,1,0,0),"0",0);
 output.Add($"INFO|{inserts}|{paths}|{ignored}");return output.ToArray();
 }
}
}

