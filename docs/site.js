(() => {
  'use strict';
  const $ = selector => document.querySelector(selector);
  const preview = $('.pad'), arrow = $('.cursor'), needle = $('#needle');
  const play = $('.play'), readout = $('.readout');
  const sizedCards = document.querySelectorAll('.item[data-arrow]');
  const artRoot = new URL('.',$('.item[data-role="Arrow"]').href);
  const reduced = matchMedia('(prefers-reduced-motion: reduce)');
  let limit=20, playing=false, epoch=0, last=0, queued=0, sampleX=null;
  let angle=0, angularSpeed=0, velocity=0, dx=0, inView=true;
  let held=false, changedAt=-Infinity, from=0, bias=0, owner=null;
  const glyph=arrow.querySelector('path');
  const clamp=(x,lo,hi)=>Math.min(hi,Math.max(lo,x));
  function request(){
    if(!queued && !document.hidden && inView)queued=requestAnimationFrame(frame);
  }
  function setPlay(value){
    playing=value;
    play.setAttribute('aria-label',value?play.dataset.stop:play.dataset.play);
    play.classList.toggle('playing',value);
    if(value)epoch=performance.now();
    request();
  }
  function draw(){
    const total=clamp(angle+bias,-limit,limit);
    arrow.style.transform='rotate('+angle.toFixed(2)+'deg)';
    glyph.setAttribute('transform','rotate('+(total-angle).toFixed(2)+' 8.85 8.85)');
    needle.setAttribute('transform','rotate('+total.toFixed(2)+' 220 220)');
    const degrees = Math.round(total);
    const value=(degrees>0?'+':'')+degrees+'°';
    if(readout.textContent!==value)readout.textContent=value;
  }
  function reset(){
    velocity=angle=angularSpeed=dx=last=0;
    held=false;owner=null;changedAt=-Infinity;from=bias=0;
    sampleX=null;
    draw();
  }
  // Same speed curve and underdamped spring as CodexTilt's normal pointer.
  function frame(time){
    queued=0;
    const dt=last?clamp((time-last)/1000,.001,.05):1/60;
    last=time;
    const phase=((time-epoch)/1000)%4.6;
    const sweep=phase<.75?Math.sin(phase*Math.PI/.75):
      phase>1.2&&phase<2.4?-Math.sin((phase-1.2)*Math.PI/1.2):
      phase>2.9&&phase<3.6?Math.sin((phase-2.9)*Math.PI/.7):0;
    const input=playing?sweep*1530:clamp(dx/dt,-3400,3400);
    velocity+=(input-velocity)*(1-Math.exp(-dt/.014));
    dx=0;
    const target=Math.sign(velocity)*limit*Math.tanh(Math.max(0,Math.abs(velocity)-26)/800);
    const a=25.5,b=28.5,e=angle-target,q=(angularSpeed+a*e)/b;
    const c=Math.cos(b*dt),s=Math.sin(b*dt),k=Math.exp(-a*dt);
    const offset=e*c+q*s;
    angle=target+k*offset;
    angularSpeed=k*(b*(q*c-e*s)-a*offset);
    if(angle>limit){angle=limit;angularSpeed=Math.min(0,angularSpeed);}
    if(angle< -limit){angle=-limit;angularSpeed=Math.max(0,angularSpeed);}
    const still=Math.abs(angle)<.04&&Math.abs(angularSpeed)<1&&Math.abs(velocity)<12;
    if(still){angle=angularSpeed=velocity=0;}
    const elapsed=Math.max(0,time-changedAt);
    const t=Math.min(1,elapsed/(held?40:120));
    const destination=held?-6:0;
    bias=from+(destination-from)*t*t*(3-2*t);
    draw();
    if(playing || !still || t<1)request();else last=0;
  }
  function push(x){
    if(playing)setPlay(false);
    dx+=x;
    request();
  }
  preview.addEventListener('pointerenter',e=>{sampleX=e.clientX;});
  function press(value,id){
    if(value===held||(!value && owner!==id))return;
    if(playing)setPlay(false);
    from=clamp(angle+bias,-limit,limit);
    velocity=angle=angularSpeed=dx=0;
    held=value;owner=held?id:null;
    changedAt=performance.now();request();
  }
  preview.addEventListener('pointerdown',e=>{
    sampleX=e.clientX;
    if(e.isPrimary && e.button===0){
      preview.setPointerCapture(e.pointerId);
      press(true,e.pointerId);
    }
  });
  preview.addEventListener('pointermove',e=>{
    if(!held && sampleX!==null && sampleX!==e.clientX)push(e.clientX-sampleX);
    sampleX=e.clientX;
  });
  preview.addEventListener('pointerleave',()=>{sampleX=null;});
  for(const event of ['pointercancel','pointerup','lostpointercapture']){
    preview.addEventListener(event,e=>{press(false,e.pointerId);sampleX=null;});
  }
  preview.addEventListener('keydown',e=>{
    if(e.key==='Enter'||e.key===' '){e.preventDefault();if(!e.repeat)press(true,e.key);}
    if(!held && (e.key==='ArrowLeft'||e.key==='ArrowRight')){
      e.preventDefault();push(e.key==='ArrowLeft'?-80:80);
    }
  });
  preview.addEventListener('keyup',e=>press(false,e.key));
  preview.addEventListener('blur',()=>press(false,owner));
  window.addEventListener('blur',()=>press(false,owner));
  play.addEventListener('click',()=>setPlay(!playing));
  for(const button of document.querySelectorAll('[data-size]')){
    button.addEventListener('click',()=>{
      const size=button.dataset.size, small=size==='small';
      document.querySelectorAll('[data-size]').forEach(b=>b.setAttribute('aria-pressed',String(b.dataset.size===size)));
      // The same shape occupies 80% of the large arrow's width in Small.
      arrow.classList.toggle('compact',small);
      preview.dataset.role=small?'Arrow-Small':'Arrow';
      for(const card of sizedCards){
        const name=card.dataset.arrow, label=card.querySelector('.variant');
        card.dataset.role=name+(small?'-Small':'');
        card.href=new URL(card.dataset.role+'.png',artRoot).href;
        card.querySelector('img').src=card.href;
        card.download='Codex-Shadow-'+name+'-'+(small?'Small':'Large')+'.png';
        card.setAttribute('aria-label',card.dataset[size]);
        label.textContent=' · '+label.dataset[size];
      }
    });
  }
  for(const button of document.querySelectorAll('[data-angle]')){
    button.addEventListener('click',()=>{
      limit=Number(button.dataset.angle);
      document.querySelectorAll('[data-angle]').forEach(b=>b.setAttribute('aria-pressed',String(b===button)));
      if(!playing)push(80);
    });
  }
  for(const button of document.querySelectorAll('[data-mode]')){
    button.addEventListener('click',()=>{
      $('.grid').classList.toggle('dark',button.dataset.mode==='dark');
      document.querySelectorAll('[data-mode]').forEach(b=>b.setAttribute('aria-pressed',String(b===button)));
    });
  }
  function visibility(){
    if(!inView||document.hidden){cancelAnimationFrame(queued);queued=0;reset();}
    else if(playing)request();
  }
  document.addEventListener('visibilitychange',visibility);
  if('IntersectionObserver' in window)new IntersectionObserver(([entry])=>{
    inView=entry.isIntersecting;visibility();
  }).observe(preview);
  reduced.addEventListener('change',e=>{if(e.matches)setPlay(false);});
  setPlay(!reduced.matches);
})();
