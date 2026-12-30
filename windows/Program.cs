using System.Text.Json;
using System.Globalization;
record Config{
 public bool AutoUpdate {get;set;}=true;
 public string League {get;set;}="Standard";
 public string[] Leagues {get;set;}=["Standard"];
 public int Unit {get;set;}
 public bool Fragments {get;set;}=true;
 public bool Abyss {get;set;}=true;
 public bool Startup {get;set;}=true;
 public string[] Hotkeys {get;set;}=["Ctrl + Alt + O","Ctrl + Alt + R","Ctrl + Alt + P"];
}
partial class Settings:Form{
 readonly string file=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"PoE2HUD","settings.json");
 Config cfg=new();
 readonly Scanner scanner=new();
 readonly PriceHistory history;
 string CacheKey=>cfg.League+"|"+cfg.Fragments+"|"+cfg.Abyss;
 string RateFile=>Path.Combine(Path.GetDirectoryName(file),"prices.json");
 readonly System.Windows.Forms.Timer priceTimer=new(){Interval=15000};
 void StoreRates(){
  try{history.Write(RateFile);}catch{history.Failed(CacheKey);feedback.Text="Не удалось записать кэш цен в LocalAppData.";}
 }
 async Task CheckSchedule(){
  if(!busy&&!IsDisposed&&cfg.Startup&&history.Next(CacheKey,RateFile,DateTimeOffset.UtcNow)<=DateTimeOffset.UtcNow)await RefreshPrices();
 }
 readonly ComboBox league=new(),unit=new();
 readonly CheckBox startup=new(),fragments=new(),abyss=new();
 readonly Label game=new(),market=new(),feedback=new(),summary=new();
 readonly TextBox[] boxes=[new(),new(),new()];
 readonly Button load=new(),changeUnit=new(),scanBar=new();
 readonly ToolTip hints=new();
 readonly PricesLayer layer=new();
 readonly Layer probe=new(true);
 readonly Label diagnostic=new();
 long testEnd,manualEnd;
 bool manualKey;
 string lastResult="Игра пока не обнаружена.";
 readonly Layer bar=new(false),details=new(false);
 readonly Label detailTitle=new(),detailTime=new();
 readonly Label[] top=Enumerable.Range(0,6).Select(_=>new Label()).ToArray();
 bool expanded;
 Rectangle detailRect;
 void ShowDetails(){
  if(!expanded||!bar.Visible){details.Hide();return;}
  details.Bounds=detailRect;
  if(!details.Visible)details.Show();
  Desktop.Place(details,detailRect);
 }
 readonly System.Windows.Forms.Timer clock=new(){Interval=200};
 readonly string[] units=["divine","exalted","chaos"],shortNames=["Div","Ex","C"];
 bool init=true,busy,enabled=true,scanning,force=true;
 int revision,downloads;
 long next;
 (IntPtr id,Rectangle box) active;
 readonly Color gold=Color.FromArgb(238,199,131),dim=Color.FromArgb(178,194,201);
 static readonly Color dark=Color.FromArgb(19,25,30);
 T Add<T>(T c,int x,int y,int w,int h,string text="",Control parent=null) where T:Control{
  c.Bounds=new Rectangle(x,y,w,h);c.Text=text;c.ForeColor=Color.WhiteSmoke;c.BackColor=dark;
  if(c is Label label){label.TextAlign=ContentAlignment.MiddleLeft;label.BackColor=Color.Transparent;}
  if(c is ComboBox cb){cb.DropDownStyle=ComboBoxStyle.DropDownList;cb.FlatStyle=FlatStyle.Flat;cb.BackColor=Color.FromArgb(44,55,61);}
  if(c is Button b){b.FlatStyle=FlatStyle.Flat;b.FlatAppearance.BorderSize=0;b.BackColor=Color.FromArgb(52,68,74);b.Cursor=Cursors.Hand;}
  (parent??this).Controls.Add(c);return c;
 }
 void Heading(int y,string title){var l=Add(new Label(),26,y,555,26,title);l.ForeColor=gold;l.Font=new Font(Font,FontStyle.Bold);}
 readonly System.Windows.Forms.Timer updates=new(){Interval=43200000};
 readonly Button update=new();
 readonly Label updateState=new();
 async Task CheckUpdate(bool manual){
  if(IsDisposed||!update.Enabled||(!manual&&!cfg.AutoUpdate))return;
  update.Enabled=false;updateState.Text="Проверяю GitHub…";
  try{updateState.Text=await Updater.Check(()=>!IsDisposed&&(manual||cfg.AutoUpdate),text=>{if(!IsDisposed)updateState.Text=text;});}
  catch(Exception e){updateState.Text="Не удалось обновить приложение";hints.SetToolTip(updateState,e.Message);
   if(manual&&!IsDisposed)MessageBox.Show(this,e.Message,"Обновление PoE2HUD");}
  finally{if(!IsDisposed)update.Enabled=true;}
 }
 public Settings(){
  history=PriceHistory.Read(RateFile);
  try{cfg=JsonSerializer.Deserialize<Config>(File.ReadAllText(file))??new();if(cfg.Hotkeys?.Length!=3||cfg.Leagues==null)cfg=new();}catch{}
  Text="PoE 2  •  Оценка тайника  " + Updater.Current;BackColor=dark;Font=new Font("Segoe UI",10);StartPosition=FormStartPosition.CenterScreen;
  AutoScaleMode=AutoScaleMode.Dpi;AutoScaleDimensions=new SizeF(96,96);ClientSize=new Size(604,754);FormBorderStyle=FormBorderStyle.FixedSingle;MaximizeBox=false;
  Add(new Label(),24,16,315,37,"Оценка тайника   /   PoE 2").Font=new Font("Segoe UI Semibold",17);
  Add(new Button(),344,16,233,37,"Тест оверлея · 15 секунд").Click+=(s,e)=>{testEnd=Environment.TickCount64+15000;force=true;};
  Add(update,26,696,207,36,"Проверить обновления").Click+=async(s,e)=>await CheckUpdate(true);
  var autoUpdate=Add(new CheckBox(),247,687,324,26,"Обновлять программу автоматически");
  autoUpdate.Checked=cfg.AutoUpdate;
  autoUpdate.CheckedChanged+=(s,e)=>{cfg.AutoUpdate=autoUpdate.Checked;Save();};
  Add(updateState,247,714,334,30,"Версия "+Updater.Current).ForeColor=dim;
  updates.Tick+=async(s,e)=>await CheckUpdate(false);
  Shown+=(s,e)=>{updates.Start();_=CheckUpdate(false);};
  SetupTray(autoUpdate);
  FormClosing+=(s,e)=>{if(!e.Cancel)updates.Dispose();};
  Add(game,26,53,554,26,"Ожидание игры…").ForeColor=dim;
  Add(diagnostic,26,79,554,26,lastResult).ForeColor=gold;
  probe.Size=new Size(500,62);probe.BackColor=Color.FromArgb(21,51,60);
  var stamp=Add(new Label(),4,3,492,56,"PoE 2 HUD   •   Тест поверх окон",probe);stamp.TextAlign=ContentAlignment.MiddleCenter;
  stamp.Font=new Font("Segoe UI",13,FontStyle.Bold);
  Heading(111,"ЦЕНЫ   /   poe.ninja");
  Add(new Label(),26,145,320,24,"Лига");Add(new Label(),400,145,165,24,"Показывать в");
  Add(league,26,171,354,32);Add(unit,400,171,177,32);
  unit.Items.AddRange(["Divine Orb","Exalted Orb","Chaos Orb"]);unit.SelectedIndex=Math.Clamp(cfg.Unit,0,2);
  SetLeagues(cfg.Leagues);
  Add(new Label(),26,210,182,32,"Доп. разделы").ForeColor=dim;
  Add(fragments,214,211,175,32,"Фрагменты");fragments.Checked=cfg.Fragments;
  Add(abyss,400,211,176,32,"Бездна");abyss.Checked=cfg.Abyss;
  fragments.CheckedChanged+=(s,e)=>ChangeSources();
  abyss.CheckedChanged+=(s,e)=>ChangeSources();
  Add(new Label(),26,237,550,21,"Валюта, Ритуал, Экспедиция, Сущности, Делириум, Руны").ForeColor=dim;
  Add(startup,26,260,304,34,"Автообновление раз в 12 часов");startup.Checked=cfg.Startup;
  Add(load,339,257,238,38,"Обновить цены с poe.ninja");load.BackColor=gold;load.ForeColor=dark;
  Add(market,26,300,552,48,"Цены ещё не загружены").ForeColor=dim;
  Heading(356,"ГОРЯЧИЕ КЛАВИШИ");
  string[] names=["Показать или скрыть оверлей","Пересчитать стаки без сети","Загрузить курсы с poe.ninja"];
  for(int i=0;i<3;i++){
   Add(new Label(),26,394+i*41,300,30,names[i]);
   var box=Add(boxes[i],338,396+i*41,239,30,cfg.Hotkeys[i]);
   box.BackColor=Color.FromArgb(44,55,61);box.ReadOnly=true;box.ShortcutsEnabled=false;box.KeyDown+=Record;
  }
  Add(new Label(),26,518,552,27,"Стаки — раз в минуту. Курсы — раз в 12 часов или вручную.").ForeColor=dim;
  Add(new Button(),26,557,220,38,"Сохранить сочетания").Click+=(s,e)=>ApplyKeys();
  Add(new Button(),260,557,317,38,"Скрыть оверлей").Click+=(s,e)=>Toggle();
  Add(feedback,26,599,550,44).ForeColor=gold;
  Add(new Button(),26,649,551,36,"Закрепить сетку валют на 30 секунд   ·   Ctrl + Alt + F8").Click+=(s,e)=>Manual();
  Add(summary,8,2,252,32,"",bar).ForeColor=gold;
  Add(changeUnit,262,2,98,32,"⇄ "+shortNames[unit.SelectedIndex],bar).Click+=(s,e)=>unit.SelectedIndex=(unit.SelectedIndex+1)%3;
  Add(scanBar,362,2,102,32,"↻ Стаки",bar).Click+=(s,e)=>{force=true;next=0;};
  Add(new Button(),466,2,102,32,"Сводка",bar).Click+=(s,e)=>{expanded=!expanded;ShowDetails();};
  Add(detailTitle,14,8,333,32,"",details).ForeColor=gold;
  Add(new Button(),350,7,32,32,"×",details).Click+=(s,e)=>{expanded=false;ShowDetails();};
  Add(new Label(),14,44,355,25,"Дорогие стаки    ·    0 — меньше 0,01",details).ForeColor=dim;
  for(int i=0;i<top.Length;i++)Add(top[i],14,72+i*30,366,29,"",details).AutoEllipsis=true;
  Add(detailTime,14,258,365,31,"",details).ForeColor=gold;
  hints.SetToolTip(scanBar,"Пересчитать сейчас без интернета. Автоматически раз в минуту.");
  hints.SetToolTip(load,"Загрузить курсы с poe.ninja и пересчитать итог");
  hints.SetToolTip(changeUnit,"Сменить валюту оценки");
  load.Click+=async(s,e)=>await RefreshPrices();
  startup.CheckedChanged+=async(s,e)=>{cfg.Startup=startup.Checked;Save();PriceStatus();await CheckSchedule();};
  league.SelectedIndexChanged+=(s,e)=>{if(!init&&league.SelectedItem is string name){cfg.League=name;Save();InvalidatePrices();PriceStatus();}};
  unit.SelectedIndexChanged+=(s,e)=>{cfg.Unit=unit.SelectedIndex;changeUnit.Text="⇄ "+shortNames[cfg.Unit];Save();InvalidatePrices();};
  priceTimer.Tick+=async(s,e)=>await CheckSchedule();
  clock.Tick+=(s,e)=>TickScan();
  Shown+=async(s,e)=>{init=false;ApplyKeys();manualKey=Desktop.RegisterHotKey(Handle,105,0x4003,(uint)Keys.F8);if(!manualKey)feedback.Text="Ctrl + Alt + F8 занято. Используйте кнопку закрепления.";clock.Start();PriceStatus();priceTimer.Start();await CheckSchedule();};
  FormClosing+=(s,e)=>{if(e.Cancel)return;priceTimer.Stop();clock.Stop();Desktop.UnregisterHotKey(Handle,105);Unbind();probe.Close();layer.Close();bar.Close();details.Close();};
 }
 void SetLeagues(string[] list){
  bool save=init;init=true;
  cfg.Leagues=list.Append("Standard").Distinct().ToArray();
  if(!cfg.Leagues.Contains(cfg.League))cfg.League="Standard";
  league.Items.Clear();league.Items.AddRange(cfg.Leagues);league.SelectedItem=cfg.League;
  init=save;
 }
 void Save(){
  try{Directory.CreateDirectory(Path.GetDirectoryName(file));File.WriteAllText(file+".tmp",JsonSerializer.Serialize(cfg));File.Move(file+".tmp",file,true);}
  catch{feedback.Text="Не удалось сохранить настройки в LocalAppData.";}
 }
 void Record(object sender,KeyEventArgs e){
  e.SuppressKeyPress=true;
  if(e.KeyCode is Keys.Menu or Keys.ControlKey or Keys.ShiftKey)return;
  if(!(e.Alt||e.Control)||!(e.KeyCode is >=Keys.A and <=Keys.Z or >=Keys.F1 and <=Keys.F12 or >=Keys.D0 and <=Keys.D9)){
   feedback.Text="Используйте Ctrl или Alt с буквой, цифрой либо F1–F12.";return;
  }
  ((TextBox)sender).Text=(e.Control?"Ctrl + ":"")+(e.Alt?"Alt + ":"")+(e.Shift?"Shift + ":"")+e.KeyCode;
 }
 void Unbind(){for(int i=0;i<3;i++)Desktop.UnregisterHotKey(Handle,101+i);}
 int Bind(string[] keys){
  for(int i=0;i<3;i++){
   string s=keys[i]??"";
   uint mods=(uint)((s.Contains("Ctrl")?2:0)|(s.Contains("Alt")?1:0)|(s.Contains("Shift")?4:0));
   if(mods==0||!Enum.TryParse<Keys>(s.Split(' ').Last(),out var key)||!Desktop.RegisterHotKey(Handle,101+i,mods|0x4000,(uint)key))return i;
  }
  return -1;
 }
 void ApplyKeys(){
  var keys=boxes.Select(b=>b.Text).ToArray();
  if(keys.Distinct().Count()!=3){feedback.Text="Назначьте три разных сочетания.";return;}
  Unbind();int fail=Bind(keys);
  if(fail>=0){
   Unbind();int old=Bind(cfg.Hotkeys);
   feedback.Text=keys[fail]+" недоступно. "+(old<0?"Действуют прежние сочетания.":"Выберите другое сочетание.");
   if(old>=0){
    Unbind();
    for(int j=0;j<3;j++){
     string k=cfg.Hotkeys[j];if(string.IsNullOrEmpty(k))continue;
     uint mods=(uint)((k.Contains("Ctrl")?2:0)|(k.Contains("Alt")?1:0)|(k.Contains("Shift")?4:0));
     if(mods!=0&&Enum.TryParse<Keys>(k.Split(' ').Last(),out var vk))Desktop.RegisterHotKey(Handle,101+j,mods|0x4000,(uint)vk);
    }
   }
   return;
  }
  cfg.Hotkeys=keys;feedback.Text="Горячие клавиши активны. Настройки сохраняются на этом ПК.";Save();
 }
 void Manual(){
  if(!enabled)Toggle();
  manualEnd=manualEnd>Environment.TickCount64?0:Environment.TickCount64+30000;
  InvalidatePrices();
  feedback.Text=manualEnd>0?"Сетка закреплена на 30 с. Перейдите на валютную вкладку.":"Автоматический поиск включён.";
 }
 protected override void WndProc(ref Message m){
  if(m.Msg==0x312){
   switch(m.WParam.ToInt32()){
    case 105:Manual();break;
    case 101:Toggle();break;
    case 102:if(!enabled)Toggle();force=true;break;
    case 103:_=RefreshPrices();break;
   }
  }
  base.WndProc(ref m);
 }
 void HideLayers(){layer.Hide();bar.Hide();details.Hide();}
 void InvalidatePrices(){revision++;force=true;HideLayers();}
 void Toggle(){
  enabled=!enabled;InvalidatePrices();
  Controls.OfType<Button>().First(b=>b.Text.EndsWith("оверлей")).Text=enabled?"Скрыть оверлей":"Показать оверлей";
 }
 void ChangeSources(){
  cfg.Fragments=fragments.Checked;cfg.Abyss=abyss.Checked;
  Save();InvalidatePrices();PriceStatus();
 }
 void PriceStatus(){
  var schedule=cfg.Startup?$"Авто · {history.Next(CacheKey,RateFile,DateTimeOffset.UtcNow).LocalDateTime:dd.MM HH:mm}":"Вручную";
  market.Text=history.Cache.TryGetValue(CacheKey,out var r)?$"{r.Time:HH:mm:ss}   ·   {r.Items.Count} цен · загрузок: {downloads} · {schedule}\n{r.Warning}":"Для этой лиги нажмите «Обновить цены с poe.ninja».";
 }
 async Task RefreshPrices(){
  if(busy||IsDisposed)return;
  downloads++;busy=true;fragments.Enabled=abyss.Enabled=league.Enabled=load.Enabled=false;market.Text="Загружаю список лиг и цены…";
  try{
   var names=await Market.Leagues();if(IsDisposed)return;
   string oldLeague=cfg.League;SetLeagues(names);Save();if(oldLeague!=cfg.League)InvalidatePrices();
   var prices=await Market.Load(cfg.League,cfg.Fragments,cfg.Abyss);if(IsDisposed)return;
   history.Loaded(CacheKey,prices);StoreRates();PriceStatus();revision++;force=true;
  }catch(Exception e){
   history.Failed(CacheKey);
   if(!IsDisposed)market.Text="Ошибка poe.ninja. "+(history.Cache.TryGetValue(CacheKey,out var old)?$"Курсы на {old.Time:HH:mm:ss} сохранены.":"Нет данных.")+"\n"+e.Message;
  }finally{busy=false;if(!IsDisposed){fragments.Enabled=abyss.Enabled=league.Enabled=load.Enabled=true;}}
 }
 async void TickScan(){
  if(manualEnd!=0&&manualEnd<=Environment.TickCount64){manualEnd=0;InvalidatePrices();feedback.Text="Автоматический поиск включён.";}
  var current=Desktop.Game();
  if(testEnd>Environment.TickCount64){
   var screen=Desktop.ForegroundDisplay();
   probe.Location=new Point(screen.Left+(screen.Width-probe.Width)/2,screen.Top+60);
   if(!probe.Visible)probe.Show();
   Desktop.Raise(probe);
  }else if(probe.Visible)probe.Hide();
  diagnostic.Text=lastResult;
  if(current!=active){active=current;InvalidatePrices();}
  if(!enabled||active.id==IntPtr.Zero){
   HideLayers();game.Text=enabled?"Перейдите в PoE 2 и откройте тайник на 5 секунд.":"Оверлей выключен.";return;
  }
  if(scanning||(!force&&Environment.TickCount64<next))return;
  bool requested=force||!layer.Visible;bool reused=false;
  scanning=true;force=false;var ticket=revision;var target=active;
  bool black=false;
  try{
   var box=target.box;
   bool manual=manualEnd>Environment.TickCount64;
   var display=Screen.FromHandle(target.id).DeviceName.Split('\\').Last();
   string prefix=$"{display} · {box.Width}×{box.Height} · ";
   if(requested)lastResult=prefix+"Игра найдена, проверяю кадр…";
   var result=await Task.Run(()=>{
    if(Desktop.Game()!=target)return null;
    var buffer=Desktop.Capture(box);
    if(Desktop.Game()!=target)return null;
    int light=0;
    for(int i=0;i<buffer.Length-3;i+=4*137)if(buffer[i]>18||buffer[i+1]>18||buffer[i+2]>18)light++;
    black=light<10;
    return black&&!manual?null:scanner.Scan(buffer,box.Width,box.Height,manual,requested,Environment.TickCount64,out reused);
   });
   if(IsDisposed||revision!=ticket||Desktop.Game()!=target)return;
   if(result==null||(result.Name=="Фрагменты"&&!cfg.Fragments)||(result.Name=="Бездна"&&!cfg.Abyss)){HideLayers();lastResult=prefix+(black?"Чёрный кадр. Включите режим без рамок.":result!=null?"Раздел выключен в настройках.":"Кадр получен, тайник не распознан.");return;}
   if(reused&&layer.Visible&&bar.Visible)return;
   ShowStash(result,box);
   lastResult=prefix+(black?"Чёрный кадр":manual?"Ручная сетка · "+summary.Text:summary.Text);
  }catch(Exception ex){if(!IsDisposed){HideLayers();lastResult="Ошибка захвата: "+ex.Message;}}
  finally{next=Environment.TickCount64+900;scanning=false;}
 }
 bool tabletLayer;
 void ShowStash(Stash stash,Rectangle box){
  history.Cache.TryGetValue(CacheKey,out var rates);
  var denominator=rates?.Items.GetValueOrDefault(units[unit.SelectedIndex])?.Price??0;
  string suffix=shortNames[unit.SelectedIndex];
  int unknown=0,missingId=0,missingCount=0,missingRate=0;double sum=0,upper=0;var updated=new List<(Item item,string value)>();
  var occupied=stash.Items.Where(i=>!i.Empty).ToList();
  foreach(var i in occupied){
   string text="?";
   if(i.Count.HasValue&&denominator>0&&rates.Items.TryGetValue(i.Id,out var q)){
    double amount=i.Count.Value*q.Price/denominator;
    double high=i.Count.Value*(q.High??q.Price)/denominator;
    text=PriceLabel.Range(amount,high,suffix);sum+=amount;upper+=high;
   }else{unknown++;if(i.Id=="?")missingId++;else if(i.Count==null)missingCount++;else missingRate++;}
   updated.Add((i,text));
  }
  var total=denominator<=0?"Нет цен":unknown>0&&unknown==occupied.Count?"Нет оценки":(unknown>0?"часть ":"")+(upper==sum?PriceLabel.Format(sum,suffix):PriceLabel.Range(sum,upper,suffix));
  summary.AutoEllipsis=true;
  summary.Text=stash.Collection?stash.Name:stash.IsTablet?$"{stash.Name} · {occupied.Count} шт. · ? {unknown}\n{total}":$"{(manualEnd>0?"Тест":stash.Name)}   ·   {occupied.Count}   ·   ? {unknown}   ·   {total}";
  game.Text=summary.Text.Replace("\n"," · ");
  if(stash.IsTablet)feedback.Text="За плитку · диапазон цен по редкостям";
  else feedback.Text=$"Пропуски  ·  значок {missingId}   ·   число {missingCount}   ·   курс {missingRate}";
  if((stash.IsTablet||stash.IsMixed)!=tabletLayer){
   tabletLayer=stash.IsTablet||stash.IsMixed;
   Desktop.SetWindowDisplayAffinity(layer.Handle,tabletLayer?0x11u:0u);
  }
  if(!layer.Items.SequenceEqual(updated)){layer.Items=updated;layer.Invalidate();}
  if(!layer.Visible||layer.Bounds!=box){layer.Bounds=box;if(!layer.Visible)layer.Show();Desktop.Place(layer,box);}
  summary.Visible=!stash.Collection;
  changeUnit.Left=stash.Collection?2:262;
  if(stash.Collection){
   details.Hide();
   var compact=new Rectangle(box.X+Math.Clamp(stash.Left+(int)(555*stash.Scale)-51,0,box.Width-102),
    box.Y+Math.Clamp(stash.Bottom+(int)(652*stash.Scale)-18,0,box.Height-36),102,36);
   if(!bar.Visible||bar.Bounds!=compact){bar.Bounds=compact;if(!bar.Visible)bar.Show();Desktop.Place(bar,compact);}
   return;
  }
  detailTitle.Text=stash.Name+"   /   "+cfg.League;
  var leaders=occupied.Where(i=>i.Count.HasValue&&denominator>0&&rates.Items.ContainsKey(i.Id))
    .Select(i=>(price:rates.Items[i.Id].Price*i.Count.Value/denominator,title:rates.Items[i.Id].Title,count:i.Count.Value,high:(rates.Items[i.Id].High??rates.Items[i.Id].Price)*i.Count.Value/denominator))
    .OrderByDescending(v=>v.price).Take(6).ToArray();
  for(int i=0;i<top.Length;i++)top[i].Text=i<leaders.Length?$"{PriceLabel.Range(leaders[i].price,leaders[i].high,suffix)}    ·    {leaders[i].count} × {leaders[i].title}":i==0?"Нет оценённых стаков":"";
  detailTime.Text=rates==null?"Обновите цены":$"Курсы {rates.Time:dd.MM HH:mm}     ·     {total}";
  detailRect=new Rectangle(box.X+Math.Clamp(stash.Left+420,0,Math.Max(0,box.Width-392)),box.Y+Math.Clamp(stash.Bottom-340,0,Math.Max(0,box.Height-300)),390,298);
  var barRect=new Rectangle(box.X+Math.Clamp(stash.Left-43,0,box.Width-570),box.Y+Math.Clamp(stash.Bottom+5,0,box.Height-36),570,36);
  if(!bar.Visible||bar.Bounds!=barRect){bar.Bounds=barRect;if(!bar.Visible)bar.Show();Desktop.Place(bar,barRect);}
  ShowDetails();
 }
}
static class Program{
 [STAThread] static void Main(string[] args){
  if(args.Length==2&&args[0]=="--updated"&&int.TryParse(args[1],out var pid)){
   try{using var old=System.Diagnostics.Process.GetProcessById(pid);old.WaitForExit(15000);}catch(ArgumentException){}
  }
  ApplicationConfiguration.Initialize();
  using var single=new Mutex(true,@"Local\PoE2StashHUD",out bool first);
  if(!first){MessageBox.Show("Оценщик уже запущен.","PoE 2");return;}
  Application.Run(new Settings());
 }
}
