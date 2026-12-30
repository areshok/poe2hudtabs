using System.Diagnostics;
using System.Net;
using System.Security.Cryptography;
using System.Text.Json;
using System.Text.RegularExpressions;

static class Updater {
 const string Repo="areshok/poe2hudtabs";
 static readonly HttpClient Client=new(){Timeout=TimeSpan.FromSeconds(60),MaxResponseContentBufferSize=160*1024*1024};
 static Updater(){Client.DefaultRequestHeaders.UserAgent.ParseAdd("PoE2HUD/1.15");}
 public static readonly Version Current=Version.Parse(typeof(Updater).Assembly.GetName().Version.ToString(3));
 // The HTTP timeout covers headers only. Each successful read resets the idle timer.
 static async Task Download(string url,string temp,long size,Action<string> progress){
  if(size<=0||size>160L*1024*1024)throw new InvalidDataException("Некорректный размер обновления");
  var buffer=new byte[128*1024];
  for(int attempt=1;attempt<=3;attempt++){
   try{
    long offset=File.Exists(temp)?new FileInfo(temp).Length:0;
    using var req=new HttpRequestMessage(HttpMethod.Get,url);
    if(offset>0)req.Headers.Range=new System.Net.Http.Headers.RangeHeaderValue(offset,null);
    using var response=await Client.SendAsync(req,HttpCompletionOption.ResponseHeadersRead);
    response.EnsureSuccessStatusCode();
    if(response.StatusCode==HttpStatusCode.PartialContent){
     var range=response.Content.Headers.ContentRange;
     if(range?.From!=offset||range.Length!=size)throw new InvalidDataException("Некорректный диапазон загрузки");
    }else offset=0;
    await using var input=await response.Content.ReadAsStreamAsync();
    await using var output=new FileStream(temp,offset==0?FileMode.Create:FileMode.Append,FileAccess.Write,FileShare.None,buffer.Length,true);
    using var idle=new CancellationTokenSource();
    int last=-1;
    while(offset<size){
     idle.CancelAfter(TimeSpan.FromSeconds(90));
     int read=await input.ReadAsync(buffer.AsMemory(),idle.Token);
     if(read==0)throw new EndOfStreamException();
     if(offset+read>size)throw new InvalidDataException("Превышен размер файла");
     await output.WriteAsync(buffer.AsMemory(0,read));
     offset+=read;
     int percent=(int)(offset*100/size);
     if(percent!=last){last=percent;progress($"Загрузка {percent}% · попытка {attempt}/3");}
    }
    return;
   }catch(Exception e) when(e is OperationCanceledException or HttpRequestException or EndOfStreamException){
    if(attempt==3)throw new IOException("Не удалось скачать обновление после трёх попыток. Проверьте соединение с GitHub.",e);
    progress("Повторное подключение к GitHub…");
    await Task.Delay(1500*attempt);
   }
  }
 }
 public static async Task<string> Check(Func<bool> enabled,Action<string> progress){
  using var reply=await Client.GetAsync($"https://api.github.com/repos/{Repo}/releases/latest");
  if(reply.StatusCode==HttpStatusCode.NotFound)return "Релиз ещё не опубликован";
  reply.EnsureSuccessStatusCode();
  using var json=JsonDocument.Parse(await reply.Content.ReadAsStreamAsync());
  var root=json.RootElement;
  string tag=root.GetProperty("tag_name").GetString();
  if(!Regex.IsMatch(tag,@"^v[0-9]+\.[0-9]+\.[0-9]+$"))throw new InvalidDataException("Неизвестный формат версии");
  var version=Version.Parse(tag[1..]);
  if(version<=Current)return $"Установлена актуальная версия {Current}";
  string name="PoE2HUD.exe";
  var asset=root.GetProperty("assets").EnumerateArray().Single(a=>a.GetProperty("name").GetString()==name);
  string path=Environment.ProcessPath, temp=path+"."+Guid.NewGuid()+".tmp", backup=path+".previous";
  try{
   await Download($"https://github.com/{Repo}/releases/download/{tag}/{name}",temp,asset.GetProperty("size").GetInt64(),progress);
   using(var file=File.OpenRead(temp)){
    string digest="sha256:"+Convert.ToHexString(await SHA256.HashDataAsync(file)).ToLowerInvariant();
    if(asset.GetProperty("digest").GetString()!=digest)throw new InvalidDataException("Ошибка SHA-256");
   }
   var info=FileVersionInfo.GetVersionInfo(temp);
   if(new Version(info.FileMajorPart,info.FileMinorPart,info.FileBuildPart)!=version)throw new InvalidDataException("Версия файла не совпадает");
   if(!enabled())return "Обновление отменено";
   // Windows allows a running image to be renamed within its directory.
   File.Move(path,backup,true);
   try{
    File.Move(temp,path);
    if(Process.Start(new ProcessStartInfo(path){ArgumentList={"--updated",Environment.ProcessId.ToString()}})==null)
     throw new IOException("Не удалось запустить обновление");
   }catch{File.Move(backup,path,true);throw;}
   Application.Exit();
   return "Перезапуск…";
  }finally{if(File.Exists(temp))File.Delete(temp);}
 }
}
