const fs=require('node:fs'),assert=require('node:assert/strict')
const icons=require('../windows/mixed.json'),glyphs=require('../windows/digits.json')
const src=fs.readFileSync('macos/PoE2.py','utf8')
const scan=new Function('glyphs',src.slice(src.indexOf('const altDigits='),src.indexOf('const fragmentPattern='))+fs.readFileSync('macos/Mixed.js','utf8')+';return mixedPage')(glyphs)
const hud=new Function(fs.readFileSync('macos/Tablets.js','utf8')+';return tabletHUD')()
const report=hud({mixed:true,name:'12×12',rows:[{id:'a',n:10},{id:'b',n:1},{id:'?',n:1},{id:'a',n:null}].map(r=>({...r,cell:[0,0,1,1]}))},{a:['Orb',.2],b:['Item',3,'Unique',4]},['Div',1],'Div','Test',new Intl.NumberFormat('en-US'))
assert.equal(report.info.value,'≈ 5–6 Div')
assert.equal(report.info.missing,2)
assert.equal(scan(new Uint8Array(660*810*4),660,810,icons),null)
for(const arg of process.argv.slice(2)){
 const [path,name,count]=arg.split(',')
 const raw=fs.readFileSync(path),i=raw.indexOf(10),[w,h]=raw.slice(0,i).toString().split(' ').map(Number)
 const page=scan(raw.slice(i+1),w,h,icons)
 if(name==='abyss'){
  assert.equal(page,null)
  const fit=new Function('p','w','h',src.match(/const apattern=.*?\n/)[0]+src.slice(src.indexOf('function socketFit'),src.indexOf('function alignPage'))+';return socketFit(p,w,h,apattern,21,"abyss")')(raw.slice(i+1),w,h)
  assert.ok(fit)
  console.log('Abyss',fit)
  continue
 }
 if(page?.collection)page.rows=page.rows.filter(r=>!r.partial||r.id!=="?")
 console.log(path,page?.name,page?.rows.length,page?.rows.filter(r=>r.id!=='?').map(r=>[r.id,r.n]))
 if(name==="collection"){
  assert.equal(page.collection,true)
  assert.deepEqual(page.rows.map(r=>r.id),count.split('|').map(k=>'unique:'+k))
  assert.ok(page.rows.every(r=>r.n===1))
  continue
 }
 if(name==="quadOrbs"){
  assert.equal(page.name,'24×24')
  for(const [id,n] of [['chaos',1],['exalted',20],['alch',20]])assert.ok(page.rows.some(r=>r.id===id&&r.n===n))
  continue
 }
 if(name==="keys"){assert.equal(page.rows.length,+count);assert.ok(page.rows.every(r=>r.id.endsWith("-reliquary-key")&&r.n===1));assert.equal(new Set(page.rows.map(r=>r.id)).size,+arg.split(",")[3]);continue}
 if(name){assert.equal(page?.name,name);assert.equal(page.rows.length,+count)}
}
