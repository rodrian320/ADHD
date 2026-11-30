import fs from 'node:fs';
import {MeshoptSimplifier} from 'meshoptimizer';
await MeshoptSimplifier.ready;
const names=fs.readFileSync(new URL('./data/names.txt',import.meta.url),'utf8').trim().split(String.fromCharCode(10)).map(s=>s.trim());
const results=[];
for(let i=0;i<names.length;i++){
 const b=fs.readFileSync(new URL('./data/'+i+'.bin',import.meta.url));
 const nv=b.readUInt32LE(0), ni=b.readUInt32LE(4);
 const p=new Float32Array(b.buffer,b.byteOffset+8,nv*3);
 const a=new Float32Array(b.buffer,b.byteOffset+8+nv*12,nv*5);
 const ix=new Uint32Array(b.buffer,b.byteOffset+8+nv*32,ni);
 const [out,error]=MeshoptSimplifier.simplifyWithAttributes(ix,p,3,a,5,[.1,.1,.1,1,1],null,Math.floor(ni*.15/3)*3,.003);
 fs.writeFileSync(new URL('./data/'+i+'.indices',import.meta.url),Buffer.from(out.buffer,out.byteOffset,out.byteLength));
 results.push({name:names[i],before:ni/3,after:out.length/3,error});
}
fs.writeFileSync(new URL('./results.json',import.meta.url),JSON.stringify(results,null,2));
console.log(JSON.stringify(results));

