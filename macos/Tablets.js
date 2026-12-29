// The nine category buttons move together with the grid and the page tabs.
function tabletPage(p,w,h,templates){
 const round=Math.round,at=(x,y)=>4*(round(y)*w+round(x))
 let best=28,fit
 const header=templates['@header']
 for(const z of new Set([1,h/1080,h/1050])){
 if(z<.6||z>1.3||z*580>w)continue
 for(let y=round(96*z);y<=Math.min(h-476*z,360*z);y++){
  for(let x=round(45*z);x<Math.min(w-541*z,112*z);x++){
   if(p[at(x-10*z,y)+1]<65||p[at(x+62*z,y+10*z)+1]<65)continue
   let err=0
   for(let j=0;j<header.length;j+=4){
    const u=x+(62*Math.floor(j/25)+j%5*5-10)*z,v=y+(Math.floor(j%25/5)*5-10)*z
    err+=Math.abs(p[at(u,v)+1]-header[j])
    if(err>best*57)break
   }
   if(err<best*57){best=err/57;fit={x,y,z}}
  }
 }
 }
 if(!fit)return null
 const {x,y,z}=fit
 const offset=(u,v)=>at(x+u*z,y+v*z)
 function selected(n,score,margin){
  const rank=Array.from({length:n},(_,i)=>[score(i),i]).sort((a,b)=>b[0]-a[0])
  return rank[0][0]-rank[1][0]>margin?rank[0][1]:-1
 }
 const kind=selected(9,k=>{
  let s=0
  for(let i=-12;i<=12;i+=4)for(let j=18;j<=22;j++){
   const a=offset(k*62+i,j);s+=p[a]-p[a+1]
  }
  return s/35
 },14)
 const page=selected(6,k=>{
  let s=0
  for(let i=-15;i<=15;i+=3)for(let j=72;j<=75;j++){
   const a=offset(100+k*60+i,j);s+=Math.max(p[a],p[a+1],p[a+2])
  }
  return s/44
 },9)
 return {x,y,z,kind,page:page+1}
}
function tabletIcon(p,w,x,y,z,unique,templates){
 const points=[]
 let bright=0
 for(let j=-20;j<=20;j+=3)for(let i=-20;i<=20;i+=3){
  if(j>=9&&i>=0)continue
  points.push(4*(Math.round(y+j*z)*w+Math.round(x+i*z)))
 }
 for(const a of points)if(p[a]+p[a+1]+p[a+2]>106)bright++
 if(bright<7)return null
 let top=0,second=0,id='?'
 const scores={}
 for(let dy=-2;dy<=2;dy++)for(let dx=-2;dx<=2;dx++){
  const delta=4*(dy*w+dx)
  const samples=points.map(a=>{
   let sum=0
   for(let j=-1;j<=1;j++)for(let i=-1;i<=1;i++){
    const k=a+delta+4*(j*w+i)
    sum+=p[k]+p[k+1]+p[k+2]
   }
   return Math.floor(sum/27)
  })
  let norm=0
  for(const v of samples)norm+=v*v
  for(const [key,ref] of Object.entries(templates)){
   if(key==='@header'||key.includes(' ')===unique)continue
   let dot=0,sq=0
   for(let i=0;i<ref.length;i++){dot+=ref[i]*samples[i];sq+=ref[i]*ref[i]}
   scores[key]=Math.max(scores[key]||0,dot/Math.sqrt(norm*sq))
  }
 }
 for(const [key,s] of Object.entries(scores)){
  if(s>top){second=top;top=s;id=key}else second=Math.max(second,s)
 }
 return {id,top,second}
}
function readTabletPage(p,w,h,f,templates){
 const {x,y,z,kind,page}=f,unique=kind===8
 const rows=[]
 // Bottom-right digits are remaining uses, not the number of items.
 for(let j=0;j<8;j++)for(let i=0;i<12;i++){
  const cx=x+(48.6*i-17)*z,cy=y+(107+48.6*j)*z
  const match=tabletIcon(p,w,cx,cy,z,unique,templates)
  if(!match)continue
  const id=match.top>=.92&&match.top-match.second>=.005?'tablet:'+match.id:'?'
  rows.push({cell:[(cx-23*z)/w,(cy-22*z)/h,46*z/w,44*z/h],id,detected:id,n:1})
 }
 return {tablet:true,rows,name:(unique?'Уник.':'Обычн.')+' · стр. '+page+'/6',anchor:[(x+250*z)/w,(y+580*z)/h]}
}
function tabletHUD(tab,data,base,unit,league,format){
 const cells=[],leaders=[]
 let low=0,high=0,missing=0
 const num=v=>v<.01?'0':format.format(v)
 function range(a,b){
  const first=num(a),last=num(b)
  return first===last?(first==='0'?'0':first+' '+unit):first+'–'+last+' '+unit
 }
 for(const r of tab.rows){
  const quote=data[r.id]
  let label='?'
  if(quote&&base&&(!tab.mixed||r.n)){
   const n=r.n??1
   const a=n*quote[1]/base[1],b=n*(quote[3]??quote[1])/base[1]
   low+=a;high+=b
   label=range(a,b)
   leaders.push([a,quote[0],String(n),label])
  }else missing++
  cells.push([...r.cell,label])
 }
 const count=tab.rows.length
 const value=!count?'0 '+unit:missing===count?'Нет цен':(missing?'≈ ':'')+range(low,high)
 const info={collection:!!tab.collection,mixed:!!tab.mixed,tablet:true,title:tab.name,league,count,missing,value,leaders:leaders.sort((a,b)=>b[0]-a[0]).slice(0,6)}
 return {cells,info,anchor:tab.anchor,summary:tab.collection?tab.name:tab.name+' · '+value,unit:'⇄ '+unit}
}
