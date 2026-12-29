var file=Path.Combine(Path.GetTempPath(),Guid.NewGuid()+".json");
var now=DateTimeOffset.UtcNow;
const string key="Standard|True|True";
bool Due(PriceHistory h,string k=key)=>h.Next(k,file,now)<=now;
void Check(bool ok){if(!ok)throw new Exception("Cache test failed");}
try{
 var h=PriceHistory.Read(file);
 Check(Due(h));
 var rates=new Rates(new(){{"chaos",new("Chaos",1)}},"",now.LocalDateTime);
 h.Loaded(key,rates);
 h.Write(file);
 h=PriceHistory.Read(file);
 Check(!Due(h)&&Due(h,"Test"));
 File.SetLastWriteTimeUtc(file,now.AddHours(-13).UtcDateTime);
 Check(Due(h));
 h.Loaded(key,rates with{Time=now.AddHours(-13).LocalDateTime});
 h.Write(file);
 Check(Due(h));
 h.Failed(key);
 Check(!Due(h)&&Due(PriceHistory.Read(file)));
 File.WriteAllText(file,"broken");
 Check(Due(PriceHistory.Read(file)));
 Console.WriteLine("Price cache tests passed");
}finally{File.Delete(file);}
Check(PriceLabel.Format(0.009,"Div")=="0");
Check(PriceLabel.Format(0.01,"Div")=="0.01 Div");
Check(PriceLabel.Format(0.009+0.009,"Div")=="0.018 Div");
Check(PriceLabel.Format(0.0208,"Div")=="0.021 Div");
Check(PriceLabel.Format(0.0441,"Div")=="0.044 Div");
Check(PriceLabel.Format(0.0825,"Div")=="0.083 Div");
Check(PriceLabel.Format(0.1599,"Div")=="0.16 Div");
Check(PriceLabel.Format(12.3456,"Div")=="12.346 Div");
Check(PriceLabel.Format(0.9999,"Div")=="1 Div");
