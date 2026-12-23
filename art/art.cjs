const {createCanvas,Path2D} = require('@napi-rs/canvas');
const path = require('node:path');
const out=path.resolve(__dirname, '..', 'build', 'art');
const definitions=[
  ['Arrow','正常选择',8.85,8.85],
  ['Help','帮助选择',8.85,8.85],
  ['AppStarting','后台运行',8.85,8.85],
  ['Wait','忙碌',16,16],
  ['Crosshair','精确选择',16,16],
  ['IBeam','文本选择',16,16],
  ['NWPen','手写',7.65,24.35],
  ['No','不可用',16,16],
  ['SizeNS','垂直调整',16,16],
  ['SizeWE','水平调整',16,16],
  ['SizeNWSE','对角调整 ↘',16,16],
  ['SizeNESW','对角调整 ↗',16,16],
  ['SizeAll','移动',16,16],
  ['UpArrow','候选选择',16,6.9],
  ['Hand','链接选择',16,16],
  ['Pin','位置选择',8.85,8.85],
  ['Person','人员选择',8.85,8.85]
].map(([name,label,x,y],i)=>({name,label,x,y,index:i+1,base:String(i+1).padStart(2,'0')+'-'+name,animated:(i===2||i===3),openCenter:name==='Hand'}));
const poses=[128,112,96,80,72,64,56,48,40,32];
const tipAt={128:[36,35],112:[31,31],96:[27,26],80:[22,22],72:[20,20],64:[18,17],56:[16,15],48:[13,13],40:[11,11],32:[9,9]};
// Every use of the normal outline shares one optical scale. Badges keep their
// own stroke weights and move slightly outward on the larger arrow.
const badges={Help:[.55,-2.7],AppStarting:[.55,-2.55],Pin:[.6,-.65],Person:[.65,-1.25]};
const largeScale=1.25;
const smallVariants=[];
for(const d of definitions){
 if(d.name!=='Arrow' && d.name!=='UpArrow' && !badges[d.name])continue;
 smallVariants.push({...d,base:d.base+'-Small',variant:'Small',scale:1});
 d.base+='-Large';d.variant='Large';d.scale=largeScale;
 const cy=d.name==='UpArrow'?16.85:16;
 d.x=16+(d.x-16)*largeScale;
 d.y=cy+(d.y-cy)*largeScale;
}
const arrows=[definitions[0],smallVariants[0]];
const allFiles=[...definitions,...smallVariants];
const assetName=d=>d.name+(d.variant==='Small'?'-Small':'');
// A single ring keeps the link target visible at the smallest Windows size.
function drawB2(ctx){
 const scale=.915, weight=1.328125*scale+.17, width=2*weight;
 const radius=8.0078125*scale+weight/2-width/2;
 ctx.beginPath();ctx.arc(16,16,radius,0,Math.PI*2);ctx.closePath();
 ctx.strokeStyle='#fff';ctx.lineWidth=width+1.92;ctx.stroke();
 ctx.strokeStyle='#000';ctx.lineWidth=width;ctx.stroke();
}
function clearCenter(ctx){
 ctx.save();
 ctx.globalCompositeOperation='destination-out';
 ctx.shadowColor='transparent';
 ctx.beginPath();ctx.arc(16,16,1.6,0,Math.PI*2);
 ctx.fillStyle='#000';ctx.fill();ctx.restore();
}
function hotspot(def,n){
 return (def.x===8.85 && tipAt[n])||[Math.round(def.x*n/32),Math.round(def.y*n/32)];
}
// Shared 32-DIP arrow outline, supersampled for fractional display scales.
const normal='M9.36 11.32 C8.86 9.97 10.12 8.83 11.51 9.32 L21.72 12.97 C23.18 13.49 23.1 15.31 21.62 15.71 L17.98 16.68 Q16.89 16.98 16.61 18.08 L15.65 21.67 C15.25 23.18 13.41 23.22 12.9 21.76 Z';
const S=12, U=32, W=S*U;
const black='#000', white='#fff';
function surface(){
 const canvas=createCanvas(W,W);
 const ctx=canvas.getContext('2d');
 ctx.scale(S,S);ctx.lineCap='round';ctx.lineJoin='round';
 return [canvas,ctx];
}
function line(ctx, d, color, thickness) {
 ctx.lineWidth=thickness;ctx.strokeStyle=color;
 ctx.stroke(typeof d==='string'?new Path2D(d):d);
}
function shape(ctx,d,color){
 ctx.fillStyle=color;ctx.fill(typeof d==='string'?new Path2D(d):d);
}
function circle(x,y,r){let p=new Path2D();p.arc(x,y,r,0,2*Math.PI);p.closePath();return p}
function ink(ctx,d,trim=1.28){
 line(ctx,d,white,trim*2);shape(ctx,d,white);shape(ctx,d,black);
}
function strokes(ctx,ds,w,trim=1.22){
 for(const d of ds) line(ctx,d,white,w+2*trim);
 for(const d of ds) line(ctx,d,black,w);
}
function spinning(ctx,x,y,r,w,phase){
 const p=new Path2D();
 const t=-Math.PI*.38+Math.PI*2*phase;
 p.arc(x,y,r,t,t+Math.PI*1.45);
 const a=t+Math.PI*1.72;
 const dot=circle(x+Math.cos(a)*r,y+Math.sin(a)*r,w*.47);
 line(ctx,p,white,w+2.2);line(ctx,dot,white,2.18);shape(ctx,dot,white);
 line(ctx,p,black,w);shape(ctx,dot,black);
}
function arrowhead(ctx,angle,reach,span,back,offset=0) {
 const d=new Path2D();
 const h=reach,t=span,b=back;
 d.moveTo(-.97,-h+.44);
 d.quadraticCurveTo(0,-h-.43,.97,-h+.44);
 d.lineTo(t-.46,-b-1.97);
 d.bezierCurveTo(t+.6,-b-1.11,t+.18,-b,t-1.04,-b);
 d.lineTo(-t+1.04,-b);
 d.bezierCurveTo(-t-.18,-b,-t-.6,-b-1.11,-t+.46,-b-1.97);
 d.closePath();
 const f=new Path2D();
 f.addPath(d,{a:Math.cos(angle),b:Math.sin(angle),c:-Math.sin(angle),d:Math.cos(angle),e:16,f:16+offset});
 return f;
}
function resize(ctx,which) {
 let angle=0,reach=8.55,span=4.22,back=3.14;
 if(which==='SizeWE')angle=Math.PI/2;
 if(which==='SizeNWSE'||which==='SizeNESW'){
  angle=(which==='SizeNWSE'?-1:1)*Math.PI/4;
  reach=9.38;back=4.08;span=4.18;
 }
 let dirs=[angle,angle+Math.PI];
 if(which==='SizeAll'){dirs=[0,Math.PI*.5,Math.PI,Math.PI*1.5];reach=9;span=3.16;back=4.42;}
 const segments=dirs.map(a=>[Math.sin(a),-Math.cos(a)]);
 const axes=segments.map(([x,y])=>'M16 16 L'+(16+x*(reach-3.18))+' '+(16+y*(reach-3.18)));
 const heads=dirs.map(a=>arrowhead(ctx,a,reach,span,back));
 const thick=which==='SizeAll'?2.15:2.46;
 const rim=which==='SizeAll'?1.14:1.22;
 for(const axis of axes)line(ctx,axis,white,thick+2*rim);
 for(const head of heads){line(ctx,head,white,2*rim);shape(ctx,head,white)}
 for(const axis of axes)line(ctx,axis,black,thick);
 for(const head of heads)shape(ctx,head,black);
}
function paint(ctx,key,p){
 switch(key) {
 case 'Help':
  ink(ctx,circle(22.1,10.35,5.05),1.08);
  line(ctx,'M20.2 9.13 C20.25 6.79 24.17 6.79 24.05 9.02 C24.03 10.25 22.12 10.15 22.12 11.35',white,1.47);
  shape(ctx,circle(22.12,13.26,.83),white);break;
 case 'AppStarting':spinning(ctx,22.48,10.1,3.97,2.16,p);break;
 case 'Wait':spinning(ctx,16,16,6.48,2.98,p);break;
 case 'Crosshair':
  strokes(ctx,['M16 7.27 L16 13.39','M16 18.61 L16 24.73','M7.27 16 L13.39 16','M18.61 16 L24.73 16'],1.86,1.03);
  break;
 case 'IBeam':
  ctx.save();
  ctx.translate(16,16);
  ctx.scale(.85,.85);
  ctx.translate(-16,-16);
  strokes(ctx,['M16 9V23','M12.25 7.6 Q16 7.6 16 10.1 Q16 7.6 19.75 7.6','M12.25 24.4 Q16 24.4 16 21.9 Q16 24.4 19.75 24.4'],1.79,1.08);
  ctx.restore();
  break;
 case 'NWPen':
  ink(ctx,'M7.9 23.1 L8.93 18.72 Q9.08 18.12 9.53 17.66 L19.56 7.63 Q21.14 6.05 22.73 7.63 L24.37 9.27 Q25.95 10.86 24.37 12.44 L14.34 22.47 Q13.88 22.92 13.28 23.07 L8.9 24.1 Q7.59 24.41 7.9 23.1 Z',1.17);
  line(ctx,'M18.3 8.58 L23.42 13.7 M9.1 17.65 L14.35 22.9',white,1.28);
  break;
 case 'No':strokes(ctx,[circle(16,16,7.05),'M11 11L21 21'],2.68,1.18);break;
 case 'SizeNS':case 'SizeWE':case 'SizeNWSE':case 'SizeNESW':case 'SizeAll':resize(ctx,key);break;
 case 'Hand':drawB2(ctx);break;
 case 'Pin':
  ink(ctx,'M22.32 16.84 C20.61 15.09 17.75 11.65 17.75 9.25 A4.69 4.69 0 1 1 27.13 9.25 C27.13 11.65 24.27 15.09 22.56 16.84 Q22.44 16.97 22.32 16.84Z',1.1);
  shape(ctx,circle(22.44,9.22,1.83),white);break;
 case 'Person':
  // Scale the person around the lower rim so the arrow's lower arc stays clear.
  ctx.save();
  ctx.translate(22.44,14.42);
  ctx.scale(.88,.88);
  ctx.translate(-22.44,-16.32);
  ink(ctx,'M18.58 15.22 Q17.07 15.22 17.45 13.8 C18.43 9.84 26.45 9.84 27.43 13.8 Q27.81 15.22 26.3 15.22Z',1.1);
  ink(ctx,circle(22.44,7.64,2.9),1.06);
  ctx.restore();
  break;
 }
}
function paintArrow(ctx,def,angle=0) {
 ctx.save();
 if(def.name==='UpArrow'){
   ctx.translate(16,16.85);
   ctx.rotate(Math.PI/4);
   ctx.scale(def.scale,def.scale);
   ctx.translate(-16,-16);
 }else{
   if(angle){
     ctx.translate(def.x,def.y);
     ctx.rotate(angle*Math.PI/180);
     ctx.translate(-def.x,-def.y);
   }
   if(def.scale!==1){
     ctx.translate(16,16);ctx.scale(def.scale,def.scale);ctx.translate(-16,-16);
   }
 }
 ink(ctx,normal,1.34);
 ctx.restore();
}
function sprite(def,phase=0) {
 const [dst,d]=surface(),[glyph,c]=surface();
 if(def.variant)paintArrow(c,def);
 if(def.variant==='Large' && badges[def.name])c.translate(...badges[def.name]);
 if(def.name==='AppStarting'){
   c.save();c.globalCompositeOperation='destination-out';
   shape(c,circle(22.48,10.1,5.95),black);
   c.restore();
 }
 paint(c,def.name,phase);
 d.save();
 d.resetTransform();
 d.shadowColor='rgba(0,0,0,.36)';d.shadowBlur=1.85*S;d.shadowOffsetY=1.02*S;d.shadowOffsetX=.26*S;
 d.drawImage(glyph,0,0);
 d.restore();
 if(def.name==='Hand')clearCenter(d);
 return dst.toBuffer('image/png');
}
module.exports={out,definitions,poses,arrows,allFiles,smallVariants,assetName,hotspot,paintArrow,paint,sprite,normal,surface,ink,line,shape,strokes,circle,black,white,S};
