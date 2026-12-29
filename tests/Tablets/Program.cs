using System.Text.Json;
static void Check(bool value){if(!value)throw new Exception("Tablet test failed");}
var prices=await Market.Parse(cat=>Task.FromResult(JsonDocument.Parse(cat switch {
 "Currency"=>"""{"core":{"primary":"divine"},"lines":[],"items":[{"name":"Divine","id":"divine"}]}""",
 "UniqueTablets"=>"""{"core":{"primary":"divine"},"lines":[{"name":"Example","detailsId":"test","primaryValue":1.5}]}""",
 "PrecursorTablets"=>"""{"core":{"primary":"divine"},"lines":[{"baseType":"Example Tablet","primaryValue":0.2,"variant":"Rare"},{"baseType":"Example Tablet","primaryValue":0.1,"variant":"Normal"}]}""",
 _=>"{}"}).RootElement));
Check(prices.Items["tablet:test"].Price==1.5);
Check(prices.Items["tablet:Example Tablet"]==new Quote("Example Tablet",.1,.2));
var scanner=new Scanner();
foreach(string path in args){
 var raw=File.ReadAllBytes(path);
 int i=Array.IndexOf(raw,(byte)10);
 var wh=System.Text.Encoding.ASCII.GetString(raw,0,i).Split(' ').Select(int.Parse).ToArray();
 var pixels=raw[(i+1)..];
 for(int j=0;j<pixels.Length;j+=4)(pixels[j],pixels[j+2])=(pixels[j+2],pixels[j]);
 var result=scanner.Scan(pixels,wh[0],wh[1],false,false,1000,out _);
 Console.WriteLine($"{result?.Name}: {result?.Items.Count}, unknown {result?.Items.Count(i=>i.Id=="?")}");
 Check(result.Items.All(i=>i.Count==1&&i.Id!="?"));
}
Console.WriteLine("Tablet tests passed");
