using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using Autodesk.AutoCAD.DatabaseServices;
using Autodesk.AutoCAD.EditorInput;
using Autodesk.AutoCAD.Geometry;
using Autodesk.AutoCAD.PlottingServices;
using Autodesk.AutoCAD.Runtime;
using A=Autodesk.AutoCAD.ApplicationServices.Application;
using F=System.Windows.Forms;
[assembly:System.Reflection.AssemblyVersion("3.0.0.3")]
[assembly:CommandClass(typeof(PlotU.Plugin))]
namespace PlotU {
public class Plugin {
 class Owner:F.IWin32Window{public IntPtr Handle{get{return A.MainWindow.Handle;}}}
 static string layer="Рамкинапечать";
 static readonly string preferences=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"PlotU","layer.txt");
 static Plugin(){
 try{if(File.Exists(preferences))layer=File.ReadAllText(preferences);}catch(System.Exception){}}
 static string Ask(string title,string[] items,string initial){
 using(var f=new F.Form{Text=title,Width=420,Height=145,StartPosition=F.FormStartPosition.CenterParent,FormBorderStyle=F.FormBorderStyle.FixedDialog,MaximizeBox=false,MinimizeBox=false}){
 var c=new F.ComboBox{Left=15,Top=15,Width=370,DropDownStyle=F.ComboBoxStyle.DropDownList};
 c.Items.AddRange(items);c.SelectedItem=initial;
 var ok=new F.Button{Left=215,Top=56,Width=170,Text=initial==null?"Применить":"Выбрать рамки",DialogResult=F.DialogResult.OK};
 ok.Enabled=c.SelectedIndex>=0;c.SelectedIndexChanged+=delegate{ok.Enabled=c.SelectedIndex>=0;};f.Controls.Add(c);f.Controls.Add(ok);f.AcceptButton=ok;
 return A.ShowModalDialog(f)==F.DialogResult.OK?(string)c.SelectedItem:null;}}
 static Frame Parse(Polyline p){
 int n=p.NumberOfVertices;
 if(n!=4&&n!=5)return null;
 if(!p.Normal.IsEqualTo(Vector3d.ZAxis))return null;
 var pts=Enumerable.Range(0,n).Select(i=>p.GetPoint2dAt(i)).ToArray();
 if(n==5&&pts[0].GetDistanceTo(pts[4])>.001)return null;
 for(int i=0;i<4;i++){var v=pts[i]-pts[(i+1)%4];
 if(Math.Abs(p.GetBulgeAt(i))>1e-10||v.Length<1||Math.Min(Math.Abs(v.X),Math.Abs(v.Y))>.001)return null;
 if(pts[(i+1)%4].GetDistanceTo(pts[(i+2)%4])<1)return null;
 if(Math.Abs(v.GetNormal().DotProduct((pts[(i+1)%4]-pts[(i+2)%4]).GetNormal()))>.00001)return null;}
 double x=pts.Min(a=>a.X),y=pts.Min(a=>a.Y);
 return new Frame(x,y,pts.Max(a=>a.X)-x,pts.Max(a=>a.Y)-y);}
 class Media{public string Key;public double W,H;}
 static void Print(ObjectId id,Layout layout,Frame f,string path,string[] drivers,Matrix3d view){
 var v=PlotSettingsValidator.Current;
 string log=Path.Combine(Path.GetDirectoryName(path),"media.txt");
 Action<string> note=t=>File.AppendAllText(log,t+Environment.NewLine);
 note(string.Format("{0}  {1} x {2} mm  1:{3}",Path.GetFileName(path),f.Width,f.Height,f.Scale));
 foreach(string device in drivers){
 note(device);
 var papers=new List<Media>();
 try{
 using(var probe=new PlotSettings(true)){
 probe.CopyFrom(layout);v.SetPlotConfigurationName(probe,device,null);v.RefreshLists(probe);
 v.SetPlotRotation(probe,PlotRotation.Degrees000);
 foreach(string key in v.GetCanonicalMediaNameList(probe)){
 if(key.IndexOf("full_bleed",StringComparison.OrdinalIgnoreCase)<0 && key.IndexOf("full bleed",StringComparison.OrdinalIgnoreCase)<0)continue;
 try{
 v.SetCanonicalMediaName(probe,key);v.SetPlotPaperUnits(probe,PlotPaperUnit.Millimeters);
 var size=probe.PlotPaperSize;
 if(Math.Min(size.X,size.Y)+.01>=Math.Min(f.Width,f.Height)&&Math.Max(size.X,size.Y)+.01>=Math.Max(f.Width,f.Height))
 papers.Add(new Media{Key=key,W=size.X,H=size.Y});
 }catch(Autodesk.AutoCAD.Runtime.Exception e){note(key+" "+e.ErrorStatus);}
 }}}
 catch(Autodesk.AutoCAD.Runtime.Exception e){note("device "+e.ErrorStatus);continue;}
 note("Candidates: "+papers.Count);
 foreach(var paper in papers.OrderBy(p=>p.W*p.H).ThenBy(p=>(p.W>p.H)==(f.Width>f.Height)?0:1)){
 note(paper.Key+" "+paper.W+" x "+paper.H);
 bool printing=false;
 try{
 using(var ps=new PlotSettings(true))using(var pi=new PlotInfo())using(var valid=new PlotInfoValidator()){
 ps.CopyFrom(layout);v.SetPlotConfigurationName(ps,device,paper.Key);v.RefreshLists(ps);
 v.SetPlotRotation(ps,PlotRotation.Degrees000);
 v.SetCanonicalMediaName(ps,paper.Key);v.SetPlotPaperUnits(ps,PlotPaperUnit.Millimeters);
 v.SetPlotRotation(ps,(paper.W>paper.H)==(f.Width>f.Height)?PlotRotation.Degrees000:PlotRotation.Degrees090);
 var a=new Point3d(f.X,f.Y,0).TransformBy(view);var b=new Point3d(f.X+f.W,f.Top,0).TransformBy(view);
 v.SetPlotWindowArea(ps,new Extents2d(a.X,a.Y,b.X,b.Y));v.SetPlotType(ps,Autodesk.AutoCAD.DatabaseServices.PlotType.Window);
 v.SetUseStandardScale(ps,false);v.SetCustomPrintScale(ps,new CustomScale(1,f.Scale));v.SetPlotCentered(ps,true);
 ps.PlotPlotStyles=false;ps.PrintLineweights=true;ps.PlotTransparency=true;
 pi.Layout=id;pi.OverrideSettings=ps;valid.MediaMatchingPolicy=MatchingPolicy.MatchEnabled;valid.Validate(pi);
 var verified=pi.ValidatedSettings;
 var actual=verified.PlotPaperSize;
 note("Validated "+verified.CanonicalMediaName+" "+actual.X+" x "+actual.Y+" "+verified.PlotRotation);
 if(Math.Abs(actual.X-paper.W)>.1||Math.Abs(actual.Y-paper.H)>.1||verified.PlotRotation!=ps.PlotRotation){note("Rejected substitution");continue;}
 printing=true;
 using(var engine=PlotFactory.CreatePublishEngine())using(var page=new PlotPageInfo()){
 engine.BeginPlot(null,null);engine.BeginDocument(pi,A.DocumentManager.MdiActiveDocument.Name,null,1,true,path);
 engine.BeginPage(page,pi,true,null);engine.BeginGenerateGraphics(null);engine.EndGenerateGraphics(null);
 engine.EndPage(null);engine.EndDocument(null);engine.EndPlot(null);}
 if(!File.Exists(path))throw new IOException("AutoCAD не создал PDF.");
 return;}}
 catch(Autodesk.AutoCAD.Runtime.Exception e){note(e.ToString());if(printing)throw;}
 }}
 throw new InvalidOperationException("Не удалось согласовать бумагу для "+f.Name+". Подробности в media.txt.");}
 [CommandMethod("PlOTU",CommandFlags.Modal)]
 public void Run(){
 var doc=A.DocumentManager.MdiActiveDocument;var db=doc.Database;var ed=doc.Editor;
 string dir=null,stage=null;bool done=false;
 try{
 if(!db.TileMode)throw new InvalidOperationException("Перейдите на вкладку Модель.");
 if(PlotFactory.ProcessPlotState!=ProcessPlotState.NotPlotting)throw new InvalidOperationException("Дождитесь окончания печати.");
 string target;
 using(var save=new F.SaveFileDialog{Title="Plot_U • Сохранить раздел",Filter="PDF (*.pdf)|*.pdf",DefaultExt="pdf",AddExtension=true,OverwritePrompt=true,FileName=Path.GetFileNameWithoutExtension(doc.Name),InitialDirectory=Path.GetDirectoryName(doc.Name)}){
 if(save.ShowDialog(new Owner())!=F.DialogResult.OK)return;target=save.FileName;}
 if(!string.Equals(Path.GetExtension(target),".pdf",StringComparison.OrdinalIgnoreCase))throw new InvalidOperationException("Выберите расширение .pdf");
 using(var tr=db.TransactionManager.StartTransaction()){
 var layers=(LayerTable)tr.GetObject(db.LayerTableId,OpenMode.ForRead);
 var names=layers.Cast<ObjectId>().Select(i=>((LayerTableRecord)tr.GetObject(i,OpenMode.ForRead)).Name).OrderBy(s=>s).ToArray();
 string chosen=Ask("Plot_U   •   Слой рамок",names,names.FirstOrDefault(x=>x.Equals(layer,StringComparison.OrdinalIgnoreCase))??layer);
 if(chosen==null)return;layer=chosen;
 try{Directory.CreateDirectory(Path.GetDirectoryName(preferences));File.WriteAllText(preferences,layer);}catch(System.Exception){}
 var filter=new SelectionFilter(new[]{new TypedValue(0,"LWPOLYLINE")});
 var result=ed.GetSelection(new PromptSelectionOptions{MessageForAdding="\nВыберите рамки и нажмите Enter: "},filter);
 if(result.Status!=PromptStatus.OK)return;
 var list=new List<Frame>();int rejected=0;
 foreach(ObjectId oid in result.Value.GetObjectIds()){
 var p=tr.GetObject(oid,OpenMode.ForRead) as Polyline;
 if(p==null||!p.Layer.Equals(layer,StringComparison.OrdinalIgnoreCase))continue;
 var f=Parse(p);if(f==null){rejected++;continue;}list.Add(f);}
 var frames=Frame.Order(list);
 if(frames.Count==0)throw new InvalidOperationException("Нет прямоугольных рамок на слое "+layer);
 foreach(var f in frames.Where(q=>q.Scale==0)){
 string s=Ask(string.Format("Размер {0:0.##} × {1:0.##} • выберите масштаб",f.W,f.H),new[]{"1:1","1:100","1:500"},null);
 if(s==null)return;f.Scale=int.Parse(s.Substring(2));f.Name=string.Format("{0:0.##} × {1:0.##} мм",f.Width,f.Height);}
 string summary=string.Join("\n",frames.GroupBy(f=>f.Name+"  1:"+f.Scale).Select(g=>g.Key+"   —   "+g.Count()));
 if(F.MessageBox.Show(new Owner(),"Листов: "+frames.Count+"\n"+summary+"\nПропущено: "+rejected+"  •  Дублей: "+(list.Count-frames.Count)+"\n\nПечатать?", "Plot_U",F.MessageBoxButtons.OKCancel)!=F.DialogResult.OK)return;
 Matrix3d view;
 using(var vr=ed.GetCurrentView()){
 if(!vr.ViewDirection.GetNormal().IsEqualTo(Vector3d.ZAxis)||Math.Abs(vr.ViewTwist)>1e-8||vr.PerspectiveEnabled)throw new InvalidOperationException("Нужен вид сверху без поворота и перспективы.");
 view=Matrix3d.Displacement(Point3d.Origin-vr.Target);}
 var devices=PlotSettingsValidator.Current.GetPlotDeviceList().Cast<string>();
 string[] drivers=new[]{"DWG To PDF.pc3","AutoCAD PDF (General Documentation).pc3"}.Where(d=>devices.Contains(d,StringComparer.OrdinalIgnoreCase)).ToArray();
 if(drivers.Length==0)throw new InvalidOperationException("Не найден встроенный PDF-плоттер AutoCAD.");
 var btr=(BlockTableRecord)tr.GetObject(db.CurrentSpaceId,OpenMode.ForRead);
 var layout=(Layout)tr.GetObject(btr.LayoutId,OpenMode.ForRead);
 dir=Path.Combine(Path.GetTempPath(),"PlotU_"+Guid.NewGuid().ToString("N"));Directory.CreateDirectory(dir);
 var files=new List<string>();object back=A.GetSystemVariable("BACKGROUNDPLOT"),trans=A.GetSystemVariable("PLOTTRANSPARENCYOVERRIDE");
 try{
 A.SetSystemVariable("BACKGROUNDPLOT",(short)0);A.SetSystemVariable("PLOTTRANSPARENCYOVERRIDE",(short)2);
 foreach(var f in frames){
 string path=Path.Combine(dir,(files.Count+1).ToString("D4")+".pdf");
 ed.WriteMessage("\nPlot_U: {0}/{1}  {2}  1:{3}",files.Count+1,frames.Count,f.Name,f.Scale);
 Print(layout.ObjectId,layout,f,path,drivers,view);files.Add(path);}
 }finally{try{A.SetSystemVariable("PLOTTRANSPARENCYOVERRIDE",trans);}finally{A.SetSystemVariable("BACKGROUNDPLOT",back);}}
 stage=Path.Combine(Path.GetDirectoryName(target),".PlotU_"+Guid.NewGuid().ToString("N")+".pdf");
 Pdf.Merge(files,frames,stage);
 if(File.Exists(target))File.Replace(stage,target,null);else File.Move(stage,target);
 done=true;ed.WriteMessage("\nГотово: "+target);tr.Commit();
 try{System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(target){UseShellExecute=true});}catch(System.Exception){ed.WriteMessage("\nОткройте PDF вручную.");}
 }}
 catch(System.Exception ex){A.ShowAlertDialog("Plot_U: "+ex.Message+(dir==null?"":"\nПапка диагностики: "+dir));if(dir!=null)try{File.WriteAllText(Path.Combine(dir,"error.txt"),ex.ToString());}catch(System.Exception){}}
 finally{try{if(stage!=null&&File.Exists(stage))File.Delete(stage);if(done&&dir!=null)Directory.Delete(dir,true);}catch(System.Exception){}}
 }
}
}


