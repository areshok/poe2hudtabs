using System.Runtime.InteropServices;

partial class Settings {
 [DllImport("user32.dll")] static extern bool DestroyIcon(IntPtr icon);
 static Icon TrayIcon(){
  using var bitmap=new Bitmap(32,32);
  using(var g=Graphics.FromImage(bitmap)){
   g.SmoothingMode=System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
   Point[] diamond=[new(16,1),new(31,16),new(16,31),new(1,16)];
   g.FillPolygon(Brushes.Goldenrod,diamond);
   using var pen=new Pen(Color.FromArgb(22,28,37),3);
   g.DrawPolygon(pen,new Point[]{new(16,7),new(25,16),new(16,25),new(7,16)});
   g.FillEllipse(Brushes.White,13,13,6,6);
  }
  var raw=bitmap.GetHicon();
  try{return (Icon)Icon.FromHandle(raw).Clone();}
  finally{DestroyIcon(raw);}
 }
 void SetupTray(CheckBox autoUpdate){
  var icon=TrayIcon();
  Icon=icon;
  var menu=new ContextMenuStrip();
  var tray=new NotifyIcon{Icon=icon,Text="PoE2HUD "+Updater.Current,ContextMenuStrip=menu};
  void OpenSettings(){Show();WindowState=FormWindowState.Normal;Activate();}
  var status=menu.Items.Add("PoE2HUD "+Updater.Current);
  status.Enabled=false;
  var state=menu.Items.Add("Поиск игры");
  state.Enabled=false;
  menu.Items.Add(new ToolStripSeparator());
  menu.Items.Add("Настройки…",null,(_,_)=>OpenSettings());
  var visibility=menu.Items.Add("Выключить оверлей",null,(_,_)=>Toggle());
  menu.Items.Add("Пересчитать стаки",null,(_,_)=>{if(!enabled)Toggle();force=true;next=0;});
  var prices=menu.Items.Add("Обновить цены с poe.ninja",null,async (_,_)=>{
   await RefreshPrices();
   if(!IsDisposed&&tray.Visible)tray.ShowBalloonTip(3000,"Цены poe.ninja",market.Text,ToolTipIcon.Info);
  });
  var schedule=new ToolStripMenuItem("Обновлять цены раз в 12 часов");
  schedule.Click+=(_,_)=>startup.Checked=!startup.Checked;
  menu.Items.Add(schedule);
  menu.Items.Add(new ToolStripSeparator());
  var check=menu.Items.Add("Проверить обновления…",null,async (_,_)=>{
   await CheckUpdate(true);
   if(!IsDisposed&&tray.Visible)tray.ShowBalloonTip(3000,"PoE2HUD",updateState.Text,ToolTipIcon.Info);
  });
  var automatic=new ToolStripMenuItem("Обновлять программу автоматически");
  automatic.Click+=(_,_)=>autoUpdate.Checked=!autoUpdate.Checked;
  menu.Items.Add(automatic);
  menu.Items.Add(new ToolStripSeparator());
  menu.Items.Add("Выйти из PoE2HUD",null,(_,_)=>Application.Exit());
  menu.Opening+=(_,_)=>{
   state.Text=game.Text;
   visibility.Text=enabled?"Выключить оверлей":"Включить оверлей";
   schedule.Checked=startup.Checked;automatic.Checked=autoUpdate.Checked;
   prices.Enabled=!busy;check.Enabled=update.Enabled;
  };
  tray.MouseClick+=(_,e)=>{if(e.Button==MouseButtons.Left)OpenSettings();};
  tray.Visible=true;
  Resize+=(_,_)=>{if(WindowState==FormWindowState.Minimized)Hide();};
  FormClosing+=(_,e)=>{
   if(e.CloseReason==CloseReason.UserClosing){e.Cancel=true;Hide();}
  };
  FormClosed+=(_,_)=>{tray.Visible=false;tray.Dispose();menu.Dispose();icon.Dispose();};
 }
}
