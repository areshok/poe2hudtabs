using System.Runtime.InteropServices.WindowsRuntime;
using System.Text.Json;
using Windows.Globalization;
using Windows.Graphics.Imaging;
using Windows.Media.Ocr;

partial class Scanner {
 readonly Dictionary<string,string> titleCache=new();
 static readonly Dictionary<string,string> names=TitleIndex();
 static string NormalizeTitle(string title)=>new string(title.ToLowerInvariant().Replace('ё','е').Where(char.IsLetterOrDigit).ToArray());
 static Dictionary<string,string> TitleIndex(){
  var map=new Dictionary<string,string>();
  foreach(var pair in Read("names").EnumerateObject()){
   string id="unique:"+pair.Name;
   foreach(string s in new[]{pair.Name,pair.Value.GetString()}){
    var key=NormalizeTitle(s);
    map[key]=map.TryGetValue(key,out var old)&&old!=id?null:id;
   }
  }
  return map;
 }
 static string ResolveTitle(string text){
  string key=NormalizeTitle(text);
  if(names.TryGetValue(key,out var exact))return exact;
  if(key.Length<8)return null;
  string found=null;
  foreach(var (name,id) in names){
   if(id==null||Math.Abs(key.Length-name.Length)>1)continue;
   int i=0;
   while(i<Math.Min(key.Length,name.Length)&&key[i]==name[i])i++;
   if(key[(i+(key.Length>=name.Length?1:0))..]!=name[(i+(name.Length>=key.Length?1:0))..])continue;
   if(found!=null&&id!=found)return null;
   found=id;
  }
  return found;
 }
 readonly List<OcrEngine> engines=new();
 bool checkedLanguages;
 string ReadTitle(byte[] frame,int w,int h,double left,double top,double scale){
  try{
   if(!checkedLanguages){
    checkedLanguages=true;
    foreach(var lang in new[]{"ru-RU","en-US"}){
     var engine=OcrEngine.TryCreateFromLanguage(new Language(lang));
     if(engine!=null)engines.Add(engine);
    }
   }
   if(engines.Count==0)return null;
   var strip=new byte[140*34];
   for(int y=0;y<34;y++)for(int x=0;x<140;x++){
    int u=Round(left+x*scale),v=Round(top+y*scale);
    if(u<0||u>=w||v<0||v>=h)return null;
    strip[140*y+x]=(byte)Math.Clamp((frame[(v*w+u)*4+2]-54)*2,0,255);
   }
   string key=Convert.ToBase64String(strip);
   if(titleCache.TryGetValue(key,out var cached))return cached;
   var data=new byte[640*192];
   Array.Fill(data,(byte)255);
   for(int y=0;y<136;y++)for(int x=0;x<560;x++)data[(y+28)*640+x+40]=(byte)(255-strip[(y/4)*140+x/4]);
   using var image=SoftwareBitmap.CreateCopyFromBuffer(data.AsBuffer(),BitmapPixelFormat.Gray8,640,192);
   string result=null;
   foreach(var engine in engines){
    var read=engine.RecognizeAsync(image).AsTask().WaitAsync(TimeSpan.FromSeconds(2)).GetAwaiter().GetResult();
    result=ResolveTitle(read.Text);
    if(result!=null)break;
   }
   if(titleCache.Count>100)titleCache.Clear();
   return titleCache[key]=result;
  }catch(Exception){return null;} // OCR is optional. Preserve the icon match.
 }
}
