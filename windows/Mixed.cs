using System.Text.Json;

partial class Scanner {
 readonly Dictionary<string,(int W,int H,int[] Shape)> mixed=Read("mixed").EnumerateObject()
  .ToDictionary(e=>e.Name,e=>(e.Value[0].GetInt32(),e.Value[1].GetInt32(),e.Value[2].Deserialize<int[]>()));

 readonly Dictionary<(int,int,int,int,int,uint),string> iconCache=new();
 // Locate the square frame, then verify the collection toolbar or grid dividers.
 static readonly Dictionary<string,string[]> Tiers=new string[][]{
  ["transmute","greater-orb-of-transmutation","perfect-orb-of-transmutation"],
  ["aug","greater-orb-of-augmentation","perfect-orb-of-augmentation"],
  ["exalted","greater-exalted-orb","perfect-exalted-orb"],
  ["regal","greater-regal-orb","perfect-regal-orb"],
  ["chaos","greater-chaos-orb","perfect-chaos-orb"]
 }.SelectMany(g=>g.Select(k=>(k,g))).ToDictionary(t=>t.k,t=>t.g);

 Stash Mixed(byte[] p,int w,int h){
  int At(double x,double y)=>4*(Round(y)*w+Round(x));
  int Peak(int k)=>Math.Max(p[k],Math.Max(p[k+1],p[k+2]));
  if(w<320||h<320)return null;
  int x=0,y=0;
  double z=0;
  for(int row=0;row<Math.Min(h*.32,h-300);row++){
   int k=At(110,row);
   if(Peak(k)<62)continue;
   int Difference(int i)=>Math.Abs(p[i]-p[k])+Math.Abs(p[i+1]-p[k+1])+Math.Abs(p[i+2]-p[k+2]);
   if(Difference(At(230,row))>=20||Difference(At(300,row))>=20)continue;
   int l=110,r=110;
   while(l>0&&Difference(At(l-1,row))<20)l--;
   while(r<w-1&&Difference(At(r+1,row))<20)r++;
   if(r-l<300||l>w*.13||row+(r-l)*.9>=h-1)continue;
   int Edge(int pos){
    int best=0,bx=-1;
    for(int u=Math.Max(0,pos-12);u<=Math.Min(w-1,pos+12);u++){
     int n=0;
     for(int j=1;j<=9;j++){
      int a=At(u,row+(r-l)*j/10.0);
      if(Peak(a)>45&&Difference(a)<115)n++;
     }
     if(n>best){best=n;bx=u;}
    }
    return best>=8?bx:-1;
   }
   x=Edge(l);int end=Edge(r);
   if(x<0||end-x<300||row+end-x>h+3)continue;
   y=row;z=(end-x+1)/635.0;break;
  }
  if(z==0)return null;
  int Px(double u,double v)=>At(Math.Clamp(x+u*z,0,w-1),Math.Clamp(y+v*z,0,h-1));
  int err=0,t=0;
  foreach(int j in new[]{54,65,73,82,94,105,117,129,135,156,169,179,191,201,222})
   for(int i=44;i<594;i+=7)err+=Math.Abs(p[Px(i,j-36)+1]-mixed["@header"].Shape[t++]);
  // Require the bright category icons absent from the dark Abyss background.
  int toolbarBright=0;
  if(err<25*t)for(int v=22;v<188;v+=3)for(int u=45;u<595;u+=3)if(p[Px(u,v)+1]>120)toolbarBright++;
  bool collection=toolbarBright>=200;
  double step=0;
  int Tier(double cx,double cy){
   double scale=step/52.5;
   int strokes=0,last=-1;
   for(int u=6;u<=25;u++){
    int longest=0,n=0;
    for(int v=8;v<=25;v++){
     int k=Px(cx+u*scale,cy+v*scale);
     int low=Math.Min(p[k],Math.Min(p[k+1],p[k+2]));n=low>130&&Peak(k)-low<36?n+1:0;
     longest=Math.Max(n,longest);
    }
    if(longest>=6){if(last<0||u-last>=3)strokes++;last=u;}
   }
   return strokes switch{0=>0,2=>1,3=>2,_=>-1};
  }
  string Sample(double cx,double cy,bool keys){
   double best=keys?30:step<38?20:27,next=double.PositiveInfinity;
   string id=null;
   foreach(var (name,icon) in mixed){
    if(!name.StartsWith(keys?"@key:":"@orb:",StringComparison.Ordinal))continue;
    double score=double.PositiveInfinity;
    for(int dx=-2;dx<=2;dx++)for(int dy=-2;dy<=2;dy++){
     int diff=0,n=0;
     for(int j=-12;j<(keys?6:3);j++)for(int i=-12;i<12;i++){
      if(!keys&&j>=-10&&j<=0&&i<(step<38?5:1))continue;
      double shift=keys?.5:0;
      int k=Px(cx+dx+(i+shift)*step/26.25,cy+dy+(j+shift)*step/26.25);
      for(int c=0;c<3;c++){diff+=Math.Abs(p[k+2-c]-icon.Shape[((j+12)*24+i+12)*3+c]);n++;}
     }
     score=Math.Min(score,(double)diff/n);
    }
    if(score<best){next=best;best=score;id=name[5..];}else next=Math.Min(next,score);
   }
   return keys&&next-best<=.2?null:id;
  }
  int? CompactCount(double cx,double cy){
   int value=0,start=3;
   for(int pos=0;pos<4;pos++){
    double best=0;int num=0,end=0;
    foreach(var (key,icon) in mixed){
     if(!key.StartsWith("@digit")&&!key.StartsWith("@quad")||pos==0&&icon.H==0)continue;
     int width=icon.Shape[0];
     for(int dx=start-1;dx<=start+(pos==0?4:2)&&dx+width<=26;dx++)for(int dy=0;dy<=6;dy++){
      int dot=0,total=0;
      for(int i=0;i<width*9;i++){
       int k=Px(cx-13+dx+i%width,cy-13+dy+i/width);
       int low=Math.Min(p[k],Math.Min(p[k+1],p[k+2]));
       int a=Peak(k)-low<40?Math.Max(0,low-54):0,b=Math.Max(0,icon.Shape[i+1]-54);
       dot+=a*b;total+=a*a+b*b;
      }
      if(2*dot>best*total){best=2.0*dot/total;num=icon.H;end=dx+width+1;}
     }
    }
    if(best<.76)break;
    if(best<.88)return null;
    value=value*10+num;start=end;
   }
   return value==0?null:value;
  }
  string Match(double cx,double cy,double a,double b,bool only){
   if(!collection&&!only&&Sample(cx,cy,false) is string orb){
    if(!Tiers.TryGetValue(orb,out var variants))return orb;
    int level=Tier(cx,cy);
    return level<0?"?":variants[level];
   }
   var scores=new Dictionary<string,double>();
   var v=new double[192];
   foreach(var (sx,sy) in new[]{(0,0),(1,1),(1,-1),(-1,1),(-1,-1)}){
    Array.Clear(v);
    for(int j=0;j<8;j++)for(int i=0;i<8;i++)
     for(int dy=0;dy<3;dy++)for(int dx=0;dx<3;dx++){
      int k=Px(cx+sx+a*((i+(dx+.5)/3)/8-.5),cy+sy+b*((j+(dy+.5)/3)/8-.5));
      for(int c=0;c<3;c++)v[(j*8+i)*3+c]+=p[k+2-c];
     }
    for(int i=0;i<v.Length;i++)v[i]=Math.Max(0,v[i]/9-(collection?(i%3==0?30:i%3==1?15:8):16));
    foreach(var (key,icon) in mixed){
     bool single=key.StartsWith("unique:",StringComparison.Ordinal);
     if(icon.W==0||only&&!single||Math.Abs((double)icon.W/icon.H-a/b)>.05)continue;
     if(!collection&&(icon.W!=Round(a/step)||icon.H!=Round(b/step)))continue;
     if(Tiers.TryGetValue(key,out var group)&&key!=group[0])continue;
     double dot=0,ss=0,vv=0;
     for(int i=0;i<v.Length;i++){
      if(!single&&(i<72&&i%24<12||group!=null&&i>=120&&i%24>=15))continue;
      int q=icon.Shape[i];dot+=v[i]*q;ss+=q*q;vv+=v[i]*v[i];
     }
     double score=dot/Math.Sqrt(vv*ss);
     if(score>scores.GetValueOrDefault(key))scores[key]=score;
    }
   }
   var top=scores.OrderByDescending(a=>a.Value).Take(2).ToArray();
   if(!collection&&!only&&scores.Any(s=>s.Key.EndsWith("-reliquary-key")&&s.Value>.85)){
    var key=Sample(cx,cy,true);
    if(key!=null||top[0].Key.EndsWith("-reliquary-key"))return key??"?";
   }
   if(top.Length==0||top[0].Value<=(top[0].Key.StartsWith("unique:")?.87:.89)||top.Length>1&&top[0].Value-top[1].Value<=.023)return "?";
   if(!Tiers.TryGetValue(top[0].Key,out var family))return top[0].Key;
   int index=Tier(cx,cy);
   return index<0?"?":family[index];
  }
  List<Item> items=new();
  if(collection){
   for(int col=0;col<3;col++){
    int cx=109+col*200;
    for(int j=198;j<553;j++){
     int bright=0;
     for(int i=-80;i<=80;i+=2){
      int k=Px(cx+i,j);
      if(p[k+2]>130&&p[k+2]>p[k+1]*1.35&&p[k+1]>40)bright++;
     }
     if(bright<46)continue;
     // A lower rim has a gap below it. A title has a continuous side rail.
     bool rail=false;
     for(int d=85;d<=95;d++)if(p[Px(cx+d,j+15)+2]>=110||p[Px(cx-d,j+15)+2]>=110)rail=true;
     if(!rail){
      if(j>=366&&j<473){
       string visible=Match(cx,j-113,104,104,true);
       if(visible!="?"){items.Add(new(Round(x+cx*z),Round(y+(j-20)*z),Round(150*z),visible,1));j+=4;}
      }
      continue;
     }
     string id="?";
     var title=mixed["@hog"].Shape;
     for(int d=-3;d<=3;d++)for(int r=-3;r<=3;r++){
      int diff=0,i=0;
      for(int v=19;v<=33;v+=2)for(int u=-65;u<=65;u+=2)
       diff+=Math.Abs(title[i++]-p[Px(cx+u+d,j+v+r)+2]);
      if(diff<12*i)id="unique:Hoghunt";
     }
     if(id=="?"&&j+217<606)id=Match(cx,j+162,104,104,true);
     if(id=="?"&&j+255<606){
      int lo=999,hi=0,top=999,bottom=0;
      for(int v=78;v<255;v++)for(int u=-78;u<=78;u++)
       if(Peak(Px(cx+u,j+v))>74){lo=Math.Min(lo,u);hi=Math.Max(hi,u);top=Math.Min(top,v);bottom=Math.Max(bottom,v);}
      if(hi>lo&&bottom>top){
       double ratio=(double)(hi-lo)/(bottom-top);
       double aspect=new[]{.25,1.0/3,.5,2.0/3,1,2,3,4}.MinBy(q=>Math.Abs(q-ratio));
       double height=Math.Max(bottom-top,(hi-lo)/aspect)*1.08;
       id=Match(cx+(lo+hi)/2.0,j+(top+bottom)/2.0,height*aspect,height,true);
      }
     }
#if WINDOWS
     if(j+76<606)id=ReadTitle(p,w,h,x+(cx-70)*z,y+(j+7)*z,z)??id;
#endif
     if(j+76<606&&(id!="?"||j+217<606))items.Add(new(Round(x+cx*z),Round(y+(j+76)*z),Round(150*z),id,1));
     j+=267;
    }
   }
   return new("Уникальные",items,x,y,z,false,true,true);
  }
  int Lines(double offset){
   int hits=0;
   for(int i=0;i<12;i++)for(int j=0;j<12;j++)
    for(int d=-2;d<=2;d++){
     int k=Px(3+i*52.5+offset+d,15+j*52.5);
     if(p[k+2]>=21&&p[k+2]>p[k]+6&&p[k+2]<90&&p[k+1]>13){hits++;break;}
    }
   return hits;
  }
  if(Lines(0)<95||Lines(0)-Lines(12)<40)return null;
  int size=Lines(26.25)>78?24:12;step=630.0/size;
  bool[,] used=new bool[size,size];
  bool Occupied(int i,int j){
   if(i>=size||j>=size||used[i,j])return false;
   int hits=0;
   for(int a=1;a<10;a++)for(int b=1;b<10;b++){
    int k=Px(3+(i+a/10.0)*step,3+(j+b/10.0)*step);
    if(Peak(k)>48||p[k]>24&&p[k+2]<10)hits++;
   }
   return hits>=6;
  }
  bool Joined(int i,int j,bool vertical){
   for(int d=-4;d<=3;d++){
    int n=0;
    for(int q=1;q<=9;q++){
     int k=Px(3+(i+(vertical?q/10.0:0))*step+(vertical?0:d),3+(j+(vertical?0:q/10.0))*step+(vertical?d:0));
     int off=8*(vertical?w:1);
     if((size==12||p[k-off+2]<20&&p[k+off+2]<20)&&p[k+2]>=22&&p[k+2]<92&&p[k+2]-p[k+1]>=3&&p[k]<50&&p[k+1]>12)n++;
    }
    if(n>=(!vertical&&!Occupied(i,j+1)?4:8))return false;
   }
   return true;
  }
  pixels=p;width=w;height=h;
  if(iconCache.Count>1200)iconCache.Clear();
  for(int j=0;j<size;j++)for(int i=0;i<size;i++){
   if(!Occupied(i,j))continue;
   int a=1,b=1;
   // Do not merge a numbered orb with adjacent artwork.
   double u0=3+(i+.5)*step,v0=3+(j+.5)*step;
   bool numbered=size==24&&Sample(u0,v0,false)!=null&&CompactCount(u0,v0).HasValue;
   while(!numbered&&a<4&&Occupied(i+a,j)&&Joined(i+a,j,false))a++;
   while(!numbered&&a<=2&&b<4&&Occupied(i,j+b)&&(Joined(i,j+b,true)||a==2&&Joined(i+1,j+b,true)))b++;
   for(int u=0;u<a;u++)for(int v=0;v<b;v++)used[i+u,j+v]=true;
   double cx=3+(i+a/2.0)*step,cy=3+(j+b/2.0)*step;
   uint hash=2166136261;
   for(int v=1;v<b*step;v+=2)for(int u=1;u<a*step;u+=2){
    int k=Px(3+i*step+u,3+j*step+v);
    hash=unchecked((hash^(uint)(p[k+2]<<16|p[k+1]<<8|p[k]))*16777619);
   }
   var key=(size,i,j,a,b,hash);
   if(!iconCache.TryGetValue(key,out var id))iconCache[key]=id=Match(cx,cy,a*step,b*step,a*b>1);
   int? count=1;
   bool stack=id!="?"&&!id.StartsWith("unique:")&&!id.EndsWith("-reliquary-key");
   if(stack&&size==24)count=CompactCount(cx,cy);
   else if(stack){
    double best=.79;count=null;
    for(int dx=-3;dx<=1;dx+=2)for(int dy=-3;dy<=1;dy+=2){
     var value=Digits(x+(cx+dx)*z,y+(cy+dy)*z,step*z/54,true);
     if(value>0&&confidence>.79){
      double score=confidence+.09*value.ToString().Length;
      if(score>best){best=score;count=value;}
     }
    }
   }
   items.Add(new(Round(x+cx*z),Round(y+(cy+b*step/2)*z),Round((a*step-1)*z),id,count));
  }
  return new($"{size}×{size}",items,Round(x+317*z)-242,Round(y+690*z)-23,z,false,true);
 }
}
