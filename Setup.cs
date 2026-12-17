using System;
using System.IO;
using System.Reflection;
using System.Windows.Forms;
using System.Security;
using System.Linq;
using System.Collections.Generic;
class Setup:Form{
 const string id="AbduljalilLevelsDWG", title="Abduljalil-Levels-DWG", guid="8ddc9ecb-fa1e-4fda-b42a-57abb5f86dc2";
 CheckedListBox list=new CheckedListBox();
 string root=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),"Autodesk","Revit","Addins");
 static byte[] Read(string n){using(var stream=Assembly.GetExecutingAssembly().GetManifestResourceStream(n)){if(stream==null)throw new Exception(n);using(var ms=new MemoryStream()){stream.CopyTo(ms);return ms.ToArray();}}}
 static void Install(string dir,int y){
 var dest=Path.Combine(dir,id);var manifest=dest+".addin";
 if(File.Exists(manifest)||Directory.Exists(dest))throw new IOException("Already installed or folder exists. No changes made.");
 var dll=Path.Combine(dest,id+".dll");
 var xml="<RevitAddIns><AddIn Type=\"Command\"><Assembly>"+SecurityElement.Escape(dll)+"</Assembly><AddInId>"+guid+"</AddInId><FullClassName>DirectCad.Levels</FullClassName><Text>"+title+"</Text><VendorId>AJIL</VendorId><VendorDescription>Abduljalil BIM</VendorDescription></AddIn></RevitAddIns>";
 var data=Read(y.ToString());var about=Read("About");
 Directory.CreateDirectory(dest);
 try{File.WriteAllBytes(dll,data);File.WriteAllBytes(Path.Combine(dest,"About.html"),about);
 using(var writer=new StreamWriter(new FileStream(manifest,FileMode.CreateNew,FileAccess.Write)))writer.Write(xml);}
 catch{throw new IOException("Installation incomplete. Check permissions and folder: "+dest);}
 }
 Setup(){
 Text=title+" | Setup";Width=485;Height=440;StartPosition=FormStartPosition.CenterScreen;FormBorderStyle=FormBorderStyle.FixedDialog;MaximizeBox=false;
 var head=new Label{Text="Close Revit first. Select the versions to install for this user.\nStandard installations are checked automatically.",Left=20,Top=20,Width=430,Height=48};Controls.Add(head);
 list.SetBounds(20,76,425,170);list.CheckOnClick=true;Controls.Add(list);
 for(int y=2021;y<=2027;y++){bool found=File.Exists(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),"Autodesk","Revit "+y,"Revit.exe"))||Microsoft.Win32.Registry.GetValue(@"HKEY_LOCAL_MACHINE\SOFTWARE\Autodesk\Revit\"+y,"InstallationLocation",null)!=null;list.Items.Add("Revit "+y+(found?"   (detected)":""),found);}
 var note=new Label{Text="Requires AutoCAD Core Console. Unsigned build.\nCompatibility must be verified in each Revit release.\nExisting installations are kept.",Left=20,Top=255,Width=420,Height=62};Controls.Add(note);
 var button=new Button{Text="Install selected",Left=240,Top=330,Width=200,Height=40};Controls.Add(button);
 button.Click+=delegate{if(list.CheckedIndices.Count==0){MessageBox.Show("Select at least one version.");return;}
 if(System.Diagnostics.Process.GetProcessesByName("Revit").Length>0){MessageBox.Show("Please close Revit before installing.");return;}
 var lines=new List<string>();foreach(int i in list.CheckedIndices){int y=2021+i;try{Install(Path.Combine(root,y.ToString()),y);lines.Add(y+" installed");}catch(Exception e){lines.Add(y+" "+e.Message);}}MessageBox.Show(string.Join("\n",lines.ToArray()),title);};
 }
 [STAThread]static int Main(string[] args){
 if(args.Length==1&&args[0]=="--self-test"){var folder=Path.Combine(Path.GetTempPath(),"AJ-test-"+Guid.NewGuid().ToString("N"));try{for(int y=2021;y<=2027;y++){var path=Path.Combine(folder,y.ToString());Install(path,y);var doc=new System.Xml.XmlDocument();doc.Load(Path.Combine(path,id+".addin"));var file=doc.SelectSingleNode("//Assembly").InnerText;if(!File.ReadAllBytes(file).SequenceEqual(Read(y.ToString()))||!File.Exists(Path.Combine(path,id,"About.html")))return 2;
 try{Install(path,y);return 3;}catch(IOException){}
 }return 0;}finally{if(Directory.Exists(folder))Directory.Delete(folder,true);}}
 Application.EnableVisualStyles();Application.Run(new Setup());return 0;
 }
}
