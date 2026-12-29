using System.Diagnostics;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
static class Desktop{
 [StructLayout(LayoutKind.Sequential)] struct Rect {public int L,T,R,B;}
 [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
 [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr h,out uint id);
 [DllImport("user32.dll")] static extern bool GetClientRect(IntPtr h,out Rect r);
 [DllImport("user32.dll")] static extern bool ClientToScreen(IntPtr h,ref Point p);
 [DllImport("user32.dll")] static extern bool IsIconic(IntPtr h);
 [DllImport("user32.dll")] public static extern bool RegisterHotKey(IntPtr h,int id,uint mod,uint key);
 [DllImport("user32.dll")] public static extern bool UnregisterHotKey(IntPtr h,int id);
 [DllImport("user32.dll")] public static extern bool SetWindowDisplayAffinity(IntPtr h,uint mode);
 [DllImport("user32.dll",CharSet=CharSet.Unicode)] static extern int GetWindowText(IntPtr hwnd,System.Text.StringBuilder text,int count);
 [DllImport("user32.dll")] static extern bool SetWindowPos(IntPtr hwnd,IntPtr after,int x,int y,int w,int h,uint flags);
 public static void Place(Form f,Rectangle r)=>SetWindowPos(f.Handle,new IntPtr(-1),r.X,r.Y,r.Width,r.Height,0x50);
 public static void Raise(Form f)=>SetWindowPos(f.Handle,new IntPtr(-1),0,0,0,0,0x13);
 public static Rectangle ForegroundDisplay()=>Screen.FromHandle(GetForegroundWindow()).Bounds;
 static string[] names={"PathOfExileSteam","PathOfExile","PathOfExile_x64Steam","PathOfExile_x64","PathOfExile2","PathOfExile2Steam","PathOfExileClient","PathOfExile2_x64","PathOfExile2_x64Steam","PathOfExileEGS","PathOfExile_x64EGS","PathOfExile2EGS","PathOfExile2Client","PathOfExileSteam_x64","PathOfExile2Steam_x64","PathOfExile_KG","PathOfExile_x64_KG"};
 public static (IntPtr id,Rectangle box) Game(){
  var h=GetForegroundWindow();
  if(h==IntPtr.Zero||IsIconic(h)||!GetClientRect(h,out var r)||r.R<600||r.B<480)return default;
  GetWindowThreadProcessId(h,out var pid);
  try{
   bool found=false;
   try{using var proc=Process.GetProcessById((int)pid);found=names.Contains(proc.ProcessName,StringComparer.OrdinalIgnoreCase);}catch{}
   if(!found){
    var title=new System.Text.StringBuilder(256);GetWindowText(h,title,title.Capacity);
    if(!string.Equals(title.ToString().Trim(),"Path of Exile 2",StringComparison.OrdinalIgnoreCase))return default;
   }
   var p=new Point();
   if(!ClientToScreen(h,ref p))return default;
   return (h,new Rectangle(p.X,p.Y,r.R,r.B));
  }catch{return default;}
 }
 public static byte[] Capture(Rectangle r){
  using var bmp=new Bitmap(r.Width,r.Height,PixelFormat.Format32bppRgb);
  using(var g=Graphics.FromImage(bmp))g.CopyFromScreen(r.Location,Point.Empty,r.Size,CopyPixelOperation.SourceCopy);
  var bits=bmp.LockBits(new Rectangle(Point.Empty,r.Size),ImageLockMode.ReadOnly,PixelFormat.Format32bppRgb);
  try{var data=new byte[r.Width*r.Height*4];Marshal.Copy(bits.Scan0,data,0,data.Length);return data;}
  finally{bmp.UnlockBits(bits);}
 }
}
class Layer:Form{
 readonly bool clickThrough;
 public Layer(bool transparent){
  clickThrough=transparent;FormBorderStyle=FormBorderStyle.None;StartPosition=FormStartPosition.Manual;
  TopMost=true;ShowInTaskbar=false;DoubleBuffered=true;AutoScaleMode=AutoScaleMode.None;
  BackColor=transparent?Color.Magenta:Color.FromArgb(22,28,30);
  if(transparent)TransparencyKey=BackColor;
 }
 protected override bool ShowWithoutActivation=>true;
 protected override CreateParams CreateParams{
  get{var p=base.CreateParams;p.ExStyle|=0x08000080|(clickThrough?0x80020:0);return p;}
 }

 protected override void WndProc(ref Message m){
  if(m.Msg==0x21){m.Result=(IntPtr)3;return;}base.WndProc(ref m);
 }
}
class PricesLayer:Layer{
 public List<(Item item,string value)> Items=new();
 public PricesLayer():base(true){}
 protected override void OnPaint(PaintEventArgs e){
  base.OnPaint(e);
  foreach(var (i,text) in Items){
   int h=Math.Clamp((int)(Math.Min(i.Width,54)*.28),10,38);
   if(text.Contains('–')){
    var ends=text.Split('–');
    int line=Math.Clamp((int)(i.Width*.23),8,14);
    using var small=new Font("Segoe UI",line*.8f,FontStyle.Bold,GraphicsUnit.Pixel);
    for(int k=0;k<2;k++){
     var rect=new Rectangle(i.X-i.Width/2,i.Y-(2-k)*line,i.Width,line);
     e.Graphics.FillRectangle(Brushes.Black,rect);
     string part=k==0?ends[0]+"–":ends[1].Split(' ')[0];
     TextRenderer.DrawText(e.Graphics,part,small,rect,Color.Wheat,TextFormatFlags.NoPadding|TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter|TextFormatFlags.SingleLine);
    }
    continue;
   }
   var box=new Rectangle(i.X-i.Width/2,i.Y-h,i.Width,h);
   e.Graphics.FillRectangle(Brushes.Black,box);
   using var f=new Font("Segoe UI",Math.Max(8,Math.Min(h*.76f,i.Width*1.65f/text.Length)),FontStyle.Bold,GraphicsUnit.Pixel);
   TextRenderer.DrawText(e.Graphics,text,f,box,text=="?"?Color.Orange:Color.Wheat,TextFormatFlags.NoPadding|TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter|TextFormatFlags.SingleLine);
  }
 }
}
