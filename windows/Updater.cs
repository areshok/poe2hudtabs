using System.Diagnostics;
using System.Net;
using System.Security.Cryptography;
using System.Text.Json;
using System.Text.RegularExpressions;

static class Updater {
 const string Repo="areshok/poe2hudtabs";
 static readonly HttpClient Client=new(){Timeout=TimeSpan.FromMinutes(3),MaxResponseContentBufferSize=160*1024*1024};
 static Updater(){Client.DefaultRequestHeaders.UserAgent.ParseAdd("PoE2HUD/1.15");}
 public static readonly Version Current=Version.Parse(typeof(Updater).Assembly.GetName().Version.ToString(3));
 public static async Task<string> Check(Func<bool> enabled){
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
  var bytes=await Client.GetByteArrayAsync($"https://github.com/{Repo}/releases/download/{tag}/{name}");
  string digest="sha256:"+Convert.ToHexString(SHA256.HashData(bytes)).ToLowerInvariant();
  if(asset.GetProperty("digest").GetString()!=digest)throw new InvalidDataException("Ошибка SHA-256");
  string path=Environment.ProcessPath, temp=path+"."+Guid.NewGuid()+".tmp", backup=path+".previous";
  try{
   await File.WriteAllBytesAsync(temp,bytes);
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
