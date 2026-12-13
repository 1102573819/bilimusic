'use strict';
const $=id=>document.getElementById(id), on=(id,fn)=>$(id).onclick=fn;
const send=(cmd,extra={})=>chrome.webview.postMessage({cmd,token,...extra});
let token=0,mode='idle',selected=0,current=-1,queue=[],candidate=null,latest=null,previous=null;
let db={songs:[],matches:{},keys:null,volume:75,muted:false,pin:false};
let native=false,signed=false,authText='正在检查登录状态。',checking=false;
function showAuth(){
 $('authTitle').textContent=native?'客户端登录':'网页登录';
 $('authInfo').textContent=authText;
 if(!$('authBox').open)$('authBox').showModal();
}
function account(check){
 if(mode!=='idle'){say('请先停止当前播放再检查登录。');return;}
 if(check){checking=true;$('route').textContent=(native?'客户端':'网页')+' · 检测中…';$('authInfo').textContent='正在检测…';}
 send(check?'auth':'login');
}
on('login',()=>account(false));on('check',()=>account(true));on('goLogin',()=>account(false));on('checkNow',()=>account(true));
let testing=false,dirty=false,waiting=0,progress=false,dragging=false,attempt=false,deadline=0,lastTick=0,lastSave='',failure='',retried=false,userPaused=false;
const labels=['上一首','下一首','播放 / 暂停','音量加','音量减','静音'];
const defaults=['6+37','6+39','6+32','6+38','6+40','6+77'];
const say=(text,warn=false)=>{$('msg').textContent=text;$('msg').className=warn?'warn':'';};
const song=()=>db.songs[selected],key=s=>JSON.stringify([s.name,s.artist]),match=s=>s&&db.matches[key(s)];
const label=s=>s.name+' · '+s.artist;
function save(){send('save',{text:JSON.stringify(db)});}
function node(tag,cls,text){const n=document.createElement(tag);n.className=cls;n.textContent=text;return n;}
function render(scroll=false){
 const list=$('list'),pos=list.scrollTop;list.replaceChildren();
 const total=db.songs.length,count=db.songs.filter(match).length;
 $('count').textContent='已选 '+count+' / '+total;
 $('pick').disabled=!total;$('forget').disabled=!match(song());$('play').disabled=!count;
 if(!total){const e=node('div','sub','导入文本 → 选视频 → 确认后连播');e.id='empty';list.append(e);}
 db.songs.forEach((s,i)=>{
  const m=match(s),line=node('div','song'+(selected===i?' selected':''),'');
  const name=node('div','fill','');name.append(node('div','name',s.name),node('div','sub name',s.artist));
  line.title=m?m.title+' · '+m.by:'双击选视频';
  line.append(node('span','n',i===current?'♫':i+1),name,node('span',m?'tag':'tag dim',m?'已确认':'待选'));
  line.onclick=()=>{selected=i;[...list.children].forEach((el,j)=>el.classList.toggle('selected',i===j));$('forget').disabled=!match(s);};
  line.ondblclick=()=>m?begin(i,1):choose(i);
  list.append(line);
 });
 if(scroll)list.children[selected]?.scrollIntoView({block:'nearest'});else list.scrollTop=pos;
 if(mode==='idle')$('now').textContent=count?'准备连播':total?'为歌曲选视频':'从一份歌单开始';
 $('volume').value=db.volume;$('mute').textContent=db.muted?'有声':'静音';$('pin').checked=db.pin;
}
function reset(){
 token++;waiting=Date.now();deadline=waiting+(native?55000:24000);lastTick=waiting;candidate=latest=previous=null;progress=attempt=retried=userPaused=false;
 $('profile').disabled=true;$('confirm').disabled=true;$('seek').disabled=true;$('seek').value=0;
 $('elapsed').textContent=$('duration').textContent='00:00';$('toggle').textContent='播放';
}
function stop(message='已停止'){
 reset();mode='idle';queue=[];current=-1;send('stop');$('state').textContent='已停止';render();say(message);
}
function begin(i,dir){
 if(!signed)return showAuth();
 if(!db.songs.length)return say('请先导入歌单。');
 if($('match').open)return;
 queue=Rules.order(db.songs,i,dir,match);
 if(dir<0&&queue.length)queue=Rules.order(db.songs,queue[0],1,match);
 failure='';advance('');
}
function advance(reason){
 if(reason)failure=reason;
 if(!queue.length){stop(failure?'本轮结束。最近跳过：'+failure:'本轮已结束，没有更多已确认的视频。');return;}
 reset();current=selected=queue.shift();const s=song(),m=match(s);mode='play';
 $('state').textContent='正在打开 · '+s.artist;$('now').textContent=s.name;
 render(true);say(reason?'已跳过 · '+reason:'正在核对已保存的发布者和视频…');
 send('play',{text:m.bv,uid:m.uid});
}
function skipBad(why){
 if(mode==='play')advance(db.songs[current].name+'（'+why+'）');
 else if(mode==='preview'||mode==='search'){
  reset();mode='choose';send('stop');$('info').textContent=why+'，请换一个视频或重试。';
 }
}
function choose(i){
 if(!signed)return showAuth();
 if(!db.songs[i])return;
 if(mode!=='idle')stop();selected=i;render(true);
 $('which').textContent=label(song());$('url').value='';$('choices').replaceChildren();
 if(!$('match').open)$('match').showModal();
 search();
}
function search(){
 reset();mode='search';$('choices').replaceChildren();$('info').textContent='正在搜索。请从面板选择候选，或粘贴 BV 号。';
 send('search',{text:song().name+' '+song().artist+' MV'});
}
function showResults(d){
 if(d.wall){$('info').textContent='B 站要求验证，请在 B 站中自行处理。程序不会自动验证。';return;}
 if(!d.list?.length){if(Date.now()-waiting>9000)$('info').textContent='未读取到候选。可在 B 站点选视频，或直接粘贴完整链接。';return;}
 const items=d.list.map(x=>({...x,score:Rules.rank(song(),x.title)})).filter(x=>x.score>=0).sort((a,b)=>b.score-a.score).slice(0,16);
 if(JSON.stringify(items)===lastSave&&$('choices').childElementCount)return;
 lastSave=JSON.stringify(items);$('choices').replaceChildren();
 $('info').textContent=items.length?'点击候选预览，标题不能证明发布者身份。':'筛选后暂无候选，可在 B 站点选或粘贴链接。';
 items.forEach(x=>{
  const b=node('button','choice',x.title);b.append(node('small','', [x.by,x.time,x.bv].filter(Boolean).join(' · ')));
  b.onclick=()=>preview(x.bv);$('choices').append(b);
 });
}
function preview(bv,picked=false){
 if(!picked)reset();else {waiting=Date.now();deadline=waiting+24000;previous=latest=null;progress=attempt=false;}
 mode='preview';$('url').value=bv;$('confirm').disabled=true;
 $('info').textContent='正在读取视频信息，请在 B 站核对。如未播放，请在 B 站点播放。';$('choices').replaceChildren();
 if(!picked)send('preview',{text:bv});
}
function nextUnmatched(){
 const rest=Rules.order(db.songs,selected+1,1,s=>!match(s)).filter(i=>i!==selected);
 if(rest.length)choose(rest[0]);else{closePick();say('本轮选片结束。可以从选中曲目连播。');}
}
function closePick(){if($('match').open)$('match').close();stop('已退出选片。');}
function confirmVideo(){
 if(!candidate||!progress||mode!=='preview'||$('confirm').disabled||candidate.bv!==$('url').value.trim())return;
 db.matches[key(song())]=candidate;save();const name=song().name;
 $('match').close();stop('已确认《'+name+'》。可以继续选视频或开始连播。');
 const next=db.songs.findIndex((s,i)=>i>selected&&!match(s));
 if(next>=0){selected=next;render(true);}
}
function stamp(n){return [Math.floor(n/60),Math.floor(n%60)].map(x=>String(x).padStart(2,'0')).join(':');}
function syncAudio(){send('volume',{value:db.volume/100});send('mute',{value:+db.muted});}
function page(d){
 if(testing&&mode==='play')send('test',{text:'PAGE '+JSON.stringify(d)});
 if(mode==='search'){showResults(d);return;}
 if(!['play','preview'].includes(mode))return;
 if(d.wall){if(mode==='play')skipBad('需要验证');else $('info').textContent='请在 B 站自行完成验证或换一个视频。';return;}
 if(d.blocked||d.error||d.part)return skipBad(d.part?'仅支持第一集':d.trial?'页面出现“试看”':d.blocked?'页面存在播放限制':'播放器报错');
 if(native&&d.audio){db.volume=Math.round(100*d.audio.level);db.muted=d.audio.muted;$('volume').value=db.volume;$('mute').textContent=db.muted?'有声':'静音';}
 const playing=mode==='play',m=playing?match(db.songs[current]):null;
 if(!native&&d.guest){signed=false;authText='网页登录已失效，请重新登录。';if($('match').open)$('match').close();stop(authText);showAuth();return;}
 if(native&&d.ended&&playing&&d.bv===m.bv)return advance('');
 if(!d.bv||d.bv!==(playing?m.bv:$('url').value.trim())||d.ad){$('confirm').disabled=true;return;}
 if(d.ended&&playing&&progress)return advance('');
 if(!native&&d.title&&d.uid&&d.by&&!d.duration&&d.paused&&d.media!==undefined&&!attempt){send('resume');}
 if(!d.title||!d.uid||!d.by||!d.duration)return;
 if(playing&&!Rules.sameVideo(m,d))return skipBad('标题、时长或发布者变化，请重新确认');
 if(!attempt){
  if(!native)syncAudio();attempt=true;if(d.paused)send('resume');
 }
 if(!native&&!progress&&!retried&&!userPaused&&d.paused&&d.media>=2&&Date.now()-waiting>3500){
  retried=true;send('resume');
 }
 if(previous&&d.time>previous.time+0.08&&d.time-previous.time<(native?15:5)){progress=progress||d.time>=1.2;lastTick=Date.now();}
 if(previous&&previous.paused&&!d.paused)lastTick=Date.now();
 previous=d;latest=d;
 if(!playing){
  candidate={bv:d.bv,title:d.title,by:d.by,uid:d.uid,duration:Math.round(d.duration)};
  $('info').textContent=d.title+' ｜ '+d.by+' (UID '+d.uid+') ｜ '+stamp(d.duration)+(progress?' · 已观察到播放进度，请核实是否完整。':' · 请在 B 站点播放，等待进度变化。');
  $('profile').disabled=false;$('confirm').disabled=!progress||d.ended||Date.now()-waiting<4000;return;
 }
 if(!dragging)$('seek').value=Math.round(1000*d.time/d.duration);
 $('seek').disabled=!progress;$('elapsed').textContent=stamp(d.time);$('duration').textContent=stamp(d.duration);
 $('state').textContent=(d.paused?'已暂停':progress?'正在播放':'加载中')+' · '+db.songs[current].artist;
 $('toggle').textContent=d.paused?'播放':'暂停';
 if(!progress&&d.paused)say('若未自动播放，请在 B 站窗口点击播放。',true);
 else if(progress)say(m.by+'  ·  '+m.title);
 if(d.ended)advance('');
}
function action(i){
 if($('match').open||$('prefs').open||$('importBox').open||$('shortcutBox').open)return;
 if(i<2){const dir=i?1:-1;begin((current>=0?current:selected)+dir,dir);}
 else if(i===2){if(mode!=='play')begin(selected,1);else{userPaused=latest&&!latest.paused;send(userPaused?'pause':'resume');}}
 else if(i===5){db.muted=!db.muted;if(native)send('mute',{value:+db.muted});else syncAudio();save();$('mute').textContent=db.muted?'有声':'静音';}
 else setVolume(db.volume+(i===3?5:-5));
}
function setVolume(n){db.volume=Math.min(100,Math.max(0,n));$('volume').value=db.volume;db.muted=false;$('mute').textContent='静音';syncAudio();save();}
function loadText(append){
 const r=Rules.parse($('raw').value);
 if(r.errors.length||!r.songs.length){$('parseMsg').textContent=r.errors.length?'请检查第 '+r.errors.slice(0,10).join('、')+' 行的格式。':'请粘贴或读取文本。';return;}
 if(mode!=='idle')stop();db.songs=append?db.songs.concat(r.songs):r.songs;selected=0;save();render();$('importBox').close();
 say('已导入 '+r.songs.length+' 首。选中歌曲后点击“选视频”。');
}
$('file').onchange=async e=>{const f=e.target.files[0];if(!f)return;const b=await f.arrayBuffer();let text;
 try{text=new TextDecoder('utf-8',{fatal:true}).decode(b);}catch{text=new TextDecoder('gb18030').decode(b);}
 $('raw').value=text;};
