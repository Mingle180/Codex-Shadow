// Compile the cursor artwork into the data table consumed by Motion.cs.
const fs=require('node:fs'),path=require('node:path'),z=require('node:zlib'),assert=require('node:assert/strict');
const root=__dirname;
const {surface,ink,normal,S,out,arrows,poses,hotspot,paintArrow}=require(path.join(root,'art.cjs'));
const {buildFrame}=require(path.join(root,'compile.cjs'));
const limit=26;
function render(arrow,angle) {
 const [dst,d]=surface(), [glyph,c]=surface();
 paintArrow(c,arrow,angle);
 d.resetTransform();d.shadowColor='rgba(0,0,0,.36)';d.shadowBlur=1.85*S;
 d.shadowOffsetY=1.02*S;d.shadowOffsetX=.26*S;d.drawImage(glyph,0,0);
 return dst.toBuffer('image/png');
}
function u32(n){const b=Buffer.alloc(4);b.writeUInt32LE(n);return b}
async function generate(arrow){
 const parts=poses.map(()=>[]),orig=fs.readFileSync(path.join(out,'Windows',arrow.base+'.cur'));
 let minAlpha=255;
 for(let angle=-limit;angle<=limit;angle++){
  const frame=await buildFrame(arrow,1,render(arrow,angle));
  if(!angle) assert(frame.equals(orig),'Neutral does not match installed cursor');
  for(const [i,n] of poses.entries()){
   const p=6+i*16, off=frame.readUInt32LE(p+12), len=frame.readUInt32LE(p+8);
   const x=frame.readUInt16LE(p+4),y=frame.readUInt16LE(p+6);
   assert.deepEqual([x,y],hotspot(arrow,n));
   const a=frame[off+40+((n-y-1)*n+x)*4+3];
   minAlpha=Math.min(a,minAlpha);
   assert(a>=200,'Faint tip at '+n+'px, '+angle+': '+a);
   parts[i].push(frame.subarray(p+4,p+8),frame.subarray(off,off+len));
  }
 }
 const table=[Buffer.from('TILT'),u32(limit),u32(poses.length)];
 for(const [idx,n] of poses.entries()){
  const bytes=Buffer.concat(parts[idx]),compressed=z.gzipSync(bytes,{level:9});
  assert.equal(bytes.length%(limit*2+1),0);
  table.push(u32(n),u32(bytes.length/(limit*2+1)),u32(compressed.length),compressed);
 }
 const file=arrow.variant==='Large'?'frames.bin':'frames-small.bin';
 fs.writeFileSync(path.join(out,file),Buffer.concat(table));
 console.log(arrow.variant,'validated',poses.length*(2*limit+1),'frames, min tip alpha',minAlpha,'zero angle identical, compressed bytes',fs.statSync(path.join(out,file)).size);
}
(async()=>{
 for(const arrow of arrows)await generate(arrow);
 // A tray icon derived from the same path. Enlarge the artwork inside its icon cell.
 const [icon,c]=surface();c.translate(16,16);c.scale(1.66,1.66);c.rotate(Math.PI/15);
 c.translate(-16,-16);ink(c,normal,1.34);
 const sharp=require('sharp');
 const sizes=[16,20,24,32,40,48,64,128,256],dir=Buffer.alloc(6+16*sizes.length),blocks=[dir];
 dir.writeUInt16LE(1,2);dir.writeUInt16LE(sizes.length,4);
 let off=dir.length;
 for (const [i,n] of sizes.entries()){
  const png=await sharp(icon.toBuffer('image/png')).resize(n,n).png().toBuffer();
  const p=6+16*i;dir[p]=dir[p+1]=n===256?0:n;
  dir.writeUInt16LE(1,p+4);dir.writeUInt16LE(32,p+6);
  dir.writeUInt32LE(png.length,p+8);dir.writeUInt32LE(off,p+12);
  blocks.push(png);off+=png.length;
 }
 fs.writeFileSync(path.join(out,'tray.ico'),Buffer.concat(blocks));
})().catch(e=>{console.error(e);process.exitCode=1});
