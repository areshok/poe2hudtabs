using System.Text.Json;
static void Check(bool value){if(!value)throw new Exception("Tablet test failed");}
var prices=await Market.Parse(cat=>Task.FromResult(JsonDocument.Parse(cat switch {
 "Currency"=>"""{"core":{"primary":"divine"},"lines":[],"items":[{"name":"Divine","id":"divine"}]}""",
 "UniqueWeapons"=>"""{"core":{"primary":"divine"},"lines":[{"name":"Sword","primaryValue":2},{"name":"Sword","primaryValue":5}]}""",
 "UniqueTablets"=>"""{"core":{"primary":"divine"},"lines":[{"name":"Example","detailsId":"test","primaryValue":1.5}]}""",
 "PrecursorTablets"=>"""{"core":{"primary":"divine"},"lines":[{"baseType":"Example Tablet","primaryValue":0.2,"variant":"Rare"},{"baseType":"Example Tablet","primaryValue":0.1,"variant":"Normal"}]}""",
 _=>"{}"}).RootElement));
Check(prices.Items["tablet:test"].Price==1.5);
Check(prices.Items["tablet:Example Tablet"]==new Quote("Example Tablet",.1,.2));
Check(prices.Items["unique:Sword"]==new Quote("Sword",2,5));
var scanner=new Scanner();
foreach(string arg in args){
 var spec=arg.Split(',');
 string path=spec[0];
 var raw=File.ReadAllBytes(path);
 int i=Array.IndexOf(raw,(byte)10);
 var wh=System.Text.Encoding.ASCII.GetString(raw,0,i).Split(' ').Select(int.Parse).ToArray();
 var pixels=raw[(i+1)..];
 for(int j=0;j<pixels.Length;j+=4)(pixels[j],pixels[j+2])=(pixels[j+2],pixels[j]);
 var result=scanner.Scan(pixels,wh[0],wh[1],false,false,1000,out _);
 if(spec.Length==2&&spec[1]=="ess"){
  Check(result?.Name=="Сущности");
  if(path.Contains("f64d"))Check(result.Items.Any(i=>i.Id=="greater-essence-of-the-body"&&i.Count==25));
  else foreach(var (id,n) in new[]{("essence-of-thawing",1),("greater-essence-of-abrasion",20),("essence-of-delirium",1)})
   Check(result.Items.Any(i=>i.Id==id&&i.Count==n));
  continue;
 }
 Console.WriteLine($"{result?.Name}: {result?.Items.Count}, unknown {result?.Items.Count(i=>i.Id=="?")}");
 if(spec.Length==3&&spec[1]=="collection"){
  Check(result.Collection&&result.Items.Select(i=>i.Id).SequenceEqual(spec[2].Split('|').Select(k=>"unique:"+k)));
  continue;
 }
 if(spec.Length==2&&spec[1]=="quadOrbs"){
  Check(result.Name=="24×24");
  foreach(var (id,n) in new[]{("chaos",1),("exalted",20),("alch",20)})
   Check(result.Items.Any(r=>r.Id==id&&r.Count==n));
  continue;
 }
 if(spec.Length==4){Check(result.Items.Count==int.Parse(spec[2])&&result.Items.All(i=>i.Id.EndsWith("-reliquary-key")&&i.Count==1)&&result.Items.Select(i=>i.Id).Distinct().Count()==int.Parse(spec[3]));continue;}
 if(spec.Length==3){
  Check(result?.Name==spec[1]&&result.Items.Count==int.Parse(spec[2]));
  Check(result.Items.Where(i=>i.Id.StartsWith("unique:")).All(i=>i.Count==1));
  continue;
 }
 Check(result.Items.All(i=>i.Count==1&&i.Id!="?"));
}
Console.WriteLine("Tablet tests passed");
