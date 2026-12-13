// 仅查看当前网页的普通 DOM，不访问媒体地址、登录数据或站点内部接口。
const txt = e => (e?.innerText || e?.textContent || '').trim();
const one = sel => document.querySelector(sel);
const id = href => (href||'').match(/\/video\/(BV[a-zA-Z0-9]{10})\b/)?.[1]||'';
if(location.hostname==='search.bilibili.com'){
  const list = new Map();
  for(const a of document.querySelectorAll('a[href*="/video/BV"]')){
    const bv=id(a.href);
    if(!bv||list.has(bv))continue;
    const box=a.closest('.bili-video-card,.video-list-item,.video-item')||a.parentElement;
    const title=txt(box.querySelector('h3,.title,.bili-video-card__info--tit'))||a.title;
    const by=txt(box.querySelector('.bili-video-card__info--author,.up-name,a[href*="space.bilibili.com"]'));
    const time=txt(box.querySelector('.bili-video-card__stats__duration,.duration'));
    if(title)list.set(bv,{bv,title,by,time});
    if(list.size>=45)break;
  }
  return {list:[...list.values()],wall:/安全验证|验证码|访问异常|请求被拦截/.test(document.body.innerText.slice(0,600))};
}
const root=one('#bilibili-player,.bpx-player-container');
const v=root?.querySelector('video');
const title=txt(one('h1.video-title,h1[title],h1'));
const up=one('.up-info-container a.up-name,.up-info--right a.up-name,a.up-name,.up-detail a[href*="space.bilibili.com"],.up-info-container a[href*="space.bilibili.com/"][title]');
const by=txt(up)||up?.title||'';
const uid=up?.href?.match(/space\.bilibili\.com\/(\d+)/)?.[1]||'';
const notice=[...document.querySelectorAll('.error-container,.video-not-found,.bpx-player-error-wrap,.bpx-player-toast-wrap,.bpx-player-ending-panel,.bpx-player-dialog-wrap,.bpx-player-paybar,.paybar,.video-pay-info,.bpx-player-try-watch,.bpx-player-popup-wrap,.video-page-special-card-small,.bpx-player-block-wrap')].filter(n=>n.getClientRects().length).map(txt).join(' ');
const message=notice+' '+(root?.innerText||document.body.innerText.slice(0,550));
// 记录轮询间隙出现过的播放器“试看”文字。只观察播放区域。
if(root&&!root.dataset.tingdanWatch){
  root.dataset.tingdanWatch='1';
  const observe=new MutationObserver(changes=>{
    for(const change of changes){
      const nodes=change.type==='characterData'?[change.target]:change.addedNodes;
      for(const n of nodes){
        if((n.textContent||'').includes('试看')&&(n.parentElement?.innerText||'').includes('试看')){
          root.dataset.tingdanTrial='1'; observe.disconnect(); return;
        }
      }
    }
  });
  observe.observe(root,{childList:true,subtree:true,characterData:true});
}
const trial=!!root?.dataset.tingdanTrial||/试看/.test(message+' '+title);
const blocked=trial||Rules.restricted(message+' '+title)||/专属视频|充电后观看|付费内容|仅支持试看|开通会员|购买视频|本片需|充电解锁|本视频为付费|访问出错|稿件不可见/.test(message);
if(v&&!v.dataset.tingdanHook){
  v.dataset.tingdanHook='1';
  v.addEventListener('ended',()=>{v.dataset.tingdanEnd='1';},{once:true});
}
const signIn=one('.header-login-entry,.header-login-entry__text,.login-entry');
const guest=!!(signIn&&signIn.getClientRects().length&&/登录/.test(txt(signIn)));
return {title,by,uid,guest,blocked,trial,vis:document.visibilityState,media:v?.readyState,code:v?.error?.code,bv:id(location.pathname),error:!!v?.error,
  ad:!!one('.bpx-player-ad-wrap:not([style*="display: none"]) video'),
  time:v?.currentTime||0,duration:Number.isFinite(v?.duration)?v.duration:0,
  paused:v?.paused??true,ended:!!(v?.ended||v?.dataset.tingdanEnd),volume:v?.volume??1,muted:!!v?.muted,
  wall:/安全验证|验证码|访问异常|请求被拦截/.test(message),
  part:!!new URLSearchParams(location.search).get('p')&&new URLSearchParams(location.search).get('p')!=='1'};
