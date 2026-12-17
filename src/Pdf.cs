using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Globalization;
namespace PlotU {
// Only one-page, unencrypted, classic cross-reference PDFs from a virtual plotter.
public static class Pdf {
 static readonly Encoding Latin=Encoding.GetEncoding(28591);
 static string Num(double v){return v.ToString("0.#####",CultureInfo.InvariantCulture);}
 static double Read(string v){return double.Parse(v,CultureInfo.InvariantCulture);}
 static void Require(bool ok,string s){if(!ok)throw new InvalidDataException(s);}
 static readonly Regex Box=new Regex(@"/MediaBox\s*\[\s*([+\d.-]+)\s+([+\d.-]+)\s+([+\d.-]+)\s+([+\d.-]+)\s*\]");
 static string Crop(string d,string inherited,Frame f){
 var m=Box.Match(d);if(!m.Success)m=Box.Match(inherited);
 Require(m.Success,"Не прочитан MediaBox PDF.");
 double x=Read(m.Groups[1].Value),y=Read(m.Groups[2].Value),w=Read(m.Groups[3].Value)-x,h=Read(m.Groups[4].Value)-y;
 var r=Regex.Match(d+" "+inherited,@"/Rotate\s+(-?\d+)");
 bool swap=r.Success && int.Parse(r.Groups[1].Value)%180!=0;
 double a=(swap?f.Height:f.Width)*72/25.4,b=(swap?f.Width:f.Height)*72/25.4;
 Require(w+.9>=a && h+.9>=b,"Ориентация или размеры PDF не соответствуют рамке "+f.Name);
 double l=x+(w-a)/2,t=y+(h-b)/2;
 string v="["+Num(l)+" "+Num(t)+" "+Num(l+a)+" "+Num(t+b)+"]";
 d=Regex.Replace(d,@"/(?:Media|Crop|Trim|Art|Bleed)Box\s*(?:\[[^\]]+\]|\d+\s+\d+\s+R)","");
 return d.Insert(d.IndexOf("<<",StringComparison.Ordinal)+2," /MediaBox "+v+" /CropBox "+v+" ");
 }
 static readonly Regex Tokens=new Regex(@"%[^\r\n]*|\((?>[^()\\]+|\\[\s\S]|\((?<D>)|\)(?<-D>))*(?(D)(?!))\)|(?<![/\w.])(\d+)\s+0\s+R\b");
 static string Shift(string s,int delta){
 return Tokens.Replace(s,m=>m.Groups[1].Success?(int.Parse(m.Groups[1].Value)+delta)+" 0 R":m.Value);}
 static void Write(Stream s,string v){byte[] data=Latin.GetBytes(v);s.Write(data,0,data.Length);}
 public static void Merge(List<string> paths,List<Frame> frames,string output){
 Require(paths.Count==frames.Count && frames.Count>0,"Неполный комплект.");
 using(var dst=new FileStream(output,FileMode.CreateNew,FileAccess.Write)){
 var pos=new Dictionary<int,long>();var kids=new List<string>();int last=2;
 Write(dst,"%PDF-1.7\n%âãÏÓ\n");
 for(int n=0;n<paths.Count;n++){
 string s=File.ReadAllText(paths[n],Latin);
 var sx=Regex.Match(s,@"startxref\s+(\d+)\s+%%EOF\s*\z");
 Require(sx.Success,"Повреждён временный PDF.");
 int start=int.Parse(sx.Groups[1].Value);string tail=s.Substring(start);
 Require(tail.StartsWith("xref")&&!Regex.IsMatch(tail,@"/(Encrypt|Prev|XRefStm)\b"),"Неподдерживаемая структура PDF. Отдельные листы сохранены.");
 var entries=new SortedDictionary<int,int>();var lines=new StringReader(tail);lines.ReadLine();
 while(true){string line=lines.ReadLine();if(line==null||line.TrimStart().StartsWith("trailer"))break;
 if(line.Trim()=="")continue;string[] head=Regex.Split(line.Trim(),@"\s+");
 int id=int.Parse(head[0]),count=int.Parse(head[1]);for(int i=0;i<count;i++){
 var q=Regex.Split(lines.ReadLine().Trim(),@"\s+");if(q[2]=="n"){Require(int.Parse(q[1])==0,"Версия PDF-объекта не поддерживается.");entries.Add(int.Parse(q[0]),id+i);}}}
 var offsets=entries.Keys.ToList();offsets.Add(start);int delta=last,pages=0;string parent="";
 var chunks=new List<string>();
 for(int i=0;i<offsets.Count-1;i++){
 string raw=s.Substring(offsets[i],offsets[i+1]-offsets[i]);
 var prefix=Regex.Match(raw,@"^(\d+)\s+0\s+obj\b");Require(prefix.Success&&int.Parse(prefix.Groups[1].Value)==entries[offsets[i]],"Ошибка таблицы объектов PDF.");
 string body=raw.Substring(prefix.Length);chunks.Add(body);
 if(Regex.IsMatch(body.Split(new[]{"stream"},2,StringSplitOptions.None)[0],@"/Type\s*/Pages\b")){parent=body;pages++;}}
 Require(pages==1,"Нужен PDF с одним деревом страниц.");
 int sheets=0;
 for(int i=0;i<chunks.Count;i++){
 int id=entries[offsets[i]]+delta;last=Math.Max(last,id);
 string body=chunks[i];var stream=Regex.Match(body,@"\bstream[\r\n]");int split=stream.Success?stream.Index:body.Length;
 string d=Shift(body.Substring(0,split),delta);
 if(Regex.IsMatch(d,@"/Type\s*/Page\b")){sheets++;d=Crop(d,parent,frames[n]);}
 if(Regex.IsMatch(d,@"/Type\s*/Pages\b")){
 kids.Add(id+" 0 R");d=d.Insert(d.IndexOf("<<",StringComparison.Ordinal)+2," /Parent 2 0 R ");}
 pos.Add(id,dst.Position);Write(dst,id+" 0 obj"+d+body.Substring(split)+"\n");}
 Require(sheets==1,"Плоттер создал неверное число страниц.");}
 pos[1]=dst.Position;Write(dst,"1 0 obj\n<< /Type /Catalog /Pages 2 0 R >>\nendobj\n");
 pos[2]=dst.Position;Write(dst,"2 0 obj\n<< /Type /Pages /Count "+kids.Count+" /Kids ["+string.Join(" ",kids)+"] >>\nendobj\n");
 long x=dst.Position;Write(dst,"xref\n0 "+(last+1)+"\n0000000000 65535 f \n");
 for(int i=1;i<=last;i++)Write(dst,pos.ContainsKey(i)?pos[i].ToString("D10")+" 00000 n \n":"0000000000 00000 f \n");
 Write(dst,"trailer\n<< /Root 1 0 R /Size "+(last+1)+" >>\nstartxref\n"+x+"\n%%EOF\n");dst.Flush(true);}
 }
}
}