on('import',()=>{$('raw').value='';$('file').value='';$('parseMsg').textContent='';$('importBox').showModal();});
on('replace',()=>loadText(false));on('append',()=>loadText(true));
on('pick',()=>choose(selected));on('cancel',closePick);$('match').oncancel=e=>{e.preventDefault();closePick();};
$('url').oninput=()=>{$('confirm').disabled=true;};
on('preview',()=>{const bv=Rules.videoId($('url').value);if(bv)preview(bv);else $('info').textContent='请输入 BV 号或 www.bilibili.com/video/BV… 的第一集链接。';});
on('search',search);on('skip',nextUnmatched);on('confirm',confirmVideo);
on('play',()=>begin(selected,1));on('stop',()=>stop());on('forget',()=>{if(mode!=='idle')stop();delete db.matches[key(song())];save();render();say('已解除这首歌的匹配。');});
on('profile',()=>{if(candidate)send('profile',{text:candidate.uid});});
on('show',()=>{if(mode==='idle'&&native)send('show');else if(mode==='idle')say('先选视频或开始连播，播放窗口会随之打开。');else send('show');});on('openWeb',()=>send('show'));
$('pin').onchange=()=>{db.pin=$('pin').checked;send('pin',{value:+db.pin});save();};
['prev','next','toggle','plus','minus','mute'].forEach((x,i)=>{if($(x))on(x,()=>action(i));});
$('volume').oninput=()=>setVolume(+$('volume').value);
$('seek').onpointerdown=()=>dragging=true;$('seek').onpointerup=$('seek').onpointercancel=()=>dragging=false;
$('seek').onchange=()=>{dragging=false;send('seek',{value:+$('seek').value/1000});};
document.querySelectorAll('[data-close]').forEach(b=>b.onclick=()=>b.closest('dialog').close());
function display(k){
 if(!k)return '未设置';
 const [m,v]=k.split('+').map(Number);
 return [m&2?'Ctrl':'',m&1?'Alt':'',m&4?'Shift':'',({32:'空格',37:'←',38:'↑',39:'→',40:'↓'})[v]||(v>=112&&v<=123?'F'+(v-111):String.fromCharCode(v))].filter(Boolean).join(' + ');
}
function fields(keys){
 $('hotfields').replaceChildren();labels.forEach((l,i)=>{
  const r=node('div','row',''),b=document.createElement('input');b.type='text';b.readOnly=true;
  function set(k){b.dataset.key=k;b.value=display(k);}set(keys[i]);
  b.onkeydown=e=>{if(e.key==='Tab')return;e.preventDefault();if(e.key==='Backspace')return set('');
   const v=e.keyCode,m=(e.ctrlKey?2:0)+(e.altKey?1:0)+(e.shiftKey?4:0);
   if(m&&!e.metaKey&&(v===32||(v>=37&&v<=40)||(v>=48&&v<=57)||(v>=65&&v<=90)||(v>=112&&v<=123)))set(m+'+'+v);
  };r.append(node('span','fill',l),b);$('hotfields').append(r);
 });
}
let shortcutWarning='';
function shortcutBusy(busy){
 for(const id of ['makeShortcut','noShortcut','repairShortcut','autoShortcut'])$(id).disabled=busy||testing;
}
function shortcut(value){
 if(testing||$('makeShortcut').disabled)return;
 shortcutBusy(true);
 send('shortcut',{value});
}
on('makeShortcut',()=>shortcut(1));
on('repairShortcut',()=>shortcut(2));
on('noShortcut',()=>shortcut(0));
$('autoShortcut').onchange=()=>shortcut(+$('autoShortcut').checked);
$('shortcutBox').oncancel=e=>{e.preventDefault();shortcut(0);};
on('settings',()=>{
 fields(db.keys||defaults);$('hotmsg').textContent='';
 $('shortcutStatus').className=shortcutWarning?'warn':'sub';
 $('shortcutStatus').textContent=shortcutWarning||'手动修复会将快捷方式指向当前目录。关闭自动修复会保留已有图标。';
 $('prefs').showModal();
});
on('defaults',()=>fields(defaults));on('apply',()=>{dirty=true;send('hotkeys',{keys:[...$('hotfields').querySelectorAll('input')].map(b=>b.dataset.key)});});
chrome.webview.addEventListener('message',e=>{
 const m=e.data;
 if(m.token!==undefined&&m.token!==token)return;
 switch(m.type){
 case 'load':
  testing=m.testing;native=m.native;signed=testing;$('login').textContent=native?'打开客户端':'网页登录';
  if(m.data){try{const o=JSON.parse(m.data);if(!Array.isArray(o.songs)||!o.matches)throw Error();Object.assign(db,o);}catch{say('歌单文件损坏，请先检查本地备份。',true);return;}}
  render();say('只连播你已确认的视频。未匹配的歌曲将跳过。');send('pin',{value:+db.pin});
  send('hotkeys',{keys:testing?Array(6).fill(''):db.keys||defaults});
  $('autoShortcut').checked=!!m.autoShortcut;
  shortcutWarning=m.shortcutWarning||'';
  if(shortcutWarning)say(shortcutWarning,true);
  if(testing){shortcutBusy(false);send('test',{text:'loaded'});runTest();}
  else if(m.askShortcut)$('shortcutBox').showModal();
  else account(true);
  break;
 case 'shortcut':
  shortcutBusy(false);
  $('autoShortcut').checked=!!m.autoShortcut;
  shortcutWarning=m.ok?'':m.text;
  if($('shortcutBox').open){
   if(!m.ok&&!m.allowDismiss){$('shortcutError').textContent=m.text;break;}
   $('shortcutBox').close();
   if(m.text)say(m.text);
   account(true);
  }else{
   $('shortcutStatus').className=m.ok?'sub':'warn';
   $('shortcutStatus').textContent=m.text;
  }
  break;
 case 'auth':
  checking=false;signed=m.signed;authText=m.text;
  $('route').textContent=(native?'客户端':'网页版')+' · '+(signed?'已登录':'待登录');
  if(signed){$('authBox').close();say(shortcutWarning||'已检测到登录。只连播已确认的视频。',!!shortcutWarning);}
  else{if($('match').open)$('match').close();if(mode!=='idle')stop(m.text);showAuth();}
  break;
 case 'halt': if($('match').open)$('match').close();stop(m.text);break;
 case 'opened':waiting=lastTick=Date.now();deadline=waiting+24000;break;
 case 'bound':
  if(m.bad>=0){const msg=labels[m.bad]+'快捷键被占用，未应用这组设置，请换键。';$('hotmsg').textContent=msg;say(msg,true);}
  else if(dirty){db.keys=m.keys;save();$('prefs').close();say('快捷键已保存。');}dirty=false;break;
 case 'hot':action(m.index);break;
 case 'picked':preview(m.bv,true);break;
 case 'page':page(m.data);break;
 case 'failed':skipBad(m.text);break;
 case 'error':say('操作失败：'+m.text,true);break;
 }
});
setInterval(()=>{
 if(mode==='play'&&((!progress&&!userPaused&&Date.now()>deadline)||(progress&&!latest?.paused&&Date.now()-lastTick>25000)))skipBad('未能确认持续播放');
 if(mode==='preview'&&!progress&&Date.now()>deadline)$('info').textContent='未确认到完整播放信息。请在 B 站点播放，或换一个视频。';
},1000);
send('load');
