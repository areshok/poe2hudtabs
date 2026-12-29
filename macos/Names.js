// Only title strips are sent to the local Vision helper.
const titleCache=new Map(),titleIndex=new Map()
function titleKey(text){return text.toLowerCase().replaceAll('ё','е').replace(/[^a-zа-я0-9]/g,'')}
for(const [en,ru] of Object.entries(itemNames)){
 for(const name of [en,ru]){
  const key=titleKey(name),id='unique:'+en
  titleIndex.set(key,titleIndex.has(key)&&titleIndex.get(key)!==id?null:id)
 }
}
function resolveTitle(text){
 const key=titleKey(text)
 if(titleIndex.has(key))return titleIndex.get(key)
 if(key.length<8)return null
 let found=null
 for(const [name,id] of titleIndex){
  if(!id||Math.abs(key.length-name.length)>1)continue
  let i=0
  while(i<key.length&&key[i]===name[i])i++
  if(key.slice(i+Number(key.length>=name.length))!==name.slice(i+Number(name.length>=key.length)))continue
  if(found&&id!==found)return null
  found=id
 }
 return found
}
async function readTitles(page,p,w){
 const pending=[]
 for(const row of page.rows){
  if(!row.title)continue
  const [x,y,z]=row.title,strip=new Uint8Array(140*34)
  for(let j=0;j<34;j++)for(let i=0;i<140;i++){
   const k=4*(Math.round(y+j*z)*w+Math.round(x+i*z))
   strip[j*140+i]=Math.min(255,Math.max(0,(p[k]-54)*2))
  }
  const key=String.fromCharCode(...strip)
  if(titleCache.has(key)){row.id=titleCache.get(key)||row.id;continue}
  pending.push({row,key,strip})
 }
 if(!pending.length)return
 const c=document.createElement('canvas')
 c.width=640;c.height=pending.length*192
 const g=c.getContext('2d'),img=g.createImageData(c.width,c.height)
 img.data.fill(255)
 pending.forEach(({strip},n)=>{
  for(let y=0;y<136;y++)for(let x=0;x<560;x++){
   const k=4*((n*192+28+y)*640+40+x)
   img.data[k]=img.data[k+1]=img.data[k+2]=255-strip[(y>>2)*140+(x>>2)]
  }
 })
 g.putImageData(img,0,0)
 const r=await fetch('/titles',{method:'POST',body:await new Promise(ok=>c.toBlob(ok)),signal:AbortSignal.timeout(3500)})
 if(!r.ok)return
 const lines=await r.json()
 if(titleCache.size>100)titleCache.clear()
 pending.forEach(({row,key},i)=>{
  const text=lines.filter(a=>Math.floor((1-a[1])*pending.length)===i).sort((a,b)=>b[1]-a[1]).map(a=>a[0]).join(' ')
  const id=resolveTitle(text)
  titleCache.set(key,id)
  if(id)row.id=id
 })
}
