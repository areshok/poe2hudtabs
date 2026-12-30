// Coordinates relative to the outside edge of the square stash frame.
function mixedPage(p,w,h,icons){
 if(w<320||h<320)return null
 const at=(x,y)=>4*(Math.round(y)*w+Math.round(x))
 function frame(){
  for(let y=0;y<Math.min(h*.32,h-300);y++){
   const k=at(110,y)
   if(Math.max(p[k],p[k+1],p[k+2])<62)continue
   const same=i=>Math.abs(p[i]-p[k])+Math.abs(p[i+1]-p[k+1])+Math.abs(p[i+2]-p[k+2])<20
   if(!same(at(230,y))||!same(at(300,y)))continue
   let l=110,r=110
   while(l>0&&same(at(l-1,y)))l--
   while(r<w-1&&same(at(r+1,y)))r++
   if(r-l<300||l>w*.13||y+(r-l)*.9>=h-1)continue
   const edge=x=>{
    let best=0,bx=-1
    for(let i=Math.max(0,x-12);i<=Math.min(w-1,x+12);i++){
     let n=0
     for(let j=1;j<=9;j++){
      const a=at(i,y+(r-l)*j/10)
      if(Math.max(p[a],p[a+1],p[a+2])>45&&Math.abs(p[a]-p[k])+Math.abs(p[a+1]-p[k+1])+Math.abs(p[a+2]-p[k+2])<115)n++
     }
     if(n>best){best=n;bx=i}
    }
    return best>=8?bx:-1
   }
   const x=edge(l),end=edge(r)
   if(x<0||end-x<300||y+end-x>h+3)continue
   return [x,y,(end-x+1)/635]
  }
 }
 const f=frame()
 if(!f)return null
 const [x,y,z]=f,px=(u,v)=>at(Math.max(0,Math.min(w-1,x+u*z)),Math.max(0,Math.min(h-1,y+v*z)))
 const rows=[],used=new Set()
 const tiers=[
  ['transmute','greater-orb-of-transmutation','perfect-orb-of-transmutation'],
  ['aug','greater-orb-of-augmentation','perfect-orb-of-augmentation'],
  ...['exalted','chaos','regal'].map(k=>[k,'greater-'+k+'-orb','perfect-'+k+'-orb'])
 ]
 const groups=new Map(tiers.flatMap(g=>g.map(k=>[k,g])))
 function tier(cx,cy){
  const scale=step/52.5
  let strokes=0,last=-1
  for(let u=6;u<=25;u++){
   let longest=0,n=0
   for(let v=8;v<=25;v++){
    const k=px(cx+u*scale,cy+v*scale)
    const low=Math.min(p[k],p[k+1],p[k+2]);n=low>130&&Math.max(p[k],p[k+1],p[k+2])-low<36?n+1:0
    longest=Math.max(n,longest)
   }
   if(longest>=6){if(last<0||u-last>=3)strokes++;last=u}
  }
  return strokes===0?0:strokes===2?1:strokes===3?2:-1
 }
 let err=0,t=0
 for(const j of [54,65,73,82,94,105,117,129,135,156,169,179,191,201,222])
  for(let i=44;i<594;i+=7)err+=Math.abs(p[px(i,j-36)+1]-icons['@header'][2][t++])
 // The dark Abyss background also matches the toolbar average. Require bright category icons.
 let bright=0
 if(err/t<25)for(let v=22;v<188;v+=3)for(let u=45;u<595;u+=3)if(p[px(u,v)+1]>120)bright++
 let size,step;const collection=bright>=200
 // Compare the visible upper part, excluding stack text and the price strip.
 function orb(cx,cy){
  let best=size===24?20:27,id=null
  const scale=step/26.25
  for(const key of ['chaos','alch','exalted']){
   const ref=icons['@orb:'+key][2]
   for(let dx=-2;dx<=2;dx++)for(let dy=-2;dy<=2;dy++){
    let diff=0,n=0
    for(let j=-12;j<3;j++)for(let i=-12;i<12;i++){
     if(j>=-10&&j<=0&&i<(size===24?5:1))continue
     const k=px(cx+i*scale+dx,cy+j*scale+dy)
     for(let c=0;c<3;c++){
      diff+=Math.abs(p[k+c]-ref[((j+12)*24+i+12)*3+c]);n++
     }
    }
    if(diff/n<best){best=diff/n;id=key}
   }
  }
  return id
 }
 function compactCount(cx,cy){
  const samples=Object.keys(icons).filter(k=>k.startsWith('@digit')||k.startsWith('@quad'))
  let value=0,start=3
  for(let pos=0;pos<4;pos++){
   let best=0,num=0,end=0
   for(const key of samples){
    const [,digit,mask]=icons[key],width=mask[0]
    if(!pos&&!digit)continue
    for(let dx=start-1;dx<=start+(pos?2:4)&&dx+width<=26;dx++)for(let dy=0;dy<=6;dy++){
     let dot=0,total=0
     for(let i=0;i<width*9;i++){
      const k=px(cx-13+dx+i%width,cy-13+dy+Math.floor(i/width))
      const low=Math.min(p[k],p[k+1],p[k+2])
      const a=Math.max(p[k],p[k+1],p[k+2])-low<40?Math.max(0,low-54):0,b=Math.max(0,mask[i+1]-54)
      dot+=a*b;total+=a*a+b*b
     }
     if(2*dot>best*total){best=2*dot/total;num=digit;end=dx+width+1}
    }
   }
   if(best<.76)break
   if(best<.88)return null
   value=value*10+num;start=end
  }
  return value||null
 }
 // The centre of the key distinguishes the eight variants. Ignore the label below.
 function keyType(cx,cy){
  let best=Infinity,next=Infinity,id='?'
  for(const name in icons){
   if(!name.startsWith('@key:'))continue
   const ref=icons[name][2]
   let score=Infinity
   for(let dx=-2;dx<=2;dx++)for(let dy=-2;dy<=2;dy++){
    let diff=0,i=0
    for(let j=-12;j<6;j++)for(let u=-12;u<12;u++){
     const k=px(cx+dx+(u+.5)*step/26.25,cy+dy+(j+.5)*step/26.25)
     for(let c=0;c<3;c++)diff+=Math.abs(p[k+c]-ref[i++])
    }
    score=Math.min(score,diff/1296)
   }
   if(score<best){next=best;best=score;id=name.slice(5)}else next=Math.min(next,score)
  }

  return best<30&&next-best>.2?id:'?'
 }
 function match(cx,cy,a,b,onlyUnique){
  if(!collection&&!onlyUnique){
   const key=orb(cx,cy)
   if(key)return groups.has(key)?groups.get(key)[tier(cx,cy)]||'?':key
  }
  let best=0,id='?',next=0
  const scores=new Map()
  for(const [dx0,dy0] of [[0,0],[1,1],[1,-1],[-1,1],[-1,-1]]){
  const v=[]
  let norm=0
  for(let j=0;j<8;j++)for(let i=0;i<8;i++){
   const rgb=[0,0,0]
   for(let dy=0;dy<3;dy++)for(let dx=0;dx<3;dx++){
    let k=px(cx+dx0+a*((i+(dx+.5)/3)/8-.5),cy+dy0+b*((j+(dy+.5)/3)/8-.5))
    for(let c=0;c<3;c++)rgb[c]+=p[k+c]
   }
   for(let c=0;c<3;c++){
    const q=Math.max(0,rgb[c]/9-(collection?[30,15,8][c]:16))
    norm+=q*q;v.push(q)
   }
  }

  for(const key in icons){
   const [u,d,s]=icons[key]
   if(!u||onlyUnique&&!key.startsWith('unique:')||Math.abs(u/d-a/b)>.05)continue
   if(!collection&&(u!==Math.round(a/step)||d!==Math.round(b/step)))continue
   const group=groups.get(key)
   if(group&&key!==group[0])continue
   let dot=0,ss=0,vv=norm
   for(let i=0;i<v.length;i++){
    if(!key.startsWith('unique:')&&((i<72&&i%24<12)||(group&&i>=120&&i%24>=15))){vv-=v[i]*v[i];continue}
    dot+=v[i]*s[i];ss+=s[i]*s[i]
   }
   const score=dot/Math.sqrt(vv*ss)
   if(score>0&&score>(scores.get(key)||0))scores.set(key,score)
  }
  }
  for(const [key,score] of scores){
   if(score>best){next=best;best=score;id=key}else if(score>next)next=score
  }
  // Keys have a shared frame. Compare against other keys before accepting.
  if(!collection&&!onlyUnique&&[...scores].some(([k,v])=>k.endsWith('-reliquary-key')&&v>.85)){const key=keyType(cx,cy);if(key!=='?'||id.endsWith('-reliquary-key'))return key}
  if(best<=(id.startsWith('unique:') ? .87 : .89)||best-next<=.023)return '?'
  return groups.has(id)?groups.get(id)[tier(cx,cy)]||'?':id
 }
 function add(u,v,width,id,n){
  rows.push({cell:[(x+u*z)/w,(y+(v-18)*z)/h,width*z/w,18*z/h],id,n})
 }
 if(collection){
  // Amber title bars mark owned items. The dark placeholders have no bright border.
  for(let col=0;col<3;col++){
   let cx=109+col*200
   for(let j=198;j<553;j++){
    let bright=0
    for(let i=-80;i<=80;i+=2){
     const k=px(cx+i,j)
     if(p[k]>130&&p[k]>p[k+1]*1.35&&p[k+1]>40)bright++
    }
    // A lower rim has a gap below it. A title has a continuous side rail.
    if(bright<46)continue
    let rail=false
    for(let d=85;d<=95;d++)if(p[px(cx+d,j+15)]>=110||p[px(cx-d,j+15)]>=110)rail=true
    if(!rail){
     // The title can scroll offscreen before the icon. Anchor to its lower rim.
     if(j>=366&&j<473){
      const visible=match(cx,j-113,104,104,true)
      if(visible!=='?'){add(cx-75,j-20,150,visible,1);j+=4}
     }
     continue
    }
    let id='?'
    const title=icons['@hog'][2]
    let best=Infinity
    for(let d=-3;d<=3;d++)for(let r=-3;r<=3;r++){
     let diff=0,i=0
     for(let v=19;v<=33;v+=2)for(let u=-65;u<=65;u+=2)
      diff+=Math.abs(title[i++]-p[px(cx+u+d,j+v+r)])
     best=Math.min(best,diff/i)
    }
    if(best<12)id='unique:Hoghunt'
    // Narrow boots and gloves still use a square inventory icon.
    if(id==='?'&&j+217<606)id=match(cx,j+162,104,104,true)
    if(id==='?'&&j+255<606){
     let lo=999,hi=0,top=999,bottom=0
     for(let b=78;b<255;b++)for(let a=-78;a<=78;a++){
      const k=px(cx+a,j+b)
      if(Math.max(p[k],p[k+1],p[k+2])>74){lo=Math.min(lo,a);hi=Math.max(hi,a);top=Math.min(top,b);bottom=Math.max(bottom,b)}
     }
     if(hi>lo&&bottom>top){
      const ratio=(hi-lo)/(bottom-top)
      const aspect=[.25,1/3,.5,2/3,1,2,3,4].sort((a,b)=>Math.abs(a-ratio)-Math.abs(b-ratio))[0]
      const height=Math.max(bottom-top,(hi-lo)/aspect)*1.08
      id=match(cx+(lo+hi)/2,j+(top+bottom)/2,height*aspect,height,true)
     }
    }
    if(j+76<606){
     add(cx-75,j+76,150,id,1)
     const row=rows[rows.length-1]
     row.title=[x+(cx-70)*z,y+(j+7)*z,z]
     row.partial=j+217>=606
    }
    j+=267
   }
  }
 }else{
  const gold=k=>p[k]>=21&&p[k]>p[k+2]+6&&p[k]<90&&p[k+1]>13
  function lines(offset){
   let hits=0
   for(let i=0;i<12;i++)for(let j=0;j<12;j++){
    for(let d=-2;d<=2;d++)if(gold(px(3+i*52.5+offset+d,15+j*52.5))){hits++;break}
   }
   return hits
  }
  if(lines(0)<95||lines(0)-lines(12)<40)return null
  size=lines(26.25)>78?24:12;step=630/size
  function occupied(i,j){
   if(i>=size||j>=size||used.has(j*size+i))return false
   let hits=0
   for(let a=1;a<10;a++)for(let b=1;b<10;b++){
    const k=px(3+(i+a/10)*step,3+(j+b/10)*step)
    if(Math.max(p[k],p[k+1],p[k+2])>48||p[k+2]>24&&p[k]<10)hits++
   }
   return hits>=6
  }
  function joined(i,j,vertical){
   for(let d=-4;d<=3;d++){
    let n=0
    for(let q=1;q<=9;q++){
     const k=px(3+(i+(vertical?q/10:0))*step+(vertical?0:d),3+(j+(vertical?0:q/10))*step+(vertical?d:0))
     if((size===12||p[k-8*(vertical?w:1)]<20&&p[k+8*(vertical?w:1)]<20)&&p[k]>=22&&p[k]<92&&p[k]-p[k+1]>=3&&p[k+2]<50&&p[k+1]>12)n++
    }
    if(n>=(!vertical&&!occupied(i,j+1)?4:8))return false
   }
   return true
  }
  // Reuse a match only when the item pixels and extent are unchanged.
  const cache=mixedPage.cache??=new Map()
  if(cache.size>1200)cache.clear()
  for(let j=0;j<size;j++)for(let i=0;i<size;i++){
   if(!occupied(i,j))continue
   // A numbered orb is a single cell, even when the divider is obscured.
   const u0=3+(i+.5)*step,v0=3+(j+.5)*step
   const numbered=size===24&&orb(u0,v0)&&compactCount(u0,v0)
   let a=1
   while(!numbered&&a<4&&occupied(i+a,j)&&joined(i+a,j,false))a++
   let b=1
   while(!numbered&&a<=2&&b<4&&occupied(i,j+b)&&(joined(i,j+b,true)||a===2&&joined(i+1,j+b,true)))b++
   for(let u=0;u<a;u++)for(let v=0;v<b;v++)used.add((j+v)*size+i+u)
   const cx=3+(i+a/2)*step,cy=3+(j+b/2)*step
   let hash=2166136261
   for(let v=1;v<b*step;v+=2)for(let u=1;u<a*step;u+=2){
    const k=px(3+i*step+u,3+j*step+v)
    hash=Math.imul(hash^(p[k]<<16|p[k+1]<<8|p[k+2]),16777619)
   }
   const key=[size,i,j,a,b,hash].join('/')
   let id=cache.get(key)
   if(!id){id=match(cx,cy,a*step,b*step,a*b>1);cache.set(key,id)}
   const single=id.startsWith('unique:')||id.endsWith('-reliquary-key')
   let n=1
   if(size===24&&!single&&id!=='?')n=compactCount(cx,cy)
   else if(id!=='?'&&!single){
    let best=.79;n=null
    for(const dx of [-3,-1,1])for(const dy of [-3,-1,1]){
     const [digits,score]=digitsAt(p,w,x+(cx+dx)*z,y+(cy+dy)*z,step*z/54,true)
     if(+digits>0&&score>.79&&score+.09*digits.length>best){best=score+.09*digits.length;n=+digits}
    }
   }
   add(cx-a*step/2,cy+b*step/2,a*step-1,id,n)
  }
  return {tablet:true,mixed:true,name:size+'×'+size,rows,anchor:[(x+317*z)/w,(y+690*z)/h]}
 }
 return {tablet:true,mixed:true,collection:true,name:'Уникальные',rows,anchor:[(x+555*z)/w,(y+652*z)/h]}
}
