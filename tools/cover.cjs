// Optional publication artwork. TYPE_DIR points at the dist/fonts directory of geist 1.10.0.
const {createCanvas,GlobalFonts,Path2D,loadImage}=require('@napi-rs/canvas');
const {normal,definitions,allFiles,out}=require('../art/art.cjs');
const fs=require('node:fs'),p=require('node:path');
const dir=process.env.TYPE_DIR;
if(!dir) throw Error('Specify TYPE_DIR. See CONTRIBUTING.md.');
for (const n of ['Medium','SemiBold','Bold']) GlobalFonts.registerFromPath(p.join(dir,'geist-sans/Geist-'+n+'.ttf'),'G'+n);
GlobalFonts.registerFromPath(p.join(dir,'geist-mono/GeistMono-Regular.ttf'),'GM');
const w=1280,h=468,ink='#151513',orange='#ff632f',ivory='#faf8f2';
const make=(width,height)=>{
  const cv=createCanvas(width,height), c=cv.getContext('2d');
  const text=(s,x,y,size,font='Medium',color=ink,spacing=0,align='left')=>{
    c.save();c.fillStyle=color;c.textAlign=align;
    c.font=size+(/[\u4e00-\u9fff]/.test(s)?'px "Microsoft YaHei"':'px "G'+font+'"');
    c.letterSpacing=spacing+'px';c.fillText(s,x,y);c.restore();
  };
  const line=(x,y,u,v,color=ink,thickness=1)=>{
    c.strokeStyle=color;c.lineWidth=thickness;c.beginPath();c.moveTo(x,y);c.lineTo(u,v);c.stroke();
  };
  const stroke=(x,y,r,a,b,col=ink,thick=1)=>{
    c.strokeStyle=col;c.lineWidth=thick;c.beginPath();c.arc(x,y,r,a,b);c.stroke();
  };
  const dot=(x,y,r,col=ink)=>{
    c.beginPath();c.arc(x,y,r,0,Math.PI*2);c.fillStyle=col;c.fill();
  };
  return {cv,c,text,line,stroke,dot};
};
function marker(c,x,y,scale,degrees){
  const glyph=new Path2D(normal);
  c.save();c.translate(x,y);c.scale(scale,scale);c.rotate(degrees*Math.PI/180);c.translate(-16,-16);
  c.lineJoin='round';c.lineCap='round';c.lineWidth=2.68;c.strokeStyle='#fff';
  c.fillStyle='#fff';c.shadowColor='#4d13034d';c.shadowOffsetY=scale*1.25;
  c.shadowBlur=scale*1.7;c.stroke(glyph);c.shadowColor='transparent';
  c.fill(glyph);c.fillStyle='#080808';c.fill(glyph);c.restore();
}
function base(height){
  const {cv,c,text,line,stroke,dot}=make(w,height);
  const x=952,y=height/2,r=176;
  c.fillStyle=orange;c.fillRect(0,0,w,height);
  for(let i=594;i<w;i+=18)for(let j=8;j<height;j+=18) {
    const d=Math.hypot(x-i,y-j);
    if(d<r+29)continue;
    dot(i,j,1.16,'rgba(55,19,4,'+(.26*Math.min(1,(i-594)/158))+')');
  }
  const mid=height/2;
  text('Codex',58,mid-35,147,'SemiBold',ink,-6.8);
  text('Shadow',58,mid+85,147,'SemiBold',ink,-6.8);
  const bottom=mid+149;
  c.fillStyle=ink;
  for(const i of [0,1])for(const j of [0,1])c.fillRect(68+i*12,bottom-19+j*12,10,10);
  text('17 cursors for Windows',104,bottom,27,'Medium',ink,-.4);
  // Graduated ring and crosshairs indicate rotation even in the still cover.
  for(let i=0;i<120;i++){
    const t=i*Math.PI/60,v=i%5===0,r1=r-(v?18:8);
    if(i%30===0)continue;
    line(x+Math.cos(t)*r1,y+Math.sin(t)*r1,x+Math.cos(t)*r,y+Math.sin(t)*r,v?ink:'#883824',v?2.5:1.25);
  }
  for(let i=0;i<4;i++){
    let t=Math.PI*i/2,u=x+Math.cos(t)*(r-7),v=y+Math.sin(t)*(r-7);
    line(u-8,v,u+8,v,ink,2);line(u,v-8,u,v+8,ink,2);
  }
  return cv;
}
function still(height,file){
  const cv=base(height);
  marker(cv.getContext('2d'),952,height/2,11.95,0);
  fs.writeFileSync(file,cv.toBuffer('image/png'));
}
function animate(){
  const bg=base(h);
  const {cv,c}=make(w,h);
  const walk=t=>t<.38 ? 0 : t<1.36 ? -1*Math.sin((t-.38)*Math.PI/.98)**2 :
    t<2.94 ? Math.sin((t-1.36)*Math.PI/1.58)**2 : t<3.9 ? -1*Math.sin((t-2.94)*Math.PI/.96)**2 : 0;
  let angle=0,speed=0,previous=0;
  for(let frame=0;frame<110;frame++){
    let x;
    for(let j=0;j<4;j++){
      const t=(frame*4+j)/100;
      x=walk(t);const dx=(x-previous)*100;previous=x;
      const target=23*Math.tanh(dx*.64);
      speed+=((target-angle)*562-35*speed)*.01;angle+=speed*.01;
    }
    c.drawImage(bg,0,0);
    marker(c,952+37*x,h/2,11.95,angle);
    fs.writeFileSync('build/motion/'+String(frame).padStart(3,'0')+'.png',cv.toBuffer('image/png'));
  }
}
async function gallery(chinese) {
  const {cv,c,text,line}=make(1440,584);
  const list=[0,14,5,4,6,1,2,3,7,13,15,16,9,8,10,11,12];
  const names=['Normal','Help','Working','Busy','Precision','Text','Handwriting','Unavailable','Vertical','Horizontal','Diagonal ↘','Diagonal ↗','Move','Alternate','Link','Location','Person'];
  for (let i=0;i<18;i++){
    const x=i%6*240,y=Math.floor(i/6)*195;
    const dark=(i%6>=3),title=dark?'#faf8f2':'#232322';
    c.fillStyle=dark?'#252525':'#f3f2ed';c.fillRect(x,y,240,195);
    if(i%6!==0)line(x+.5,y,x+.5,y+195,dark?'#424242':'#dbd9d2');
    if(i>=6)line(x,y+.5,x+240,y+.5,dark?'#424242':'#dbd9d2');
    if(i===17){
      c.fillStyle=orange;c.fillRect(x,y,240,195);
      text('12°  20°  26°',x+120,y+95,27,'SemiBold',ink,-.9,'center');
      text(chinese?'倾斜档位':'Tilt presets',x+120,y+156,21,'Medium',ink,-.3,'center');
      continue;
    }
    const role=definitions[list[i]];
    if(role.variant){
      const size=120, offset=['Arrow','UpArrow'].includes(role.name)?0:8;
      for(const [j,d] of allFiles.filter(d=>d.index===role.index).entries()){
        const asset=await loadImage(p.join(out,'PNG/256px',d.base+'.png'));
        c.drawImage(asset,x+73+99*j-size/2-offset,y+78-size/2+offset,size,size);
      }
      text(chinese?role.label+' · 大 / 小':names[list[i]]+' · L / S',x+120,y+156,21,'Medium',title,-.4,'center');
      continue;
    }
    const d=definitions[list[i]],size=[5,14].includes(list[i])?144:134;
    const asset=await loadImage(p.join(out,'PNG/256px',d.base+'.png'));
    const offset=[1,2,15,16].includes(list[i])?8:0;
    c.drawImage(asset,x+120-size/2-offset,y+78-size/2+offset,size,size);
    text(chinese?d.label:names[list[i]],x+120,y+156,21,'Medium',title,-.4,'center');
  }
  fs.writeFileSync('docs/art/gallery'+(chinese?'-zh':'')+'.png',cv.toBuffer('image/png'));
}
fs.mkdirSync('build/motion',{recursive:true});
still(h,'docs/art/cover.png');
still(640,'docs/art/share.png');
if(process.argv.includes('--animate'))animate();
Promise.all([gallery(false),gallery(true)]).catch(e=>{console.error(e);process.exitCode=1});
