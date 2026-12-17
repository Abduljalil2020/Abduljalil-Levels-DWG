using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Globalization;
using Autodesk.Revit.DB;
using Autodesk.Revit.UI;
using Autodesk.Revit.Attributes;
namespace DirectCad {
public abstract class Tool:IExternalCommand {
 protected const double M=1/.3048;
 protected static double N(string s){double n=double.Parse(s,NumberStyles.Float,CultureInfo.InvariantCulture);if(double.IsNaN(n)||double.IsInfinity(n))throw new Exception("Invalid number");return n*M;}
 protected static T[] All<T>(Document d) where T:Element=>new FilteredElementCollector(d).OfClass(typeof(T)).Cast<T>().ToArray();
 protected abstract string Apply(Document d);
 public Result Execute(ExternalCommandData data,ref string message,ElementSet elements){
 var d=data.Application.ActiveUIDocument?.Document;
 if(d==null||d.IsFamilyDocument||d.IsReadOnly){TaskDialog.Show("Abduljalil-Levels-DWG","Open an editable project.");return Result.Cancelled;}
 try{using var tx=new Transaction(d,"Abduljalil-Levels-DWG - "+GetType().Name);tx.Start();var result=Apply(d);d.Regenerate();
 var confirm=new TaskDialog("Abduljalil-Levels-DWG"){MainInstruction=d.Title+" | "+GetType().Name,MainContent=result+"\nApply these changes? You can Undo before saving.",CommonButtons=TaskDialogCommonButtons.Yes|TaskDialogCommonButtons.Cancel,DefaultButton=TaskDialogResult.Cancel};
 if(confirm.Show()!=TaskDialogResult.Yes){tx.RollBack();return Result.Cancelled;}
 return tx.Commit()==TransactionStatus.Committed?Result.Succeeded:Result.Cancelled;
 }catch(OperationCanceledException){return Result.Cancelled;}catch(Exception e){TaskDialog.Show("Abduljalil-Levels-DWG","Changes cancelled.\n"+e.Message);return Result.Cancelled;}
 }
}
[Transaction(TransactionMode.Manual)]public class Levels:Tool {
 protected override string Apply(Document d){
 var rows=Preview.Pick(false);return Create(d,rows);} public static string Create(Document d,string[][] rows){ var report=new List<string>();var seen=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
 var vt=All<ViewFamilyType>(d).FirstOrDefault(v=>v.ViewFamily==ViewFamily.StructuralPlan);
 foreach(var x in rows){
 if(!seen.Add(x[0]))throw new Exception("Repeated name: "+x[0]);double z=N(x[1]);var levels=All<Level>(d);
 if(levels.Any(l=>string.Equals(l.Name,x[0],StringComparison.OrdinalIgnoreCase)&&Math.Abs(l.ProjectElevation-z)>.00001))throw new Exception("Existing level at a different height: "+x[0]);
 var current=levels.FirstOrDefault(l=>Math.Abs(l.ProjectElevation-z)<.00001);
 if(current!=null){report.Add("Kept "+current.Name+" at "+x[1]);continue;}
 var level=Level.Create(d,z);level.Name=x[0];d.Regenerate();if(Math.Abs(level.ProjectElevation-z)>.00001)throw new Exception("Check project origin");
 if(vt!=null){var plan=ViewPlan.Create(d,vt.Id,level.Id);plan.Name=x[0];}
 report.Add("+ "+x[0]+"   "+x[1]+" m");}
 return string.Join("\n",report);
 }}
}



