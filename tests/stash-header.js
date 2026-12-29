const assert=require('node:assert/strict')
const src=require('node:fs').readFileSync('macos/PoE2.py','utf8')
const stashOpen=new Function('ctx',src.match(/function stashOpen[\s\S]*?\n}/)[0]+';return stashOpen')(c=>c)
for(const height of [720,1080]){
 const w=Math.round(height*.46),data=new Uint8ClampedArray(w*height*4)
 const frame={height,width:Math.round(height*16/9),getImageData:()=>({data})}
 const paint=(x,y,rgb)=>data.set(rgb,4*(x+y*w))
 const z=height/1080
 for(let y=Math.round(55*z);y<=80*z;y++)for(let x=Math.round(200*z);x<445*z;x++)paint(x,y,[240,199,112])
 assert.equal(stashOpen(frame),false,'Gold title without tabs')
 for(const x of [14,21])for(let dy=0;dy<3;dy++)paint(Math.round(x*z),Math.round(104*z)+dy,[220,200,160])
 assert.equal(stashOpen(frame),true,'Stash tab arrow')
}
