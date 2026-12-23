'use strict';
const assert = require('node:assert/strict');
const fs = require('node:fs');
const path = require('node:path');
const zlib = require('node:zlib');
const { definitions, hotspot, out, poses } = require('../art/art.cjs');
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
      statics.set(n,cur.subarray(pos,pos+at(cur,p+8)));
    }
    if(info.name==='UpArrow')assert(alpha(x,y)>120);
    assert.equal(at(cur,p+8),40+n*n*4+n*4*Math.ceil(n/32));
    pos+=at(cur,p+8);
    rendered++;
  });
  assert.equal(pos,cur.length);
}
for (const d of definitions) {
  const f=d.base+(d.animated?'.ani':'.cur');
  const file=bytes(root,'cursors',f);
  same(file,bytes(out,'Windows',f),f);
  same(bytes(root,'docs/art',d.name+'.png'), bytes(out,'PNG/256px',d.base+'.png'),d.name+'.png');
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
    animation.add(require('node:crypto').createHash('sha256').update(cur).digest('hex'));
    off+=8+len+(len%2);
  }
  assert.equal(off,file.length);assert.equal(animation.size,18);
}
assert.equal(definitions.length,17);
assert.equal(rendered,330);
const frames=bytes(root,'src/assets/frames.bin');
same(frames,bytes(out,'frames.bin'),'Tilt frames');
same(bytes(root,'src/assets/tray.ico'),bytes(out,'tray.ico'),'Tray icon');
assert.equal(frames.toString('ascii',0,4),'TILT');
assert.equal(at(frames,4),26);
assert.equal(at(frames,8),10);
let offset=12;
for(const size of poses) {
  const n=at(frames,offset),stride=at(frames,offset+4),len=at(frames,offset+8);
  assert.equal(n,size);
  offset+=12;
  const raw=zlib.gunzipSync(frames.subarray(offset,offset+len));
  assert.equal(raw.length,53*stride);
  for (let i=0;i<53;i++){
    const f=raw.subarray(i*stride,(i+1)*stride);
    const [x,y]=hotspot(definitions[0],n);
    assert.equal(f.readUInt16LE(0), x);
    assert.equal(f.readUInt16LE(2), y);
    assert(f[44+4*((n-y-1)*n+x)+3] > 120);
    if(i===26)same(statics.get(n),f.subarray(4),'Neutral frame at '+n);
  }
  offset+=len;
}
assert.equal(offset,frames.length);
console.log('17 cursor files, 330 embedded cursor images and 530 tilt frames passed.');
