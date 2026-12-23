'use strict';
const assert = require('node:assert/strict');
const fs = require('node:fs');
const path = require('node:path');
const {createHash} = require('node:crypto');
const zlib = require('node:zlib');
const { definitions, allFiles, arrows, smallVariants, assetName, hotspot, out, poses } = require('../art/art.cjs');
const root = path.resolve(__dirname, '..');
const bytes = (...names) => fs.readFileSync(path.join(...names));
const at = (b, off) => b.readUInt32LE(off);
const same = (a, b, what) => assert.ok(a.equals(b), what + ' differs from its checked-in copy');
const statics = new Map();
let rendered=0;
function verifyCUR(cur, info) {
  assert.equal(at(cur, 0), 0x20000);
  const sizes = info.animated ? [64,56,48,40,32] : poses;
  assert.equal(cur.readUInt16LE(4), sizes.length);
  let pos=6+sizes.length*16;
  sizes.forEach((n,i)=>{
    const p=6+16*i;
    assert.equal(cur[p],n);
    assert.equal(cur[p+1],n);
    const [x,y]=hotspot(info,n);
    assert.equal(cur.readUInt16LE(p+4),x);
    assert.equal(cur.readUInt16LE(p+6),y);
    assert(x>=0 && x<n && y>=0 && y<n);
    assert.equal(at(cur,p+12),pos);
    assert.equal(at(cur,pos),40);
    assert.equal(at(cur,pos+4),n);
    assert.equal(at(cur,pos+8),2*n);
    assert.equal(cur.readUInt16LE(pos+14),32);
    const alpha=(px,py)=>cur[pos+40+4*((n-py-1)*n+px)+3];
    if(info.name==='Hand')
      for (const xx of [x-1,x]) for (const yy of [y-1,y]) assert.equal(alpha(xx,yy),0);
    if(info.name==='Arrow'){
      assert(alpha(x,y)>120);
      statics.set(info.variant+n,cur.subarray(pos,pos+at(cur,p+8)));
    }
    if(info.variant){
      assert(alpha(x,y)>=200,info.base+' tip is too faint at '+n);
      if(info.name!=='UpArrow')assert.deepEqual([x,y],hotspot(arrows[info.variant==='Large'?0:1],n));
    }
    assert.equal(at(cur,p+8),40+n*n*4+n*4*Math.ceil(n/32));
    pos+=at(cur,p+8);
    rendered++;
  });
  assert.equal(pos,cur.length);
}
for (const d of allFiles) {
  const f=d.base+(d.animated?'.ani':'.cur');
  const file=bytes(root,'cursors',f);
  same(file,bytes(out,'Windows',f),f);
  const name = assetName(d)+'.png';
  same(bytes(root,'docs/art',name),bytes(out,'PNG/256px',d.base+'.png'),name);
  same(bytes(root,'docs/art/native',name),bytes(out,'PNG/48px',d.base+'.png'),'Native '+name);
  if(!d.animated){verifyCUR(file,d);continue;}
  assert.equal(file.toString('ascii',0,4),'RIFF');
  assert.equal(file.toString('ascii',8,12),'ACON');
  assert.equal(at(file,4),file.length-8);
  assert.equal(at(file,24),18);
  assert.equal(at(file,28),18);
  assert.equal(at(file,48),3);
  let off=68;
  const animation=new Set();
  for(let i=0;i<18;i++){
    assert.equal(file.toString('ascii',off,off+4),'icon');
    const len=at(file,off+4),cur=file.subarray(off+8,off+8+len);
    verifyCUR(cur,d);
    animation.add(createHash('sha256').update(cur).digest('hex'));
    off+=8+len+(len%2);
  }
  assert.equal(off,file.length);assert.equal(animation.size,18);
}
assert.equal(definitions.length,17);
assert.equal(allFiles.length,23);
assert.equal(rendered,470);
assert.deepEqual(smallVariants.map(d=>d.name),['Arrow','Help','AppStarting','UpArrow','Pin','Person']);
for (const d of smallVariants) {
  const big=definitions[d.index-1];
  assert.equal(big.name,d.name);
  assert.equal(big.variant,'Large');
  assert.equal(big.scale/d.scale,1.25);
  const ext=d.animated?'.ani':'.cur';
  assert(!bytes(root,'cursors',big.base+ext).equals(bytes(root,'cursors',d.base+ext)));
}
assert.equal(definitions[0],arrows[0]);
assert.equal(arrows[0].variant,'Large');
assert.equal(arrows[1].variant,'Small');
assert.equal(arrows[0].scale/arrows[1].scale,1.25);
assert.equal(createHash('sha256').update(bytes(root,'cursors','01-Arrow-Small.cur')).digest('hex'),
  '0427b9cd08aa092c865e97731d08b3111dc01af0747f81c0761902700e4568ed','Small must preserve the original 1.1 artwork and hotspots');
same(bytes(root,'src/assets/tray.ico'),bytes(out,'tray.ico'),'Tray icon');
let tiltCount=0;
for (const arrow of arrows) {
  const table=arrow.variant==='Small'?'frames-small.bin':'frames.bin';
  const frames=bytes(root,'src/assets',table);
  same(frames,bytes(out,table),arrow.variant+' tilt frames');
  assert.equal(frames.toString('ascii',0,4),'TILT');
  assert.equal(at(frames,4),26);
  assert.equal(at(frames,8),10);
  let offset=12;
  for(const size of poses) {
    const n=at(frames,offset),stride=at(frames,offset+4),len=at(frames,offset+8);
    assert.equal(n,size);
    offset+=12;
    const raw=zlib.gunzipSync(frames.subarray(offset,offset+len));
    const normal=statics.get(arrow.variant+n);
    assert.equal(stride,4+normal.length);
    assert.equal(raw.length,53*stride);
    for (let i=0;i<53;i++){
      const f=raw.subarray(i*stride,(i+1)*stride);
      const [x,y]=hotspot(arrow,n);
      assert.equal(f.readUInt16LE(0), x);
      assert.equal(f.readUInt16LE(2), y);
      assert(f[44+4*((n-y-1)*n+x)+3] >= 200);
      if(i===26)same(normal,f.subarray(4),arrow.variant+' neutral frame at '+n);
      tiltCount++;
    }
    offset+=len;
  }
  assert.equal(offset,frames.length);
}
assert.equal(tiltCount,1060);
console.log('17 roles, six arrow pairs, 23 files, 470 embedded cursor images and 1,060 tilt frames passed.');
