// All preview art comes from the same paths that produce the Windows cursors.
const { createCanvas, loadImage } = require('@napi-rs/canvas');
const fs = require('node:fs'), path = require('node:path');
const sharp = require('sharp');
const { definitions, arrows, out, sprite, normal } = require('../art/art.cjs');
const dest = path.resolve(__dirname, '../docs/art');
const assets = path.resolve(__dirname, '../src/assets');
const preview = d => path.join(out, 'PNG/256px', d.base + '.png');
const asset = f => path.join(dest, f);
async function setupStrip(arrow) {
  const strip=createCanvas(1482,324), ctx=strip.getContext('2d');
  ctx.fillStyle='#ff612e';ctx.fillRect(0,0,strip.width,strip.height);
  ctx.fillStyle='rgba(70,24,0,.20)';
  for(let x=6;x<strip.width;x+=30) for(let y=10;y<strip.height;y+=30)
    ctx.fillRect(x,y,3.6,3.6);
  const selected=[1,15,6,11,4,17];
  for (const d of [arrow,...definitions.slice(1)]) {
    const p=selected.indexOf(d.index);
    if(p>=0) {
      const cursor=await loadImage(preview(d)), s=228;
      ctx.drawImage(cursor,(p+.5)*230+51-s/2-(d.index===17?18:0),162-s/2+(d.index===17?16:0),s,s);
    }
  }
  const name=arrow.variant==='Large'?'strip.png':'strip-small.png';
  fs.writeFileSync(path.join(assets,name),strip.toBuffer('image/png'));
}
async function render() {
  fs.mkdirSync(dest, { recursive: true });
  fs.mkdirSync(asset('native'), {recursive:true});
  for (const a of arrows) await setupStrip(a);
  const small=arrows[1];
  fs.copyFileSync(preview(small),asset('Arrow-Small.png'));
  fs.copyFileSync(path.join(out,'PNG/48px',small.base+'.png'),asset('native/Arrow-Small.png'));
  for (const d of definitions) {
    fs.copyFileSync(preview(d),asset(d.name+'.png'));
    fs.copyFileSync(path.join(out,'PNG/48px',d.base+'.png'),asset('native/'+d.name+'.png'));
    if(d.animated) {
      const frames=[];
      for(let j=0;j<18;j++)frames.push({input:await sharp(sprite(d,j/18)).resize(160,160).png().toBuffer(), left:j*160,top:0});
      await sharp({create:{width:160*18,height:160,channels:4,background:'#0000'}})
        .composite(frames).png().toFile(asset(d.name+'-strip.png'));
    }
  }
  const svg='<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 32 32"><path d="'+normal+'" fill="#101010" stroke="#fff" stroke-width="2.68" stroke-linejoin="round" paint-order="stroke"/></svg>';
  fs.writeFileSync(asset('tip.svg'),svg+'\n');
}
render().catch(e=>{ console.error(e); process.exitCode=1; });
