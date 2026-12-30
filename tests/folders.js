const fs=require('node:fs'),assert=require('node:assert/strict')
const s=fs.readFileSync('macos/PoE2.py','utf8')
function part(a,b){return s.slice(s.indexOf(a),s.indexOf(b,s.indexOf(a)))}
const check=new Function('p','w','h','folder',`
let lastScan=0,notice={},calc=()=>{},data={},ctx=c=>c
const frame={width:w,height:h,getImageData(x,y,l,n){return {data:l===w?p:Buffer.concat(Array.from({length:n},(_,i)=>p.slice(i*w*4,(i*w+l)*4)))} }}
`+part('const pattern=','function locate(')+part('const altDigits=','function runeHeader')+part('function socketFit','function alignPage')+part('function stashOpen','function clearStash')+part('const fixedSlots=','function classify(')+'function coords(c,b){return b.map((v,i)=>v*(i%2?c.height:c.width))}'+`
const {layout,n}=extras.essences,fit=socketFit(p,w,h,layout,n,'essences')
if(!fit||folder&&!stashOpen(frame))throw Error('Missing stash')
const tab={gridPreset:'essences',rows:layout.slice(0,n).map(([x,y,id],slot)=>({id,slot,cell:[(fit.a+x-27)/w,(fit.b+y-27)/h,54/w,54/h]}))}
readGrid(frame)
return tab.rows.map(r=>r.n)
`)
for(const path of process.argv.slice(2)){
 const b=fs.readFileSync(path),i=b.indexOf(10),[w,h]=b.slice(0,i).toString().split(' ').map(Number)
 const folder=path.includes('f64d')
 const values=check(b.slice(i+1),w,h,folder)
 console.log(path,values.join(','))
 if(folder)assert.equal(values[2],25)
 else assert.deepEqual([values[25],values[46],values[78]],[1,20,1])
}
