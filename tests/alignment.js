// Run with node tests/alignment.js from the repository root.
const fs=require('node:fs'),assert=require('node:assert/strict')
const source=fs.readFileSync('macos/PoE2.py','utf8')
const extract=(start,end)=>source.slice(source.indexOf(start),source.indexOf(end,source.indexOf(start)))
const {socketFit,alignPage,pattern}=new Function(
 'let lastScan=0;'+extract('const pattern=','function locate(')+
 extract('function socketFit(','function matchSockets(')+
 ';return {socketFit,alignPage,pattern}')()
const w=654,h=816,p=new Uint8Array(4*w*h)
assert.equal(socketFit(p,w,h,pattern,49,true),undefined)
for(const [cx,cy] of pattern){
 const i=4*((cy-4)*w+cx-2)
 p[i-28*4+1]=110
 p[i-28*4*w+1]=110
}
const fit=socketFit(p,w,h,pattern,49,true)
assert.ok(fit&&Math.abs(fit.b+4)<=1&&Math.abs(fit.a+2)<=1)
const row={slot:42,cell:[.18,.79,.08,.063],box:[.18,.79,.04,.03],manualCount:9}
const page={gridPreset:true,rows:[row]}
alignPage(page,fit,w,h,pattern,49)
assert.ok(Math.abs((row.cell[1]+row.cell[3])*h-701)<=1)
assert.equal(row.manualCount,9)
assert.equal(row.box[0],row.cell[0])
assert.ok(Math.abs(row.box[2]*w-27)<.001)
console.log('Alignment tests passed')
