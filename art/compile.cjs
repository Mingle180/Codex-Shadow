const fs=require('fs'),path=require('path'),assert=require('assert/strict');
const {out,allFiles,poses,hotspot,sprite}=require('./art.cjs');
const sharp=require('sharp');
const pngRoot=path.join(out,'PNG'),curRoot=path.join(out,'Windows');
const pngDir=n=>path.join(pngRoot,n+'px');
const animationDir=path.join(out,'animated');
for (const dir of [curRoot,pngDir(256),pngDir(48),animationDir]) fs.mkdirSync(dir,{recursive:true});
// Two animations, each 18 frames at 3/60 second per frame.
const steps=18,jiffies=3;
// CUR entries contain a bottom-up BGRA bitmap and a DWORD-aligned AND mask.
function dib(frame,n) {
  const stride=4*Math.ceil(n/32);
  const b=Buffer.alloc(40+4*n*n+n*stride);
  b.writeUInt32LE(40,0);b.writeInt32LE(n,4);b.writeInt32LE(2*n,8);
  b.writeUInt16LE(1,12);b.writeUInt16LE(32,14);b.writeUInt32LE(b.length-40,20);
  let maxEdge=0, size=0,col=0,deep=0;
  for(let y=0;y<n;y++)for(let x=0;x<n;x++){
    const i=(y*n+x)*4,a=frame[i+3],j=40+4*((n-1-y)*n+x);
    if(!a){b[40+4*n*n+(n-1-y)*stride+(x>>3)]|=128>>(x&7);continue}
    if(y==0||x==0||y==n-1||x==n-1)maxEdge=Math.max(maxEdge,a);
    if(a>150)size++;
    if(a>=10)col=Math.max(col,Math.abs(frame[i]-frame[i+2]));
    if(a>206&&frame[i]<75)deep++;
    b[j]=frame[i+2];b[j+1]=frame[i+1];b[j+2]=frame[i];b[j+3]=a;
  }
  assert(maxEdge<8 && deep>n*n*.01 && size>n*n*.027,'Invisible or clipped sprite '+JSON.stringify({n,deep,size,maxEdge}));
  return {b,col};
}
async function buildFrame(def,idx,source,dest=pngDir) {
 const sizes=def.animated?[64,56,48,40,32]:poses;
 const dir=Buffer.alloc(6+16*sizes.length);
 dir.writeUInt16LE(2,2);dir.writeUInt16LE(sizes.length,4);
 const chunks=[dir];let off=dir.length;
 const master=sharp(source).ensureAlpha();
 const sampling=def.openCenter?{kernel:'lanczos2'}:{};
 const sized=await Promise.all(sizes.map(async n=>master.clone().resize(n,n,sampling).raw().toBuffer()));
 let maxColor=0;
 for(const [i,n] of sizes.entries()){
   const rgba=sized[i];
   if(def.openCenter) {
     for (const x of [n/2-1,n/2])for(const y of [n/2-1,n/2])
       assert(rgba[(y*n+x)*4+3]===0,'center must be fully transparent '+def.name+' '+n+' '+rgba[(y*n+x)*4+3]);
   }
   const {b,col}=dib(rgba,n);const [x,y]=hotspot(def,n);
   maxColor=Math.max(col,maxColor);
   const pos=6+i*16;dir[pos]=dir[pos+1]=n;
   dir.writeUInt16LE(x,pos+4);dir.writeUInt16LE(y,pos+6);
   dir.writeUInt32LE(b.length,pos+8);dir.writeUInt32LE(off,pos+12);
   chunks.push(b);off+=b.length;
   if(n===48){
     const png=await sharp(rgba,{raw:{width:n,height:n,channels:4}}).png().toBuffer();
     if(!idx)fs.writeFileSync(path.join(dest(n),def.base+'.png'),png);
   }
 }
 if(idx===0)console.log(def.name,'tip',hotspot(def,48),'max R/B spread',maxColor);
 if(idx===0||def.animated){
   const filename=def.base+'.png';
   const buf=await master.clone().resize(256,256,sampling).png().toBuffer();
   if(!idx)fs.writeFileSync(path.join(dest(256),filename),buf);
   if(def.animated)fs.writeFileSync(path.join(animationDir,def.base+'-'+idx+'.png'),buf);
 }
 return Buffer.concat(chunks);
}
function container(fourcc,bytes){
 const head=Buffer.alloc(8);head.write(fourcc);head.writeUInt32LE(bytes.length,4);
 return Buffer.concat([head,bytes,Buffer.alloc(bytes.length%2)]);
}
function ani(frames){
 const header=Buffer.alloc(36);
 [36,steps,steps,0,0,32,1,jiffies,1].forEach((v,i)=>header.writeUInt32LE(v,i*4));
 const frameList=container('LIST',Buffer.concat([Buffer.from('fram'),...frames.map(b=>container('icon',b))]));
 return container('RIFF',Buffer.concat([Buffer.from('ACON'),container('anih',header),frameList]));
}
module.exports={buildFrame};
if(require.main===module)(async()=>{
 const targetRole=process.argv[2];
 if(targetRole&&!allFiles.some(d=>d.name===targetRole)) throw Error('Unknown role');
 let index=targetRole?JSON.parse(fs.readFileSync(path.join(out,'manifest.json'),'utf8')):[];
 for(const [number,d] of allFiles.entries()){
    if(targetRole && d.name!==targetRole)continue;
    const frames=[];
    for(let j=0;j<(d.animated?steps:1);j++) frames.push(await buildFrame(d,j,sprite(d,j/steps)));
    const file=d.base+(d.animated?'.ani':'.cur');
    fs.writeFileSync(path.join(curRoot,file),d.animated?ani(frames):frames[0]);
    index[number]={file,role:d.name,variant:d.variant,label:d.label,frames:frames.length,hotspots:Object.fromEntries((d.animated?[64,56,48,40,32]:poses).map(n=>[n,hotspot(d,n)]))};
 }
 fs.writeFileSync(path.join(out,'manifest.json'),JSON.stringify(index,null,2));
})().catch(e=>{console.error(e);process.exitCode=1});
