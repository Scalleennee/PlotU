using PlotU;
using System;
using System.Text;
using System.IO;
using System.Collections.Generic;
using System.Linq;
class Tests{
 static void Check(bool ok){if(!ok)throw new Exception("Test failed");}
 static void Make(string path,bool rotated){
 string s="%PDF-1.6\n";var pos=new List<int>();
 string data="q 1 0 0 rg 300 300 500 350 re f Q\n% 3 0 R\n";
 foreach(string body in new[]{"<</Type/Catalog/Pages 2 0 R>>","<</Type/Pages/Count 1/Kids[3 0 R]>>",
 "<</Type/Page/Parent 2 0 R/MediaBox [0 0 2383.94 1683.78]/Resources <<>>/Contents 4 0 R/Rotate "+(rotated?90:0)+">>",
 "<</Length "+data.Length+">>\nstream\n"+data+"endstream"}){
 pos.Add(s.Length);s+=pos.Count+" 0 obj\n"+body+"\nendobj\n";}
 int x=s.Length;s+="xref\n0 5\n0000000000 65535 f \n";foreach(var p in pos)s+=p.ToString("D10")+" 00000 n \n";
 File.WriteAllText(path,s+"trailer\n<</Size 5/Root 1 0 R>>\nstartxref\n"+x+"\n%%EOF\n",Encoding.ASCII);}
 static void Main(string[] args){
 Directory.SetCurrentDirectory(args[0]);
 var a=new List<Frame>();foreach(double x in new[]{630000.0,420000.0,210000.0,0.0,-315000.0})
 a.Add(new Frame(x,-620000.0,x<0?315000:210000,148500));
 a.Add(a[0]);a=Frame.Order(a);
 Check(a.Count==5&&a[0].Name=="A4x3"&&a.Skip(1).All(f=>f.Name=="A3")&&a.All(f=>f.Scale==500));
 a.Add(new Frame(0,-900000,210,297));a.Add(new Frame(800,-941703,29700,42000));
 a=Frame.Order(a);Check(a[5].Scale==1&&a[6].Scale==100);
 Check(new Frame(0,0,123,456).Scale==0);
 int tests=0;foreach(int scale in new[]{1,100,500})foreach(var wh in new[]{new[]{210,297},new[]{297,420},new[]{420,594},new[]{594,841},new[]{841,1189},new[]{297,630}})foreach(int j in new[]{0,1}){
 Check(new Frame(0,0,wh[j]*scale,wh[1-j]*scale).Scale==scale);tests++;}
 Make("land.pdf",false);Make("port.pdf",true);
 var paths=a.Select(f=>f.Width>f.Height?"land.pdf":"port.pdf").ToList();
 string name=Path.GetRandomFileName();Pdf.Merge(paths,a,name);
 File.Copy(name,"out.pdf",true);File.Delete(name);
 Check(File.ReadAllText("out.pdf").Split(new[]{"% 3 0 R"},StringSplitOptions.None).Length==8);
 Console.WriteLine("OK "+tests+" cases + order, duplicates, unknown, PDF");
 }
}

