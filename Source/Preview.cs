using System;
using System.Linq;
using System.IO;
using System.Collections.Generic;
using System.Globalization;
using Autodesk.Revit.UI;
using Autodesk.Revit.DB;
using Autodesk.Revit.Attributes;
using F=System.Windows.Forms;
using G=System.Drawing;
namespace DirectCad{
public class Preview:F.Form{
 readonly F.ComboBox options=new(),unit=new(),origin=new();
 readonly F.DataGridView table=new();
 readonly F.Label hint=new();
 readonly F.Panel canvas=new();
 readonly Scan scan;readonly bool grid;
 public string[][] Rows;
 static string S(double x)=>x.ToString("0.########",CultureInfo.InvariantCulture);
 new double Scale=>new[]{1d,.001,.01,.0254,.3048}[unit.SelectedIndex];
 Plan Plan=>scan.Plans[options.SelectedIndex];
 Section Sec=>scan.Sections[options.SelectedIndex];
 Pt Center=>origin.SelectedIndex==1?new Pt(0,0):new Pt(Plan.X+Plan.W/2,Plan.Y+Plan.H/2);
 public Preview(Scan data,bool isGrid,string file){
 grid=isGrid;scan=data;
 Text="Abduljalil-Levels-DWG  |  "+Path.GetFileName(file)+"    "+data.Stats;ClientSize=new G.Size(1050,665);StartPosition=F.FormStartPosition.CenterScreen;FormBorderStyle=F.FormBorderStyle.FixedDialog;MaximizeBox=false;AutoScaleMode=F.AutoScaleMode.Dpi;
 void Add(F.Control c,int x,int y,int w,int h){Controls.Add(c);c.SetBounds(x,y,w,h);}
 void Label(string title,int x,int y,int w)=>Add(new F.Label{Text=title},x,y,w,23);
 Label(grid?"Grid group / layer and extents":"Vertical dimension chain / layer and span",16,14,580);
 Label("DWG unit  (INSUNITS = "+data.Unit+")",618,14,200);Label(grid?"Placement":"Y of project zero in CAD",826,14,210);
 foreach(var box in new[]{options,unit,origin})box.DropDownStyle=F.ComboBoxStyle.DropDownList;
 Add(options,16,39,590,30);Add(unit,618,39,194,30);Add(origin,826,39,209,30);
 unit.Items.AddRange(new object[]{"Metres","Millimetres","Centimetres","Inches","Feet"});
 if(grid){options.Items.AddRange(data.Plans.Cast<object>().ToArray());origin.Items.AddRange(new object[]{"Centre on internal origin","Keep DWG coordinates"});origin.SelectedIndex=0;}
 else options.Items.AddRange(data.Sections.Cast<object>().ToArray());
 if(options.Items.Count==0)throw new Exception(grid?"No grid group found. Check for LINE or open polyline axes with paired labelled circles.":"No vertical dimension chain found. Use a section with native vertical DIMENSION entities.");
 Add(hint,16,79,1010,46);
 Add(canvas,16,128,500,455);canvas.BackColor=G.Color.FromArgb(24,40,54);canvas.Paint+=Draw;
 Add(table,528,128,507,455);table.AllowUserToAddRows=false;table.AllowUserToDeleteRows=false;table.RowHeadersVisible=false;table.AutoSizeColumnsMode=F.DataGridViewAutoSizeColumnsMode.Fill;
 table.Columns.Add(new F.DataGridViewCheckBoxColumn{HeaderText="Use",FillWeight=36});table.Columns.Add("name","Revit name");table.Columns.Add("value",grid?"Source / parts":"Height (m)");table.Columns.Add("status",grid?"Review":"CAD Y");
 foreach(F.DataGridViewColumn col in table.Columns)col.SortMode=F.DataGridViewColumnSortMode.NotSortable;
 table.Columns[2].ReadOnly=true;table.Columns[3].ReadOnly=true;
 table.CellValueChanged+=(o,e)=>canvas.Invalidate();table.CurrentCellDirtyStateChanged+=(o,e)=>{if(table.IsCurrentCellDirty&&table.CurrentCell is F.DataGridViewCheckBoxCell)table.CommitEdit(F.DataGridViewDataErrorContexts.Commit);};
 Label("Changing group, unit or origin resets edits. Check the drawing before continuing.",16,605,590);
 var about=new F.Button{Text="About"};Add(about,16,595,120,46);about.Click+=(s,e)=>{var path=Path.Combine(Path.GetDirectoryName(typeof(Preview).Assembly.Location),"About.html");if(File.Exists(path))System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(path){UseShellExecute=true});else F.MessageBox.Show("About.html is missing.");};var ok=new F.Button{Text="Review in Revit"};var cancel=new F.Button{Text="Cancel",DialogResult=F.DialogResult.Cancel};Add(ok,844,595,190,46);Add(cancel,718,595,114,46);CancelButton=cancel;ok.Click+=(o,e)=>Accept();
 options.SelectedIndexChanged+=(o,e)=>{if(!grid){origin.Items.Clear();foreach(var y in Sec.Ys)origin.Items.Add(S(y));origin.SelectedIndex=Sec.Ys.IndexOf(Sec.Zero);}RefreshRows();};
 unit.SelectedIndexChanged+=(o,e)=>RefreshRows();origin.SelectedIndexChanged+=(o,e)=>RefreshRows();options.SelectedIndex=0;
 }
 void RefreshRows(){
 table.Rows.Clear();canvas.Invalidate();hint.Text="Choose the actual drawing unit. Verify the scale independently of the DWG header.";
 if(unit.SelectedIndex<0||origin.SelectedIndex<0)return;
 if(grid){
 hint.Text=$"Line extents: {S(Plan.W*Scale)} x {S(Plan.H*Scale)} m. CAD origin offset: {S(Center.X)}, {S(Center.Y)} drawing units.\nOrange = inferred connection. Unchecked by default. Verify before including.";
 foreach(var a in Plan.Axes){var i=table.Rows.Add(!a.Gap,a.Name,a.Original+" / "+(a.P.Count-1),a.Gap?"Gap - check":a.Name!=a.Original?"Renamed":a.Bulges.Any(b=>b!=0)?"Arc":"");if(a.Gap)table.Rows[i].DefaultCellStyle.BackColor=G.Color.Moccasin;}
 }else{
 hint.Text="Candidate chain only. Confirm this is a section, not plan dimensions. Verify zero and edit the suggested names.\nHeights are calculated from dimension endpoints, not overridden text.";
 foreach(var y in Sec.Ys){double z=(y-Sec.Ys[origin.SelectedIndex])*Scale;table.Rows.Add(true,"DWG "+S(z)+" m",S(z),S(y));}
 }
 }
 void Draw(object o,F.PaintEventArgs e){
 if(options.SelectedIndex<0)return;var g=e.Graphics;g.SmoothingMode=G.Drawing2D.SmoothingMode.AntiAlias;
 if(grid){
 var p=Plan;double k=Math.Min(410/Math.Max(.000001,p.W),370/Math.Max(.000001,p.H));
 G.PointF Map(Pt a)=>new G.PointF((float)(250+(a.X-p.X-p.W/2)*k),(float)(225-(a.Y-p.Y-p.H/2)*k));
 for(int i=0;i<p.Axes.Count;i++){var a=p.Axes[i];var pts=a.Sample().Select(Map).ToArray();bool active=i>=table.Rows.Count||Equals(table.Rows[i].Cells[0].Value,true);g.DrawLines(a.Gap?G.Pens.Orange:active?G.Pens.LightSkyBlue:G.Pens.SlateGray,pts);var q=a.Vertical?pts.OrderBy(t=>t.Y).First():pts.OrderBy(t=>t.X).First();g.DrawString(a.Name,Font,G.Brushes.White,q.X-(a.Vertical?5:23),q.Y-(a.Vertical?22:8));}
 }else if(origin.SelectedIndex>=0){
 var s=Sec;int i=0;foreach(var y in s.Ys){float h=(float)(423-385*(y-s.Ys[0])/(s.Ys.Last()-s.Ys[0]));var pen=y==s.Ys[origin.SelectedIndex]?G.Pens.Orange:G.Pens.LightSkyBlue;g.DrawLine(pen,25,h,320,h);float t=(float)(423-385.0*i++/(s.Ys.Count-1));g.DrawLine(pen,320,h,362,t);g.DrawString(unit.SelectedIndex<0?S(y):S((y-s.Ys[origin.SelectedIndex])*Scale)+" m",Font,G.Brushes.White,368,t-8);}
 }
 }
 void Accept(){
 table.EndEdit();var rows=new List<string[]>();var names=new HashSet<string>(StringComparer.OrdinalIgnoreCase);bool gap=false;
 for(int i=0;i<table.Rows.Count;i++){var c=table.Rows[i].Cells;if(!Equals(c[0].Value,true))continue;var name=(c[1].Value?.ToString()??"").Trim();
 if(name==""||!names.Add(name)){F.MessageBox.Show("Use unique non-empty names.");return;}
 if(!grid){rows.Add(new[]{name,c[2].Value.ToString()});continue;}
 var a=Plan.Axes[i];gap|=a.Gap;
 for(int j=1;j<a.P.Count;j++){var p=a.P[j-1];var q=a.P[j];rows.Add(new[]{name,S((p.X-Center.X)*Scale),S((p.Y-Center.Y)*Scale),S((q.X-Center.X)*Scale),S((q.Y-Center.Y)*Scale),a.Bulges[j-1].ToString("R",CultureInfo.InvariantCulture)});}
 }
 if(rows.Count==0){F.MessageBox.Show("Choose units and select at least one row.");return;}
 if(gap&&F.MessageBox.Show("Include the inferred straight connection across the orange gap?","Check DWG",F.MessageBoxButtons.YesNo,F.MessageBoxIcon.Warning,F.MessageBoxDefaultButton.Button2)!=F.DialogResult.Yes)return;
 Rows=rows.ToArray();DialogResult=F.DialogResult.OK;
 }
 public static string[][] Pick(bool grid){
 using var f=new FileOpenDialog("AutoCAD drawing (*.dwg)|*.dwg");f.Title=grid?"Select grid drawing":"Select section drawing";
 if(f.Show()!=ItemSelectionDialogResult.Confirmed)throw new OperationCanceledException();
 var path=ModelPathUtils.ConvertModelPathToUserVisiblePath(f.GetSelectedModelPath());
 var scan=new Scan(Reader.Read(path),grid);using var p=new Preview(scan,grid,path);
 if(p.ShowDialog()!=F.DialogResult.OK)throw new OperationCanceledException();return p.Rows;
 }
}
}




