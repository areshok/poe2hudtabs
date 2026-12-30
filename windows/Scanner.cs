using System.Reflection;
using System.Text.Json;

record Slot(int X,int Y,string Id,int[] Colors);
record Item(int X,int Y,int Width,string Id,int? Count,bool Empty=false);
record Stash(string Name,List<Item> Items,int Left,int Bottom,double Scale,bool IsTablet=false,bool IsMixed=false,bool Collection=false);
record Layout(string Name,Slot[] Slots,int[] Anchors,int Right,int Bottom,int Minimum);
record Fit(double X,double Y,double Z,double Error);

partial class Scanner {
 static JsonElement Read(string asset){
  var asm=typeof(Scanner).Assembly;
  using var f=asm.GetManifestResourceStream(asm.GetManifestResourceNames().Single(n=>n.EndsWith("."+asset+".json")));
  using var doc=JsonDocument.Parse(f);
  return doc.RootElement.Clone();
 }
 static Slot[] Slots(string file)=>Read(file).EnumerateArray().Select(v=>new Slot(v[0].GetInt32(),v[1].GetInt32(),v[2].GetString(),v[3].EnumerateArray().SelectMany(rgb=>rgb.EnumerateArray().Select(c=>c.GetInt32())).ToArray())).ToArray();
 readonly Dictionary<int,string>[] fixedSlots=JsonSerializer.Deserialize<Dictionary<int,string>[]>(Read("fixed"));
 readonly Layout[] layouts=[
  new("Валюта",Slots("map"),[0,3,4,5,9,16,19,22,25,30],622,707,12),
  new("Фрагменты",Slots("fmap"),[1,2,3,4,8,11,12,20,21,22,23,24,25,26,27,28],622,590,4),
  new("Бездна",Slots("amap"),[1,2,3,5,6,9,10,11,13,14,15,16,17,18,19,20],578,572,8),
  new("Экспедиция",Slots("expedition"),[0, 1, 2, 5, 6, 8, 9, 10, 13, 16, 19, 20, 25, 26, 27],610,696,5),
  new("Ритуал",Slots("ritual"),[3, 4, 5, 6, 7, 10, 12, 20, 25, 27],610,696,5),
  new("Сущности",Slots("essences"),[2, 3, 6, 7, 10, 11, 14, 15, 18, 19, 27, 34, 38, 42, 43, 50, 59, 66, 71],610,696,5),
  new("Делириум",Slots("delirium"),[29, 31, 33, 35, 37, 39, 41, 43, 45, 47, 49, 51, 53, 55, 57, 59, 3, 4, 5, 6, 9],604,647,14),
  new("Руны",Slots("runes"),[],625,635,0),
  new("Особые руны",Slots("advancedRunes"),[],625,635,0),
  new("Ядра душ",Slots("soulcores"),[],625,635,0),
  new("Идолы",Slots("idols"),[],625,635,0),
  new("Самоцветы",Slots("jewels"),[],625,635,0)];
 readonly (int width,int[] shape)[] glyphs=Read("digits").EnumerateArray().Select(g=>(g[0].GetInt32(),g[1].EnumerateArray().Select(x=>Math.Max(0,x.GetInt32()-40)).ToArray())).ToArray();
 readonly Dictionary<Layout,Fit> known=new();
 byte[] pixels;
 int width,height;
 static int Round(double x)=>(int)Math.Floor(x+.5);
 double Score(Slot s,double x,double y,double z,int step){
  int sum=0,n=0;
  for(int j=0;j<42;j+=step){
   int u=Round(x+(s.X+j%7*5-15)*z),v=Round(y+(s.Y+j/7*5-10)*z);
   if(u<0||u>=width||v<0||v>=height)return 999;
   int off=4*(width*v+u);
   for(int k=0;k<3;k++)sum+=Math.Abs(pixels[off+2-k]-s.Colors[j*3+k]);
   n+=3;
  }
  return (double)sum/n;
 }
 readonly Dictionary<string,int[]> forge=JsonSerializer.Deserialize<Dictionary<string,int[]>>(Read("forge"));
 string Forge(double x,double y,double z){
  double top=.55,second=0;string id="?";
  foreach(var (key,icon) in forge){
   double best=0;
   for(int dy=-2;dy<=2;dy++)for(int dx=-2;dx<=2;dx++){
    double aa=0,bb=0,ab=0,sa=0,sb=0;int t=0;
    for(int j=-12;j<=16;j+=3)for(int i=-21;i<=21;i+=3){
     int u=Round(x+(i+dx)*z),v=Round(y+(j+dy)*z);
     if(u<0||u>=width||v<0||v>=height)return "?";
     int k=4*(v*width+u);
     for(int c=0;c<3;c++){
      int a=Math.Max(0,pixels[k+2-c]-18),b=icon[t++];sa+=a;sb+=b;aa+=a*a;bb+=b*b;ab+=a*b;
     }
    }
    aa-=sa*sa/450;bb-=sb*sb/450;ab-=sa*sb/450; if(aa>0&&bb>0)best=Math.Max(best,ab/Math.Sqrt(aa*bb));
   }
   if(best>top){if(id!="?")second=top;top=best;id=key;}
   else second=Math.Max(second,best);
  }
  return top-second>.025?id:"?";
 }
 readonly int[][] header=JsonSerializer.Deserialize<int[][]>(Read("header"));
 Fit lastHeader;
 (int page,Fit fit) RuneHeader(byte[] buf,int w,int h){
  Fit best=new(0,0,0,999);
  void Test(double x,double y,double z,int step){
   if(x-145*z<0||x+145*z>=w||y<21*z||y+580*z>h)return;
   double sum=0;int n=(header.Length+step-1)/step;
   for(int i=0;i<header.Length;i+=step){
    var t=header[i];int off=4*(Round(y+t[1]*z)*w+Round(x+t[0]*z));
    sum+=Math.Abs((buf[off]+buf[off+1]+buf[off+2])/3.0-t[2]);
    if(sum>=best.Error*n)return;
   }
   best=new(x,y,z,sum/n);
  }
  if(lastHeader!=null)Test(lastHeader.X,lastHeader.Y,lastHeader.Z,1);
  if(best.Error>18){
   best=new(0,0,0,999);
   foreach(double z in new[]{1,h/1080.0}.Distinct()){
    if(z<.65)continue;
    for(int x=285;x<414;x+=2)for(int y=23;y<330;y+=2)Test(x*z,y*z,z,13);
   }
   if(best.Error>48)return (-1,null);
   var f=best;best=new(0,0,0,999);
   for(int a=-2;a<=2;a++)for(int b=-2;b<=2;b++)foreach(int k in new[]{0,-1,1,-2,2})
    Test(f.X+a,f.Y+b,f.Z+.003*k,1);
  }
  if(best.Error>33)return (-1,null);
  lastHeader=best;
  double[] peaks=new double[5];
  for(int i=-2;i<=2;i++)for(int j=17;j<=23;j++)for(int k=-10;k<=10;k++){
   int off=4*(Round(best.Y+j*best.Z)*w+Round(best.X+(62*i+k)*best.Z));
   peaks[i+2]+=(buf[off+2]-buf[off])/147.0;
  }
  double peak=peaks.Max();
  if(peak<42||peaks.Count(v=>peak-v<12)!=1)return (-1,null);
  return (7+Array.IndexOf(peaks,peak),new(best.X-320*best.Z,best.Y-35*best.Z,best.Z,best.Error));
 }
 Fit StandardGrid()=>new(height/1080.0*7.5,height/1080.0*35,height/1080.0,0);
 bool LooksLikeCurrency(Fit f){
  int match=0;
  foreach(int i in new[]{0,1,2,3,4,6,7,9,10,12,14,15,16,17,18,19,20,21,22,25,26,28,30}){
   var s=layouts[0].Slots[i];
   double min=999;
   for(int a=-2;a<=2;a+=2)for(int b=-2;b<=2;b+=2)min=Math.Min(min,Score(s,f.X+a*f.Z,f.Y+b*f.Z,f.Z,1));
   if(min<32)match++;
  }
  return match>=12;
 }
 readonly int[][] marks=JsonSerializer.Deserialize<int[][]>(Read("marks"));
 Fit Ritual(Layout layout){
  Fit best=new(0,0,0,999);
  void Check(double x,double y,double z,int step){
   if(x+555*z>width||y+696*z>height||x+94*z<0||y+106*z<0)return;
   double d=0;int n=(marks.Length+step-1)/step;
   for(int i=0;i<marks.Length;i+=step){
    var m=marks[i];int k=4*(Round(x+m[0]*z)+width*Round(y+m[1]*z));
    d+=Math.Min(90,Math.Abs((pixels[k]+pixels[k+1]+pixels[k+2])/3.0-m[2]));
    if(d>=best.Error*n)return;
   }
   best=new(x,y,z,d/n);
  }
  if(known.TryGetValue(layout,out var old)){
   Check(old.X,old.Y,old.Z,1);
   if(best.Error<20)return best;
  }
  double unit=height/1080.0;
  foreach(double z in new[]{unit,1.0}.Distinct())
   for(int x=-32;x<=150;x+=2)for(int y=-90;y<=350;y+=2)Check(x*z,y*z,z,11);
  for(int j=66;j<=Math.Min(200,height/6.95);j+=2){
   double z=j/100.0;
   for(double x=-32*z;x<=width*.11;x+=5*z)for(double y=-90*z;y<=height*.32;y+=5*z)Check(x,y,z,23);
  }
  if(best.Error>34)return null;
  foreach(double delta in new[]{1,.25}){
   var f=best;best=new(0,0,0,999);
   for(int i=-6;i<=6;i++)for(int j=-6;j<=6;j++)for(int k=-6;k<=6;k++)
    Check(f.X+i*delta,f.Y+j*delta,f.Z+k*.002*delta,delta==1?5:1);
  }
  return best.Error<27?best:null;
 }
 Fit Find(Layout layout){
  if(layout.Name=="Ритуал")return Ritual(layout);
  double unit=height/1000.0;
  Fit best=new(0,0,0,999);
  void Check(double x,double y,double z,int step){
   if(x< -12*z||y< -40*z||x+layout.Right*z>width+2||y+layout.Bottom*z>height+3)return;
   double d=0;
   foreach(int i in layout.Anchors){
    d+=Score(layout.Slots[i],x,y,z,step);
    if(d>=best.Error*layout.Anchors.Length)return;
   }
   best=new(x,y,z,d/layout.Anchors.Length);
  }
  if(layout==layouts[0]&&width>=height){
   var normal=StandardGrid();
   for(int i=-2;i<=2;i++)for(int j=-2;j<=2;j++)Check(normal.X+i*normal.Z,normal.Y+j*normal.Z,normal.Z,1);
   if(best.Error<30&&LooksLikeCurrency(best))return best;
   best=new(0,0,0,999);
  }
  if(layout==layouts[2]){
   var z=height/1080.0;
   foreach(int offset in new[]{130,166,202})for(int dx=-2;dx<=2;dx++)for(int dy=-2;dy<=2;dy++)Check((18+dx)*z,(offset+dy)*z,z,1);
   if(best.Error<24)return best;
   best=new(0,0,0,999);
  }
  if(layout==layouts[3]||layout==layouts[5]||layout==layouts[6]){
   double z=height/1080.0;
   for(int x=-6;x<=32;x++)for(int y=0;y<=210;y++)Check(x*z,y*z,z,1);
   if(best.Error<17)return best;
   best=new(0,0,0,999);
  }
  if(known.TryGetValue(layout,out var old)){
   Check(old.X,old.Y,old.Z,1);
   if(best.Error<19)return best;
   best=new(0,0,0,999);
  }
  for(int j=65;j<=165;j+=2)
   for(double x=-8*unit;x<width*.14;x+=6*unit)
    for(double y=-30*unit;y<height*.35;y+=6*unit)Check(x,y,j*unit/100,10);
  if(best.Error>35)return null;
  foreach(double k in new[]{1,.25}){
   var f=best;best=new(0,0,0,999);
   for(int i=-6;i<=6;i++)for(int j=-6;j<=6;j++)for(int t=-6;t<=6;t++)Check(f.X+i*k*unit,f.Y+j*k*unit,f.Z+t*k*.003*unit,1);
  }
  return best;
 }
 readonly (int id,int w,int[] shape)[] mini=Read("small").EnumerateArray().Select(g=>(g[0].GetInt32(),g[1].GetInt32(),g[2].EnumerateArray().Select(v=>Math.Max(0,v.GetInt32()-54)).ToArray())).ToArray();
 int? Small(double x,double y,double z){
  int value=0,start=4;
  Span<int> strip=stackalloc int[32*14];
  for(int j=0;j<14;j++)for(int i=0;i<32;i++){
   int u=Round(x+(i-17)*z*1.5),v=Round(y+(j-17)*z*1.5);
   if(u<0||u>=width||v<0||v>=height)return null;
   int k=4*(width*v+u);
   strip[j*32+i]=Math.Max(0,Math.Min(pixels[k],Math.Min(pixels[k+1],pixels[k+2]))-54);
  }
  for(int pos=0;pos<5;pos++){
   double best=0;int next=0,digit=0;
   foreach(var (id,w,b) in mini){
    if(id==0&&pos==0)continue;
    for(int dx=start-(pos==0?2:1);dx<=start+1&&dx+w<=32;dx++)for(int dy=0;dy<=5;dy++){
     int ab=0,total=0;
     for(int i=0;i<b.Length;i++){
      int v=strip[(i/w+dy)*32+dx+i%w];ab+=v*b[i];total+=v*v+b[i]*b[i];
     }
     double score=2.0*ab/total;
     if(score>best){best=score;digit=id;next=dx+w+1;}
    }
   }

   if(pos>0&&digit==1&&best<.89)break;
   if(best<.80)break;
   if(best<.89)return null;
   value=value*10+digit;start=next;
  }
  return value==0?null:value;
 }
 readonly (int id,int w,int[] shape)[] winfont=Read("winfont").EnumerateArray().Select(g=>(g[0].GetInt32(),g[1].GetInt32(),g[2].EnumerateArray().Select(v=>Math.Max(0,v.GetInt32()-40)).ToArray())).ToArray();
 double confidence;
 int? ReadStack(Layout layout,double x,double y,double z){
  bool rune=Array.IndexOf(layouts,layout)>=7;
  if(z<.86||!rune&&layout!=layouts[4]&&layout!=layouts[5])return Digits(x,y,z);
  int? value=null;double high=0;
  bool essence=layout==layouts[5];
  for(int dx=-2;dx<=(essence?4:0);dx++)
   for(int dy=-3;dy<=(essence?5:1);dy+=essence?1:2){
    var v=Digits(x+dx*z,y+dy*z,z,true,rune);
    double rank=confidence+(essence?.06*v.ToString().Length:0);if(v.HasValue&&rank>high){value=v;high=rank;}
   }
  return value;
 }
 int? Digits(double x,double y,double z,bool neutral=false,bool rune=false){
  confidence=1;
  if(z<.86)return Small(x,y,z);
  Span<int> a=stackalloc int[44*18];
  Span<bool> white=stackalloc bool[44*18];
  int index=0;
  for(int j=-25;j<=-8;j++)for(int i=-25;i<19;i++){
   int u=Round(x+i*z),v=Round(y+j*z);
   if(u<0||u>=width||v<0||v>=height)return null;
   int o=4*(v*width+u);
   int low=Math.Min(pixels[o],Math.Min(pixels[o+1],pixels[o+2]));
   white[index]=low>122&&Math.Max(pixels[o],Math.Max(pixels[o+1],pixels[o+2]))-low<37;
   a[index++]=neutral&&Math.Max(pixels[o],Math.Max(pixels[o+1],pixels[o+2]))-low>40?0:Math.Max(0,low-40);
  }
  int start=5,value=0;
  for(int pos=0;pos<5;pos++){
   double best=0;int end=0,digit=0,ink=0,rows=0;
   for(int n=0;n<10+winfont.Length;n++){
    var (w,b)=n<10?glyphs[n]:(winfont[n-10].w,winfont[n-10].shape);
    for(int dy=0;dy<=4;dy++)for(int dx=start-2;dx<=start+(pos>0?1:2)&&dx+w<=44;dx++){
     int ab=0,total=0;
     for(int i=0;i<b.Length;i++){
      int v=a[(i/w+dy)*44+dx+i%w],t=b[i];
      ab+=v*t;total+=v*v+t*t;
     }
     double score=2.0*ab/total;
     if(n>=10&&score<.90)continue;
     if(score>best){best=score;end=dx+w+1;digit=n<10?n:winfont[n-10].id;
      ink=rows=0;int last=-1;
      for(int m=0;m<b.Length;m++){
       int line=m/w;
       if(b[m]>60&&white[(line+dy)*44+dx+m%w]){
        ink++;if(line!=last){rows++;last=line;}
       }
      }
     }
    }
   }

   if(rune&&pos>=1&&best<.84)break;
   if(neutral&&(pos>=2&&best<.81||ink<6||rows<5))break;
   if(pos>0&&best<.84&&(ink<7||rows<5))break;
   if(pos>0&&best>=.70&&best<.79&&(rows<7||ink<10))return null;
   if(best<.705)break;
   confidence=Math.Min(confidence,best);value=value*10+digit;start=end;
  }
  return value==0?null:value;
 }
 // Empty slots can resemble a dark game scene. Require horizontal rims at
 // predicted slot positions, independently of item colours or stack counts.
 static bool HasGrid(byte[] frame,int w,int h,Layout layout,Fit f){
  int checkedSlots=0,hits=0;
  int radius=Math.Max(4,Round(5*f.Z)),gap=Math.Max(2,Round(3*f.Z));
  int step=Math.Max(1,Round(2*f.Z));
  for(int i=0;i<layout.Slots.Length;i++){
   var s=layout.Slots[i];
   if(s.Id=="pad")continue;
   int half=layout.Name=="Фрагменты"&&i>=15&&i<=18?53:27;
   int x=Round(f.X+s.X*f.Z),y=Round(f.Y+(s.Y-half)*f.Z);
   checkedSlots++;
   if(x<8*step||x+8*step>=w||y<radius+gap||y+radius+gap>=h)continue;
   for(int dy=-radius;dy<=radius;dy++){
    int above=0,below=0;
    for(int col=-8;col<=8;col++){
     int k=4*((y+dy)*w+x+col*step)+1;
     above+=frame[k]-frame[k-4*w*gap];
     below+=frame[k]-frame[k+4*w*gap];
    }
    if(Math.Min(above,below)>17*16){hits++;break;}
   }
  }
  return checkedSlots>=10&&hits*2>=checkedSlots;
 }
 // Compare only the centres of icons, away from counts and price labels.
 byte[] previousIcons;
 Stash last;
 bool lastManual;
 long readAt;
 public Stash Scan(byte[] frame,int w,int h,bool manual,bool force,long now,out bool reused){
  reused=false;
  if(!manual&&Mixed(frame,w,h) is Stash gridPage){last=null;previousIcons=null;return gridPage;}
  if(!manual&&TryTablets(frame,w,h,out var tabletsPage)){
   last=null;previousIcons=null;
   return tabletsPage;
  }
  if(!force&&last!=null&&w==width&&h==height&&lastManual==manual&&now-readAt<60000){
   int changed=0;
   int page=Array.FindIndex(layouts,l=>l.Name==last.Name);
   if(page>=7&&RuneHeader(frame,w,h).page!=page)changed=last.Items.Count;
   var current=Samples(last,frame,w,h);
   for(int i=0;i<current.Length;i+=75){
    int difference=0;
    for(int k=0;k<75;k++)difference+=Math.Abs(previousIcons[i+k]-current[i+k]);
    if(difference>75*19)changed++;
   }
   if(last.Items.Count>0&&changed*3<last.Items.Count&&
      (manual||(known.TryGetValue(layouts[page],out var prev)&&HasGrid(frame,w,h,layouts[page],prev)))){reused=true;return last;}
  }
  last=Detect(frame,w,h,manual);
  lastManual=manual;readAt=now;
  previousIcons=last==null?null:Samples(last,frame,w,h);
  return last;
 }
 static byte[] Samples(Stash s,byte[] buf,int w,int h){
  var result=new byte[s.Items.Count*75];int p=0;
  foreach(var item in s.Items){
   for(int y=-2;y<=2;y++)for(int x=-2;x<=2;x++){
    int u=Math.Clamp(item.X+x*item.Width/12,0,w-1);
    int v=Math.Clamp(item.Y-item.Width/2+y*item.Width/12,0,h-1);
    int offset=4*(u+v*w);
    for(int k=0;k<3;k++)result[p++]=buf[offset+k];
   }
  }
  return result;
 }
 // Fit socket edges independently of the number of tab rows and the items owned.
 (Layout layout,Fit fit) SocketGrid(){
  Layout found=null;Fit fit=null;
  double best=.63;
  foreach(var layout in layouts.Take(7)){
   var slots=layout.Slots.Where(s=>s.Id!="pad").Take(layout==layouts[1]?15:100).ToArray();
   foreach(double z in new[]{height/1080.0,1.0}.Distinct()){
    if(z<.65||z>2)continue;
    int radius=Round((layout==layouts[5]?25:28)*z);
    var offsets=slots.Select(s=>(x:Round(s.X*z),y:Round(s.Y*z))).ToArray();
    int top=Math.Max(-50,radius+2-offsets.Min(s=>s.y)),bottom=Math.Min(Round(320*z),height-radius-2-offsets.Max(s=>s.y));
    int left=Math.Max(-20,radius+2-offsets.Min(s=>s.x)),right=Math.Min(Round(80*z),width-radius-2-offsets.Max(s=>s.x));
    bool Edge(int k,int d)=>pixels[k+d]<38&&pixels[k]-pixels[k+d]>32;
    bool Near(int k,int d)=>Edge(k,d)||Edge(k-d,d)||Edge(k+d,d);
    for(int y=top;y<=bottom;y++)for(int x=left;x<=right;x++){
     int hits=0;
     for(int i=0;i<offsets.Length;i++){
      var pt=offsets[i];
      int k=((pt.y+y)*width+pt.x+x)*4+1;
      if(Near(k-radius*4,4))hits++;
      if(Near(k-radius*4*width,4*width))hits++;
      if(hits+2*(offsets.Length-i-1)<=best*2*offsets.Length)break;
     }
     double score=hits/(2.0*offsets.Length);
     if(score<=best)continue;
     var candidate=new Fit(x,y,z,0);
     if(!HasGrid(pixels,width,height,layout,candidate))continue;
     best=score;fit=candidate;found=layout;
    }
   }
  }
  return (found,fit);
 }
 public Stash Detect(byte[] bgra,int w,int h,bool manual=false){
  if(width!=w||height!=h)known.Clear();
  pixels=bgra;width=w;height=h;
  var (page,headerFit)=manual?(-1,(Fit)null):RuneHeader(bgra,w,h);
  bool rune=page>=7;
  var (grid,sockets)=manual||rune?((Layout)null,(Fit)null):SocketGrid();
  foreach(var layout in rune?new[]{layouts[page]}:grid!=null?new[]{grid}:layouts.Take(7)){
   var f=grid!=null?sockets:rune?headerFit:manual?StandardGrid():Find(layout);
   if(f==null)continue;

   bool ritual=layout==layouts[4],extra=layout==layouts[3]||ritual||layout==layouts[5]||layout==layouts[6];
   bool aligned=grid!=null||rune||manual||ritual||(layout==layouts[0]&&LooksLikeCurrency(f));
   if(!aligned&&f.Error>(layout==layouts[0]?26:24))continue;
   var errors=rune?new double[layout.Slots.Length]:layout.Slots.Select(s=>Score(s,f.X,f.Y,f.Z,1)).ToArray();

   if(!aligned&&layout.Slots.Where((s,i)=>s.Id!="empty"&&s.Id!="?"&&s.Id!="pad"&&errors[i]<26).Count()<layout.Minimum)continue;
   if(grid==null&&!rune&&!ritual&&layout!=layouts[0]&&layout.Slots.Where((s,i)=>s.Id=="pad"&&errors[i]<25).Count()<7)continue;
   if(!manual){
    if(!HasGrid(bgra,w,h,layout,f)){known.Remove(layout);continue;}
    known[layout]=f;
   }
   var slots=fixedSlots[Array.IndexOf(layouts,layout)];
   var items=new List<Item>();int left=w,bottom=0;
   for(int i=0;i<layout.Slots.Length;i++){
    var r=layout.Slots[i];if(r.Id=="pad")continue;
    int half=layout==layouts[1]&&i>=15?53:27;
    double x=f.X+f.Z*r.X,y=f.Y+f.Z*r.Y;
    left=Math.Min(left,Round(x-half*f.Z));bottom=Math.Max(bottom,Round(y+27*f.Z));

    int bright=0;
    for(int dy=-20;dy<=8;dy++)for(int dx=-20;dx<=20;dx++){
     int px=Round(x+dx*f.Z),py=Round(y+dy*f.Z);
     if(px<0||px>=w||py<0||py>=h)continue;
     int k=4*(py*w+px);
     if(Math.Max(pixels[k],Math.Max(pixels[k+1],pixels[k+2]))>74)bright++;
    }
    if(bright<7){
     if(slots.TryGetValue(i,out var emptyId))
      items.Add(new(Round(x),Round(y+(half==53&&i!=19?53:27)*f.Z),Round(2*half*f.Z),emptyId,null,true));
     continue;
    }
    var id=r.Id=="empty"||!extra&&errors[i]>(layout==layouts[0]?39:30)?"?":r.Id;
    if(layout==layouts[0]&&r.Id=="empty"&&i==8&&errors[i]>30&&bright>120)id="perfect-jewellers-orb";
    if(slots.TryGetValue(i,out var fixedId))id=fixedId;
    if(layout==layouts[0]&&i>=35)id=Forge(x,y,f.Z);
    var tall=half==53&&i!=19;
    var count=ReadStack(layout,x-(half-27)*f.Z,y-(tall?26:0)*f.Z,f.Z);
    items.Add(new(Round(x),Round(y+(tall?53:27)*f.Z),Round(2*half*f.Z),id,count));
   }
   return new(layout.Name,items,Round(f.X+(rune?320:layout==layouts[0]?325:315)*f.Z)-242,Round(f.Y+(rune?736:layout==layouts[0]?786:layout==layouts[3]?752:ritual?769:layout==layouts[5]?749:layout==layouts[6]?752:690)*f.Z)-23,f.Z);
  }
  return null;
 }
}
