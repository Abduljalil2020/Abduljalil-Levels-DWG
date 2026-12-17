using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Globalization;
using System.Diagnostics;
using System.Text.RegularExpressions;
using System.Text;
namespace DirectCad {
public class Reader {
 public static string[] Read(string path){
 var dir=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),"Autodesk");
 string exe=Directory.GetDirectories(dir,"AutoCAD 20*").OrderByDescending(x=>x).Select(x=>Path.Combine(x,"accoreconsole.exe")).FirstOrDefault(File.Exists);
 if(exe==null)throw new Exception("AutoCAD Core Console not found.");
 var folder=Directory.CreateDirectory(Path.Combine(Path.GetTempPath(),"AJ-"+Guid.NewGuid().ToString("N"))).FullName;
 try{
 var src=Path.Combine(folder,"source.dwg");File.Copy(path,src);
 var script=Path.Combine(folder,"read.scr");
 File.WriteAllText(script,@"(defun dt-val (k e d / x) (if (setq x (assoc k e)) (cdr x) d))
(defun dt-num (n) (rtos n 2 12))
(defun dt-str (v) (cond ((null v) """") ((listp v) (strcat (dt-num (car v)) "","" (dt-num (cadr v)))) ((numberp v) (dt-num v)) (T (vl-string-translate ""|\n\r"" ""   "" v))))
(defun dt-row (kind e / s k)  (setq s kind)  (foreach k '(8 1 2 42 10 11 13 14 40 41 43 50 70 71 44 45 210 72 73 74)  (setq s (strcat s ""|"" (dt-str (cdr (assoc k e))))))  (write-line (strcat s ""|"" (dt-num (if (assoc 210 e) (cadddr (assoc 210 e)) 1.0))) f))
(defun dt-vertex (p b) (write-line (strcat ""V|"" (dt-str p) ""|"" (dt-num b)) f))
(defun dt-ent (en / e typ sub v p b a flags)  (setq e (entget en) typ (dt-val 0 e """") flags (dt-val 70 e 0))  (if (= (dt-val 60 e 0) 0)  (cond  ((member typ '(""LINE"" ""CIRCLE"" ""TEXT"" ""MTEXT"" ""DIMENSION"")) (dt-row typ e))  ((and (= typ ""ATTDEF"") (= 2 (logand flags 3))) (dt-row ""TEXT"" e))  ((= typ ""INSERT"")  (dt-row typ e)  (if (= (dt-val 66 e 0) 1) (progn  (setq sub (entnext en))  (while (and sub (= ""ATTRIB"" (dt-val 0 (setq v (entget sub)) """")))  (if (= 0 (logand 1 (dt-val 70 v 0))) (dt-row ""ATTRIB"" v))  (setq sub (entnext sub))))))  ((= typ ""LWPOLYLINE"")  (dt-row typ e)  (foreach a e (cond ((= 10 (car a)) (if p (dt-vertex p b)) (setq p (cdr a) b 0.0)) ((= 42 (car a)) (setq b (cdr a)))))  (if p (dt-vertex p b)))  ((= typ ""POLYLINE"")  (dt-row typ e)  (setq sub (entnext en))  (while (and sub (= ""VERTEX"" (dt-val 0 (setq v (entget sub)) """")))  (dt-vertex (cdr (assoc 10 v)) (dt-val 42 v 0.0))  (setq sub (entnext sub)))))))
(setq f (open (strcat (getvar ""DWGPREFIX"") ""entities.txt"") ""w"" ""utf8""))
(write-line (itoa (getvar ""INSUNITS"")) f)
(setq rec (tblnext ""BLOCK"" T))
(while rec  (setq name (cdr (assoc 2 rec)))  (if (and (= 0 (logand 28 (dt-val 70 rec 0))) (/= ""*"" (substr (strcase name) 1 1))) (setq keep 1) (setq keep 0))  (if (and (= 0 (logand 28 (dt-val 70 rec 0))) (not (wcmatch (strcase name) ""`*MODEL_SPACE*,`*PAPER_SPACE*,`*D#*"")))  (progn  (dt-row ""DEF"" rec)  (setq subent (dt-val -2 rec nil))  (while (and subent (/= ""ENDBLK"" (dt-val 0 (entget subent) """"))) (dt-ent subent) (setq subent (entnext subent)))))  (setq rec (tblnext ""BLOCK"")))
(write-line ""MODEL"" f)
(setq s (ssget ""_X"" '((0 . ""TEXT,MTEXT,DIMENSION,LINE,CIRCLE,INSERT,LWPOLYLINE,POLYLINE"")(410 . ""Model""))) i 0)
(if s (repeat (sslength s) (dt-ent (ssname s i)) (setq i (1+ i))))
(write-line ""END"" f)
(close f)
",Encoding.ASCII); var info=new ProcessStartInfo(exe){UseShellExecute=false,CreateNoWindow=true,WorkingDirectory=folder};
 info.Arguments="/i \""+src+"\" /s \""+script+"\"";
 using var p=Process.Start(info);if(!p.WaitForExit(90000)){p.Kill();throw new Exception("AutoCAD timed out.");}
 var output=Path.Combine(folder,"entities.txt");if(!File.Exists(output))throw new Exception("AutoCAD could not read the DWG. Check the drawing and AutoCAD licence.");
 var rows=File.ReadAllLines(output);if(rows.LastOrDefault()!="END")throw new Exception("Incomplete DWG read.");return Blocks.Expand(rows);
 }finally{try{Directory.Delete(folder,true);}catch{}}
 }
}
public record Pt(double X,double Y){
 public double D(Pt b)=>Math.Sqrt((X-b.X)*(X-b.X)+(Y-b.Y)*(Y-b.Y));
 public static Pt Parse(string x){var a=x.Split(',');return new Pt(Num(a[0]),Num(a[1]));}
 public static double Num(string x)=>double.Parse(x,CultureInfo.InvariantCulture);
}
public record Edge(Pt A,Pt B,string Path,double Bulge);
public class Axis{
 public IEnumerable<Pt> Sample(){
 yield return P[0];
 for(int i=1;i<P.Count;i++){
 var a=P[i-1];var q=P[i];var b=Bulges[i-1];
 if(Math.Abs(b)>1e-10){
 var k=(1-b*b)/(4*b);var x=(a.X+q.X)*.5-(q.Y-a.Y)*k;var y=(a.Y+q.Y)*.5+(q.X-a.X)*k;
 for(int j=1;j<48;j++){double t=4*Math.Atan(b)*j/48;yield return new Pt(x+(a.X-x)*Math.Cos(t)-(a.Y-y)*Math.Sin(t),y+(a.X-x)*Math.Sin(t)+(a.Y-y)*Math.Cos(t));}
 }
 yield return q;
 }
 }
 public List<double> Bulges=new();public string Name;public string Original;public List<Pt> P;public bool Gap; public bool Vertical=>Math.Abs(P[0].Y-P.Last().Y)>Math.Abs(P[0].X-P.Last().X);
}
public class Plan{
 public string Layer;public List<Axis> Axes=new();
 public double X=>Axes.SelectMany(a=>a.Sample()).Min(p=>p.X);
 public double Y=>Axes.SelectMany(a=>a.Sample()).Min(p=>p.Y);
 public double W=>Axes.SelectMany(a=>a.Sample()).Max(p=>p.X)-X;
 public double H=>Axes.SelectMany(a=>a.Sample()).Max(p=>p.Y)-Y;
 public override string ToString()=>$"{Layer}   |   {Axes.Count} axes   |   X {X:0.###}   Y {Y:0.###}   |   {W:0.##} x {H:0.##}";
}
public class Section{
 public string Layer;public double X;public List<double> Ys;public double Zero;public int Score;
 public override string ToString()=>$"{Layer}   |   {Ys.Count} heights   |   X {X:0.###}   Y {Ys[0]:0.###}   |   span {Ys.Last()-Ys[0]:0.###}";
}
public class Scan{
 public List<Plan> Plans=new();public List<Section> Sections=new();public string Unit;public string Stats="";
 public Scan(string[] rows,bool grid){
 Unit=rows[0];if(rows.Last().StartsWith("INFO|")){var t=rows.Last().Split((char)124);Stats=$"Blocks: {t[1]}   |   Open polylines: {t[2]}   |   Unsupported items: {t[3]}";}var all=rows.Skip(1).Select(x=>x.Split('|')).Where(x=>x.Length==11).ToList();
 if(grid)FindPlans(all);else {try{FindPlans(all);}catch(InvalidOperationException){} FindLevels(all);}
 }
 void FindPlans(List<string[]> all){
 var texts=all.Where(x=>x[0].EndsWith("TEXT")&&Regex.IsMatch(x[2].Trim(),@"^[\p{L}\d._'-]{1,10}$")).Select(x=>(p:Pt.Parse(x[5]),s:x[2].Trim())).ToList();
 var circles=all.Where(x=>x[0]=="CIRCLE"&&x[9]!="").Select(x=>(p:Pt.Parse(x[5]),r:Pt.Num(x[9]))).Where(c=>c.r>0).ToList();
 var bubbles=circles.Select(c=>(c.p,c.r,n:texts.Where(t=>Math.Abs(t.p.X-c.p.X)<1.4*c.r&&Math.Abs(t.p.Y-c.p.Y)<1.2*c.r).OrderBy(t=>t.p.D(c.p)).Select(t=>t.s).FirstOrDefault())).Where(b=>b.n!=null).ToList();
 if(bubbles.Count<4)return;
 foreach(var layer in all.Where(x=>x[0]=="LINE").GroupBy(x=>x[1])){
 var lines=layer.Select(x=>new Edge(Pt.Parse(x[5]),Pt.Parse(x[6]),x[3],x[4]==""?0:Pt.Num(x[4]))).Where(l=>l.A.D(l.B)>1e-7).ToList();
 var arcs=new Dictionary<(Pt,Pt),double>();foreach(var seg in lines.Where(seg=>seg.Bulge!=0)){arcs[(seg.A,seg.B)]=seg.Bulge;arcs[(seg.B,seg.A)]=-seg.Bulge;} var ends=new List<(string n,double r,List<Pt> p)>();
 foreach(var b in bubbles){
 var near=lines.Where(l=>Math.Min(l.A.D(b.p),l.B.D(b.p))<1.65*b.r&&l.A.D(l.B)>2*b.r).OrderBy(l=>Math.Abs(Math.Min(l.A.D(b.p),l.B.D(b.p))-b.r)).FirstOrDefault();
 if(near==null)continue;
 var points=near.A.D(b.p)<near.B.D(b.p)?new List<Pt>{near.A,near.B}:new List<Pt>{near.B,near.A};
 var used=new HashSet<Edge>{near};
 var lastEdge=near;while(points.Count<4096){
 var q=points.Last();var prev=points[points.Count-2];
 var matches=lines.Where(l=>!used.Contains(l)&&Math.Min(l.A.D(q),l.B.D(q))<b.r*.0005).Select(l=>(l,p:l.A.D(q)<l.B.D(q)?l.B:l.A)).ToList();var next=matches.Where(t=>lastEdge.Path!=""&&t.l.Path==lastEdge.Path).ToList(); if(next.Count==0)next=matches.Where(t=>((q.X-prev.X)*(t.p.X-q.X)+(q.Y-prev.Y)*(t.p.Y-q.Y))>.65*prev.D(q)*q.D(t.p)).ToList();
 if(next.Count!=1)break;lastEdge=next[0].l;points.Add(next[0].p);used.Add(next[0].l);
 }
 ends.Add((b.n,b.r,points));
 }
 var axes=new List<Axis>();
 while(ends.Count>0){
 var t=ends[0];ends.RemoveAt(0);var a=t.p[0];var b=t.p.Last();
 var opp=ends.Where(o=>o.n==t.n&&Math.Abs(o.r-t.r)<t.r*.2&&a.D(o.p[0])>4*t.r&&(b.D(o.p[0])<t.r*.001||((b.X-a.X)*(o.p.Last().X-o.p[0].X)+(b.Y-a.Y)*(o.p.Last().Y-o.p[0].Y))<0)).OrderBy(o=>b.D(o.p[0])<t.r*.001?0:b.D(o.p.Last())).FirstOrDefault();
 if(opp.p==null)continue;
 if(opp.p.Last().D(a)<1.0*t.r&&opp.p.Count>t.p.Count){t.p.Clear();t.p.AddRange(opp.p.AsEnumerable().Reverse());b=t.p.Last();} bool gap=b.D(opp.p[0])>t.r*.8;
 if(gap){
 var q=opp.p.Last();if(b.D(q)>.15*a.D(opp.p[0])||b.D(q)<.001*t.r||((b.X-a.X)*(q.X-b.X)+(b.Y-a.Y)*(q.Y-b.Y))<=0)continue;
 t.p.AddRange(opp.p.AsEnumerable().Reverse());}
 ends.Remove(opp);axes.Add(new Axis{Name=t.n,Original=t.n,P=t.p,Bulges=t.p.Zip(t.p.Skip(1),(u,v)=>arcs.TryGetValue((u,v),out var arcValue)?arcValue:0d).ToList(),Gap=gap});
 }
 while(axes.Count>0){
 var pl=new Plan{Layer=layer.Key};pl.Axes.Add(axes[0]);axes.RemoveAt(0);
 for(int i=0;i<pl.Axes.Count;i++){
 var a=pl.Axes[i];foreach(var b in axes.Where(b=>a.Vertical!=b.Vertical&&Cross(a,b)).ToArray()){pl.Axes.Add(b);axes.Remove(b);}}
 if(pl.Axes.Count<2)continue;
 pl.Axes=pl.Axes.OrderBy(a=>a.Vertical?0:1).ThenBy(a=>a.Vertical?a.P.Average(p=>p.X):-a.P.Average(p=>p.Y)).ToList();
 var reserved=pl.Axes.Select(a=>a.Name).ToHashSet(StringComparer.OrdinalIgnoreCase);
 var seen=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
 foreach(var a in pl.Axes)if(!seen.Add(a.Name)){int i=1;while(reserved.Contains(a.Name+i)||seen.Contains(a.Name+i))i++;a.Name+=i;seen.Add(a.Name);}
 Plans.Add(pl);
 }
 }
 Plans=Plans.OrderByDescending(p=>p.Axes.Count).ToList();
 }
 static bool Cross(Axis a,Axis b)=>a.P.Min(p=>p.X)<=b.P.Max(p=>p.X)&&b.P.Min(p=>p.X)<=a.P.Max(p=>p.X)&&a.P.Min(p=>p.Y)<=b.P.Max(p=>p.Y)&&b.P.Min(p=>p.Y)<=a.P.Max(p=>p.Y);
 void FindLevels(List<string[]> all){
 var dims=all.Where(x=>x[0]=="DIMENSION"&&x[7]!=""&&x[8]!=""&&x[4]!=""&&(x[2]==""||x[2]=="<>")).Select(x=>(layer:x[1],x:Pt.Parse(x[5]).X,a:Pt.Parse(x[7]).Y,b:Pt.Parse(x[8]).Y,n:Pt.Num(x[4]))).Where(d=>d.n>0&&Math.Abs(Math.Abs(d.a-d.b)-d.n)<Math.Max(.000001,d.n*.000001)).ToList();
 foreach(var group in dims.GroupBy(d=>(d.layer,X:Math.Round(d.x,4)))){
 var ys=group.SelectMany(d=>new[]{d.a,d.b}).Select(y=>Math.Round(y,5)).Distinct().OrderBy(y=>y).ToList();
 if(ys.Count<3)continue;
 double h=ys.Last()-ys[0];var linked=dims.Where(d=>d.layer==group.Key.layer&&Math.Abs(d.x-group.Key.X)<h*5&&Math.Min(d.a,d.b)>=ys[0]-.00001&&Math.Max(d.a,d.b)<=ys.Last()+.00001).ToList();
 var totals=linked.Where(d=>Math.Abs(d.x-group.Key.X)<h*.35&&(Math.Abs(Math.Min(d.a,d.b)-ys[0])<.00001||Math.Abs(Math.Max(d.a,d.b)-ys.Last())<.00001)).ToList();
 double zero=ys.OrderByDescending(y=>totals.Where(d=>Math.Min(Math.Abs(d.a-y),Math.Abs(d.b-y))<.00001).Sum(d=>d.n)).First();
 var vals=linked.Where(d=>ys.Contains(Math.Round(d.a,5))||ys.Contains(Math.Round(d.b,5))).SelectMany(d=>new[]{d.a,d.b}).Concat(ys).Select(y=>Math.Round(y,5)).Distinct().OrderBy(y=>y).ToList();
 if(Sections.Any(s=>s.Layer==group.Key.layer&&s.Ys.SequenceEqual(vals)&&Math.Abs(s.X-group.Key.X)<h))continue;
 Sections.Add(new Section{Layer=group.Key.layer,X=group.Key.X,Ys=vals,Zero=zero,Score=ys.Count-(Plans.Any(pl=>group.Key.X>=pl.X&&group.Key.X<=pl.X+pl.W&&ys[0]>=pl.Y&&ys.Last()<=pl.Y+pl.H)?60:0)+(zero>ys[0]&&zero<ys.Last()&&Math.Abs(totals.Where(d=>Math.Min(Math.Abs(d.a-zero),Math.Abs(d.b-zero))<.00001).Sum(d=>d.n)-h)<.0001?30:0)});
 }
 Sections=Sections.OrderByDescending(s=>s.Score).ThenByDescending(s=>s.Ys.Count).ToList();
 }
}
}





