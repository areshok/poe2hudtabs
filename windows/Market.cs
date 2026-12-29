using System.Text.Json;
using System.Net;
record Quote(string Title,double Price,double? High=null);
record Rates(Dictionary<string,Quote> Items,string Warning,DateTime Time);
static class Market{
 static readonly HttpClient client=new(new HttpClientHandler{AutomaticDecompression=DecompressionMethods.All}){BaseAddress=new Uri("https://poe.ninja/poe2/api/"),Timeout=TimeSpan.FromSeconds(18)};
 static async Task<JsonElement> Get(string path){
  using var doc=JsonDocument.Parse(await client.GetStringAsync(path));
  return doc.RootElement.Clone();
 }
 public static async Task<string[]> Leagues(){
  var d=await Get("data/index-state");
  return d.GetProperty("economyLeagues").EnumerateArray().Where(a=>!a.TryGetProperty("isPrivate",out var p)||p.ValueKind!=JsonValueKind.True).Select(a=>a.GetProperty("name").GetString()).Append("Standard").Distinct().ToArray();
 }
 public static readonly string[] Categories=["Currency","Fragments","Breach","Abyss","Ritual","Verisium","Expedition","Essences","Delirium","Forgemarks","Runes","SoulCores","Idols","UniqueTablets","PrecursorTablets","UniqueWeapons","UniqueArmours","UniqueAccessories","UniqueFlasks","UniqueCharms","UniqueJewels","UniqueSanctumRelics"];
 public static Task<Rates> Load(string league,bool fragments,bool abyss)=>Parse(cat=>Get((cat.StartsWith("Unique")||cat=="PrecursorTablets"?"economy/stash/current/item/overview?league=":"economy/exchange/current/overview?league=")+Uri.EscapeDataString(league)+"&type="+cat),fragments,abyss);
 public static async Task<Rates> Parse(Func<string,Task<JsonElement>> source,bool fragments=true,bool abyss=true){
  var rates=new Dictionary<string,Quote>();var missing=new List<string>();
  foreach(var cat in Categories){
   if(!fragments&&(cat=="Fragments"||cat=="Breach"))continue;
   // The fifth socketable page also uses Abyss quotes.
   try{
    var d=await source(cat);
    var primary=d.GetProperty("core").GetProperty("primary").GetString();
    var factor=cat=="Currency"?1:rates[primary].Price;
    if(cat.StartsWith("Unique")&&cat!="UniqueTablets"){
     int count=0;
     foreach(var row in d.GetProperty("lines").EnumerateArray()){
      if(!row.TryGetProperty("primaryValue",out var val)||val.ValueKind!=JsonValueKind.Number||val.GetDouble()<=0)continue;
      string title=row.GetProperty("name").GetString(),key="unique:"+title;
      double price=val.GetDouble()*factor;
      rates[key]=rates.TryGetValue(key,out var old)?new(title,Math.Min(price,old.Price),Math.Max(price,old.High??old.Price)):new(title,price,price);
      count++;
     }
     if(count==0)throw new Exception(cat);
     continue;
    }
    if(cat is "UniqueTablets" or "PrecursorTablets"){
     bool unique=cat=="UniqueTablets";
     var tablets=new Dictionary<string,Quote>();
     foreach(var row in d.GetProperty("lines").EnumerateArray()){
      if(!row.TryGetProperty("primaryValue",out var val)||!val.TryGetDouble(out double amount)||amount<=0)continue;
      if(!unique&&row.GetProperty("variant").GetString() is not ("Normal" or "Magic" or "Rare"))continue;
      double price=amount*factor;
      string key="tablet:"+row.GetProperty(unique?"detailsId":"baseType").GetString();
      string title=row.GetProperty(unique?"name":"baseType").GetString();
      if(unique)tablets[key]=new(title,price);
      else if(tablets.TryGetValue(key,out var old))tablets[key]=new(title,Math.Min(price,old.Price),Math.Max(price,old.High??old.Price));
      else tablets[key]=new(title,price,price);
     }
     if(tablets.Count==0)throw new Exception("Нет цен плиток");
     foreach(var pair in tablets)rates[pair.Key]=pair.Value;
     continue;
    }
    var lines=new Dictionary<string,double>();
    foreach(var row in d.GetProperty("lines").EnumerateArray()){
     if(row.TryGetProperty("primaryValue",out var val)&&val.ValueKind==JsonValueKind.Number&&val.GetDouble()>0)
      lines[row.GetProperty("id").GetString()]=val.GetDouble()*factor;
    }
    if(cat=="Currency")lines[primary]=1;
    var page=new Dictionary<string,Quote>();
    foreach(var item in d.GetProperty("items").EnumerateArray()){
     var id=item.GetProperty("id").GetString();
     if(cat=="Breach"&&id!="breachstone"&&id!="breach-splinter")continue;

     if(lines.TryGetValue(id,out var price))page[id]=new(item.GetProperty("name").GetString(),price);
    }
    if(page.Count==0)throw new Exception("Нет цен");
    foreach(var entry in page)rates[entry.Key]=entry.Value;
   }catch when(cat!="Currency"){missing.Add(cat);}
  }
  return new(rates,missing.Count>0?"Нет данных: "+string.Join(", ",missing):"",DateTime.Now);
 }
}

sealed class PriceHistory{
 static readonly TimeSpan Lifetime=TimeSpan.FromHours(12);
 readonly Dictionary<string,DateTimeOffset> retryAfter=new();
 public DateTimeOffset Next(string key,string file,DateTimeOffset now){
  if(retryAfter.TryGetValue(key,out var retry)&&retry>now)return retry;
  if(!Cache.TryGetValue(key,out var rates)||rates.Items.Count==0||!File.Exists(file))return now;
  var stamp=new DateTimeOffset(rates.Time.ToUniversalTime());
  var modified=new DateTimeOffset(File.GetLastWriteTimeUtc(file));
  if(modified<stamp)stamp=modified;
  return stamp>now?now:stamp+Lifetime;
 }
 public void Failed(string key)=>retryAfter[key]=DateTimeOffset.UtcNow+Lifetime;
 public void Loaded(string key,Rates rates){
  Cache[key]=rates;
  retryAfter.Remove(key);
 }
 public Dictionary<string,Rates> Cache {get;set;}=new();
 public static PriceHistory Read(string file){
  try{
   var v=JsonSerializer.Deserialize<PriceHistory>(File.ReadAllText(file));
   if(v?.Cache!=null&&v.Cache.Values.All(r=>r?.Items!=null))return v;
  }catch{}
  return new();
 }
 public void Write(string file){
  Directory.CreateDirectory(Path.GetDirectoryName(file));
  File.WriteAllText(file+".tmp",JsonSerializer.Serialize(this));
  File.Move(file+".tmp",file,true);
 }
}

static class PriceLabel{
 public static string Range(double low,double high,string unit){
  string first=Format(low,unit),last=Format(high,unit);
  return first==last?first:first.Split(' ')[0]+"–"+last;
 }
 public static string Format(double value,string unit)=>
  value<0.01?"0":value.ToString("0.###",System.Globalization.CultureInfo.InvariantCulture)+" "+unit;
}
