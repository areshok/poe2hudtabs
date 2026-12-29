const fs=require('node:fs'),assert=require('node:assert/strict')
const names=require('../windows/names.json')
const resolve=new Function('itemNames',fs.readFileSync('macos/Names.js','utf8')+';return resolveTitle')(names)
for(const [en,ru] of Object.entries(names)){
 assert.equal(resolve(en),'unique:'+en)
 assert.equal(resolve(ru),'unique:'+en)
}
assert.equal(resolve('NightwaIker'),'unique:Nightwalker')
assert.equal(resolve('???'),null)
assert.equal(resolve('Неизвестный предмет'),null)
console.log(Object.keys(names).length,'bilingual names passed')
