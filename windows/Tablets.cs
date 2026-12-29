using System.Text.Json;

partial class Scanner {
 readonly Dictionary<string,int[]> tablets=Read("tablets").Deserialize<Dictionary<string,int[]>>();

 // Fit the nine category buttons, independent of the user-defined tab name.
 bool TryTablets(byte[] p,int w,int h,out Stash result){
  result=null;
  var header=tablets["@header"];
  int At(double x,double y)=>4*(Round(y)*w+Round(x));
  int x=0,y=0;
  double z=0,best=28;
  foreach(double scale in new[]{1,h/1080.0,h/1050.0}.Distinct()){
   if(scale<.6||scale>1.3||580*scale>w)continue;
   for(int v=Round(96*scale);v<=Math.Min(h-476*scale,360*scale);v++)
    for(int u=Round(45*scale);u<Math.Min(w-541*scale,112*scale);u++){
     if(p[At(u-10*scale,v)+1]<65||p[At(u+62*scale,v+10*scale)+1]<65)continue;
     int err=0;
     for(int j=0;j<header.Length;j+=4){
      int a=At(u+(62*(j/25)+j%5*5-10)*scale,v+(j%25/5*5-10)*scale);
      err+=Math.Abs(p[a+1]-header[j]);
      if(err>best*57)break;
     }
     if(err<best*57){best=err/57.0;x=u;y=v;z=scale;}
    }
  }
  if(z==0)return false;
  int Offset(int u,int v)=>At(x+u*z,y+v*z);
  int Selected(int n,Func<int,double> score,int margin){
   var order=Enumerable.Range(0,n).Select(i=>(i,value:score(i))).OrderByDescending(it=>it.value).ToArray();
   return order[0].value-order[1].value>margin?order[0].i:-1;
  }
  int kind=Selected(9,k=>{
   double s=0;
   for(int i=-12;i<=12;i+=4)for(int j=18;j<=22;j++){
    int a=Offset(k*62+i,j);s+=p[a+2]-p[a+1];
   }
   return s/35;
  },14);
  int page=Selected(6,k=>{
   double s=0;
   for(int i=-15;i<=15;i+=3)for(int j=72;j<=75;j++){
    int a=Offset(100+k*60+i,j);s+=Math.Max(p[a],Math.Max(p[a+1],p[a+2]));
   }
   return s/44;
  },9);
  // A transition frame belongs to the tablet panel but has no reliable page yet.
  if(kind<0||page<0)return true;
  bool unique=kind==8;
  List<Item> items=new();
  for(int j=0;j<8;j++)for(int i=0;i<12;i++){
   double cx=x+(48.6*i-17)*z,cy=y+(107+48.6*j)*z;
   var id=TabletIcon(p,w,cx,cy,z,unique);
   // Remaining uses are not a stack count.
   if(id!=null)items.Add(new(Round(cx),Round(cy+22*z),Round(46*z),id,1));
  }
  string name=(unique?"Уник.":"Обычн.")+" "+(page+1)+"/6";
  result=new(name,items,Round(x+250*z)-242,Round(y+580*z)-23,z,true);
  return true;
 }

 string TabletIcon(byte[] p,int w,double x,double y,double z,bool unique){
  Span<int> points=stackalloc int[196],sample=stackalloc int[196];
  int n=0,bright=0;
  for(int j=-20;j<=20;j+=3)for(int i=-20;i<=20;i+=3){
   if(j>=9&&i>=0)continue;
   int a=4*(Round(y+j*z)*w+Round(x+i*z));
   if(a<4*(3*w+3)||a>=p.Length-4*(3*w+4))return "?";
   points[n++]=a;
   if(p[a]+p[a+1]+p[a+2]>106)bright++;
  }
  if(bright<7)return null;
  Dictionary<string,double> scores=new();
  for(int dy=-2;dy<=2;dy++)for(int dx=-2;dx<=2;dx++){
   double norm=0;
   for(int t=0;t<n;t++){
    int sum=0;
    for(int j=-1;j<=1;j++)for(int i=-1;i<=1;i++){
     int k=points[t]+4*((dy+j)*w+dx+i);
     sum+=p[k]+p[k+1]+p[k+2];
    }
    sample[t]=sum/27;norm+=sample[t]*sample[t];
   }
   foreach(var (key,reference) in tablets){
    if(key=="@header"||key.Contains(' ')==unique)continue;
    double dot=0,sq=0;
    for(int i=0;i<n;i++){dot+=reference[i]*sample[i];sq+=reference[i]*reference[i];}
    scores[key]=Math.Max(scores.GetValueOrDefault(key),dot/Math.Sqrt(norm*sq));
   }
  }
  var best=scores.OrderByDescending(row=>row.Value).Take(2).ToArray();
  return best.Length==2&&best[0].Value>=.92&&best[0].Value-best[1].Value>=.005?"tablet:"+best[0].Key:"?";
 }
}
