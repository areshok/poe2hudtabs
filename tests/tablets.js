const assert=require('node:assert/strict'),fs=require('node:fs')
const {tabletPage,readTabletPage,tabletHUD}=new Function(fs.readFileSync('macos/Tablets.js','utf8')+';return {tabletPage,readTabletPage,tabletHUD}')()
const templates=require('../windows/tablets.json')
const fmt=new Intl.NumberFormat('en-US',{maximumFractionDigits:3,useGrouping:false})
const data={item:['Irradiated Tablet',.106,'PrecursorTablets',.1767]},base=['Div',1]
function report(rows){
 return tabletHUD({rows:rows.map(r=>({...r,cell:[0,0,1,1]})),name:'Page',anchor:[0,0]},data,base,'Div','Test',fmt)
}
assert.equal(report([{id:'item'},{id:'item'}]).info.value,'0.212–0.353 Div')
assert.equal(report([]).info.value,'0 Div')
assert.equal(report([{id:'?'}]).info.missing,1)
assert.equal(report([{id:'item'},{id:'?'}]).info.value,'≈ 0.106–0.177 Div')
// Synthetic header with six different active tabs. No player screenshots are stored.
const w=650,h=740,p=new Uint8Array(w*h*4)
function set(x,y,r,g,b){p.set([r,g,b,255],(y*w+x)*4)}
templates['@header'].forEach((v,j)=>set(70+62*Math.floor(j/25)+j%5*5-10,168+Math.floor(j%25/5)*5-10,v,v,v))
for(let selected=1;selected<=6;selected++){
 for(let k=0;k<6;k++)for(let dx=-16;dx<=16;dx++)for(let dy=71;dy<=76;dy++)set(170+k*60+dx,168+dy,0,k+1===selected?110:52,0)
 for(let k=0;k<9;k++)for(let dx=-13;dx<=13;dx++)for(let dy=17;dy<=23;dy++)set(70+62*k+dx,168+dy,k===8?200:65,60,35)
 const f=tabletPage(p,w,h,templates)
 assert.equal(f.page,selected);assert.equal(f.kind,8)
 assert.equal(readTabletPage(p,w,h,f,templates).rows.length,0)
}
for(const path of process.argv.slice(2)){
 const raw=fs.readFileSync(path),i=raw.indexOf(10),[width,height]=raw.subarray(0,i).toString().split(' ').map(Number),pixels=raw.slice(i+1)
 const f=tabletPage(pixels,width,height,templates)
 if(!f){console.log(path,'not tablets');continue}
 const result=readTabletPage(pixels,width,height,f,templates)
 console.log(path,result.name,result.rows.length,result.rows.filter(r=>r.id==='?').length)
}
console.log('Page totals and selection passed')
