// Generate two static, linkable language editions. The site needs no build on GitHub Pages.
const fs = require('node:fs');
const {definitions,hotspot} = require('../art/art.cjs');
const {version} = require('../package.json');
const repo = 'https://github.com/Mingle180/Codex-Shadow';
const site = 'https://mingle180.github.io/Codex-Shadow/';
const full = repo + '/releases/latest/download/Codex-Shadow-Windows-x64.zip';
const only = repo + '/releases/latest/download/Codex-Shadow-Cursors.zip';
const glyph={
  download:'<path d="M12 3v12m-5-5 5 5 5-5M4 16v4h16v-4"/>',
  launch:'<path d="M5 19 19 5M5 5h14v14"/>',
  language:'<circle cx="12" cy="12" r="9"/><ellipse cx="12" cy="12" rx="4" ry="9"/><path d="M3 12h18"/>',
  windows:'<path stroke="none" fill="currentColor" d="M2 2h9v9H2zM13 2h9v9h-9zM2 13h9v9H2zM13 13h9v9h-9z"/>',
  sun:'<circle cx="12" cy="12" r="4"/><path d="M12 2v2m0 16v2M2 12h2m16 0h2M5 5l1.5 1.5m11 11L19 19M5 19l1.5-1.5m11-11L19 5"/>',
  moon:'<path d="M20.8 13.6a9 9 0 0 1-10.4-10.4 9 9 0 1 0 10.4 10.4Z"/>',
  play:'<path d="M7 4v16l13-8z" fill="currentColor" stroke="none"/>',
  pause:'<path d="M7 5v14M17 5v14" stroke-width="3.6"/>',
  drag:'<path d="M1 12h22M6 7l-5 5 5 5M18 7l5 5-5 5"/>',
  back:'<path d="M12 20V4m-7 7 7-7 7 7"/>'
};
const icon=(id)=>`<svg viewBox="0 0 24 24" width="20" height="20" aria-hidden="true" stroke="currentColor" stroke-width="1.8" stroke-linejoin="round" stroke-linecap="round" fill="none">${glyph[id]}</svg>`;
const order=[0,14,5,4,6,1,2,3,7,13,15,16,9,8,10,11,12];
const roles=['Normal select','Help select','Working','Busy','Precision','Text select','Handwriting','Unavailable','Vertical resize','Horizontal resize','Resize ↘','Resize ↗','Move','Alternate','Link select','Location','Person'];
function page(zh){
  const l=(en,cn)=>zh?cn:en, base=zh?'../':'',here=site+(zh?'zh/':'');
  const gallery = l('Cursor gallery','光标图鉴'), install=l('Installation','安装指南');
  const dl=l('Download for Windows','下载 Windows 版'),onlyLabel=l('Cursors only','仅下载光标');
  const intro=l('17 monochrome cursors for Windows. With CodexTilt, the arrow follows your movement, leans left while you press and springs back on release.',
    '为 Windows 设计的 17 款黑白光标。开启 CodexTilt 后，箭头随移动倾斜，按住时向左轻偏，松开才回正。');
  const title=l('Codex Shadow — Windows cursors with a gentle tilt','Codex Shadow — 带弹性倾斜的 Windows 光标');
  const items=order.map(i=>{
    const d=definitions[i],name=l(roles[i],d.label);
    const url=base+'art/'+d.name+'.png';
    return `<a class="item" data-role="${d.name}" href="${url}" download="Codex-Shadow-${d.name}.png" aria-label="${name} · ${l('Download PNG','下载 PNG')}">
       <span class="preview${d.animated?' animated':''}"><img src="${url}" alt="" width="132" height="132"></span>
       <span>${name}</span>${icon('download')}</a>`;
  }).join('\n');
  const steps = [
    [l('Extract the ZIP','解压完整压缩包'),l('Keep <code>Setup.exe</code>, <code>CodexTilt.exe</code> and the <code>cursors</code> folder together.','将 <code>Setup.exe</code>、<code>CodexTilt.exe</code> 和 <code>cursors</code> 文件夹放在同一目录中。')],
    [l('Apply all 17 cursors','应用整套光标'),l('Open <code>Setup.exe</code> and choose <b>Apply cursors</b>. Your previous pointers are saved for this account.','运行 <code>Setup.exe</code>，选择<b>应用光标</b>。安装器会先备份当前账户的旧方案。')],
    [l('Add tilt if you like','按需开启倾斜'),l('Open <code>CodexTilt.exe</code>. Click the tray icon to pause or resume. Right-click to set the maximum angle or quit.','打开 <code>CodexTilt.exe</code>。单击托盘图标即可暂停或恢复，右击可调整最大倾角或退出。')]
  ];
  const faq = [
    [l('Can I use the cursors without the app?','能只用光标吗？'),l('Yes. Download the <a href="'+only+'">cursors-only ZIP</a> and extract it to a permanent folder. Press <kbd>Win</kbd> + <kbd>R</kbd>, enter <code>main.cpl</code> and open <b>Pointers</b>. Select a role, choose <b>Browse</b> and pick its numbered file.','可以。<a href="'+only+'">下载纯光标包</a>后解压到固定目录。按 <kbd>Win</kbd> + <kbd>R</kbd>，输入 <code>main.cpl</code>，打开<b>指针</b>选项卡。选中角色，点击<b>浏览</b>，选择对应编号的文件。')],
    [l('Why does the arrow sometimes stay still?','有时为什么看不到倾斜？'),l('Tilt follows side-to-side motion on the normal Windows arrow. Text, links, games and apps that draw their own pointers keep their usual behavior. Try a quick horizontal sweep over a blank part of the desktop.','倾斜只跟随 Windows 正常箭头的水平移动。文本光标、链接圆环和应用自绘的指针都不会倾斜。可以在桌面空白处快速左右移动试试。')],
    [l('Does it change where I click?','倾斜会改变点击位置吗？'),l('The arrow rotates around its tip. Windows still controls the pointer position. CodexTilt keeps the motion calculation on your computer and does not save a movement history.','箭头绕尖端旋转，鼠标位置始终由 Windows 控制。所有计算都在本机完成，CodexTilt 不保存移动轨迹。')],
    [l('How do I restore my old pointers?','怎么恢复原来的光标？'),l('Exit CodexTilt from the tray. Reopen <code>Setup.exe</code>, choose <b>Restore previous</b> and confirm. If you applied the files manually, choose your old scheme in Mouse Properties.','从托盘退出 CodexTilt。重新打开 <code>Setup.exe</code>，点击<b>恢复原方案</b>并确认。如果曾手动设置，请在鼠标属性里选择原来的方案。')]
  ];
  const dial=Array.from({length:120},(_,i)=>{
    const mark=i%30===0?'M212 38h16M220 30v16':i%5===0?'M220 28v19':'M220 28v9';
    return `<path d="${mark}" transform="rotate(${i*3} 220 220)"${i%5?' opacity=".62"':' stroke-width="2"'} />`;
  }).join('');
  return `<!doctype html>
<html lang="${l('en','zh-CN')}">
<head>
<meta charset="utf-8">
<meta name="viewport" content="width=device-width, initial-scale=1">
<title>${title}</title>
<meta name="description" content="${intro}">
<meta name="theme-color" content="#faf9f6">
<meta property="og:title" content="${title}">
<meta property="og:description" content="${intro}">
<meta property="og:type" content="website">
<meta property="og:url" content="${here}">
<meta property="og:image" content="${site}art/share.png">
<meta name="twitter:card" content="summary_large_image">
<link rel="canonical" href="${here}">
<link rel="alternate" hreflang="en" href="${site}">
<link rel="alternate" hreflang="zh-CN" href="${site}zh/">
<link rel="icon" href="${base}art/tip.svg" type="image/svg+xml">
<link rel="preload" href="${base}fonts/Geist-Variable.woff2" as="font" type="font/woff2" crossorigin>
<link rel="stylesheet" href="${base}style.css">
<link rel="stylesheet" href="${base}cursors.css">
<script defer src="${base}site.js"></script>
</head>
<body id="top">
<a class="skip" href="#gallery">${gallery}</a>
<header class="wrap"><a class="brand" href="#top"><img src="${base}art/Arrow.png" alt="" width="56" height="56">Codex Shadow</a>
<nav aria-label="${l('Main','主导航')}">
<a class="sectionlink" href="#gallery">${gallery}</a><a class="sectionlink" href="#setup">${install}</a>
<a class="language" href="${l('zh/','../')}" lang="${l('zh-CN','en')}" hreflang="${l('zh-CN','en')}">${icon('language')}${l('简体中文','English')}</a>
<a class="gh" href="${repo}">GitHub ${icon('launch')}</a>
</nav></header>
<main>
<section class="hero wrap">
<div class="intro">
<a class="release" href="${repo}/releases/latest"><i></i>v${version}<span> / </span>WINDOWS 10 + 11&nbsp; · &nbsp;x64</a>
<h1>Codex<br>Shadow</h1>
<p>${intro}</p>
<div class="downloads"><a class="primary" href="${full}">${icon('windows')}${dl}${icon('download')}</a>
<a class="bare" href="${only}">${onlyLabel}${icon('download')}</a></div>
</div>
<div class="stage" id="demo" aria-label="${l('Interactive tilt preview','倾斜效果预览')}">
  <div class="stage-top"><span>CODEXTILT</span><span class="readout" aria-hidden="true">0°</span></div>
  <div class="pad" tabindex="0" role="button" aria-label="${l('Move or press and hold to try tilt. Use the arrow keys or hold Enter.','移动或按住体验倾斜，也可以使用左右方向键或按住回车键。')}">
    <svg class="dial" viewBox="0 0 440 440" fill="none" stroke="currentColor" aria-hidden="true">
      ${dial}
      <g id="needle"><path d="M214 15h12l-6 8Z" stroke="none" fill="currentColor"/></g>
    </svg>
    <svg class="cursor" viewBox="0 0 32 32" aria-hidden="true"><path d="${require('../art/art.cjs').normal}" fill="#060606" stroke="#fff" stroke-width="2.68" stroke-linejoin="round" paint-order="stroke" /></svg>
  </div>
  <div class="controls">
    <div class="demohint"><button class="play" data-play="${l('Play tilt demo','播放倾斜演示')}" data-stop="${l('Pause tilt demo','暂停倾斜演示')}" aria-label="${l('Play tilt demo','播放倾斜演示')}">${icon('play')}${icon('pause')}</button>
    <span>${l('Move or hold','移动或按住')}</span></div>
    <div class="switch presets" role="group" aria-label="${l('Maximum tilt','最大倾角')}">
      ${[12,20,26].map(a=>`<button data-angle="${a}" aria-pressed="${a===20}">${a}°</button>`).join('')}
    </div>
  </div>
</div>
</section>
<section class="wrap gallery" id="gallery">
  <div class="heading"><div><h2>${gallery}</h2>
    <p>${l('Hover to try a cursor. Select it to save the PNG.','悬停试用，点击即可保存透明 PNG 图标。')}</p></div>
    <div role="group" aria-label="${l('Preview background','预览背景')}" class="switch mode">
      <button aria-pressed="true" data-mode="light">${icon('sun')}${l('Light','浅色')}</button><button aria-pressed="false" data-mode="dark">${icon('moon')}${l('Dark','深色')}</button>
    </div>
  </div>
  <div class="grid">${items}
    <a class="all" href="${only}">${icon('download')}<span>${l('All 17 cursors','下载全部 17 枚')}</span></a>
  </div>
</section>
<section class="wrap install" id="setup">
  <div><h2>${install}</h2>
  <p>${l('For Windows 10 and 11 on x64. No administrator access required.','适用于 Windows 10 和 11 的 x64 版本，无需管理员权限。')}</p>
  <a class="primary" href="${full}">${icon('windows')}${dl}${icon('download')}</a>
  <a class="details" href="${repo}/releases/latest">${l('Release notes and checksums','版本说明和校验值')} ${icon('launch')}</a></div>
  <ol>${steps.map(([a,b],i)=>`<li><span>0${i+1}</span><div><h3>${a}</h3><p>${b}</p></div></li>`).join('')}</ol>
</section>
<section class="wrap questions"><h2>${l('Questions','常见问题')}</h2>
  <div>${faq.map(([q,a])=>`<details><summary>${q}<span aria-hidden="true"></span></summary><p>${a}</p></details>`).join('')}</div>
</section>
</main>
<footer><div class="wrap">
  <div><a class="brand" href="#top"><img src="${base}art/Arrow.png" alt="" width="56" height="56">Codex Shadow</a>
  <p>${l('An independent project by','独立项目，作者')} <a href="https://github.com/Mingle180">Mingle180</a></p></div>
  <nav aria-label="${l('Footer','页脚')}"><a href="${repo}/blob/main/LICENSE">MIT</a><a href="${repo}/issues">${l('Issues','反馈问题')}</a><a href="${repo}">GitHub ${icon('launch')}</a><a href="#top" aria-label="${l('Back to top','回到顶部')}">${icon('back')}</a></nav>
</div></footer>
</body></html>`;
}
fs.mkdirSync('docs/zh',{recursive:true});
const rules = definitions.map(d=>{
  const strip = d.animated?`--strip:url("art/${d.name}-strip.png");`:'';
  return `[data-role="${d.name}"]{--small:url("art/native/${d.name}.png");--point:${hotspot(d,32).join(' ')};--fallback:${hotspot(d,48).join(' ')};${strip}}`;
});
fs.writeFileSync('docs/cursors.css',rules.join('\n')+'\n');
fs.writeFileSync('docs/index.html',page(false)+'\n');
fs.writeFileSync('docs/zh/index.html',page(true)+'\n');
