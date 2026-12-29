const assert=require('node:assert/strict')
const src=require('node:fs').readFileSync('macos/PoE2.py','utf8')
const hud=new Function('tab',`
const auto=true,matched=true,reading=false,data={divine:['Divine',1],cheap:['Cheap',.009],limit:['Limit',.01]},y={value:'divine'},l={value:'Standard'}
const panelAnchor=()=>null,pinned=()=>false
${src.slice(src.indexOf('function ratesHUD('),src.indexOf('function begin(r,type)'))}
return ratesHUD()`)
const cell=[0,0,1,1]
const cheap={cell,detected:'cheap',n:1}
const result=hud({rows:[{...cheap,empty:true},cheap,cheap,{cell,detected:'limit',n:1},{cell,detected:'unknown',n:1}]})
assert.deepEqual(result.cells.map(r=>r[4]),['','0','0','0.01 Div','?'])
assert.equal(result.info.value,'≈ 0.028 Div')
assert.equal(result.info.count,4)
assert.equal(result.info.missing,1)
assert.equal(hud({rows:[{...cheap,n:2}]}).cells[0][4],'0.018 Div')
console.log('Price label tests passed')
