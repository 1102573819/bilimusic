// 只处理歌单文本和网页展示的候选信息。发布者身份另行核实。
const Rules = (() => {
  function parse(text) {
    const songs = [], errors = [];
    String(text).replace(/^\uFEFF/, '').split(/\r\n?|\n/).forEach((line,i)=>{
      line = line.trim();
      if (!line) return;
      const m = /^(.+)\s+[-–—－]\s+(.+)$/.exec(line);
      if (!m || !m[1].trim() || !m[2].trim() || line.length > 240) {
        errors.push(i+1); return;
      }
      songs.push({name:m[1].trim(),artist:m[2].trim()});
    });
    return {songs,errors};
  }
  const norm = x => String(x || '').normalize('NFKC').toLowerCase().replace(/[\s\p{P}\p{S}]/gu,'');
  const restricted = x => /试看|预览版|会员专属|会员限定|会员可看|付费视频|付费解锁|购买解锁|充电专享|仅限充电|充电用户专属|购买后|付费观看|开通[^\n]{0,8}大会员[^\n]{0,12}(?:看|解锁)|大会员专享|充电专属|仅限[^\n]{0,6}会员|版权限制|无法播放|仅供[^\n]{0,4}观看|视频已失效|视频不见了|视频已删除|地区限制|暂不支持播放|访问权限不足|该视频暂不|视频加载失败|本视频仅|登录后[才可]*观看/i.test(x);
  function rank(song,title) {
    if(!norm(song.name) || !norm(song.artist) || !norm(title).includes(norm(song.name)) || restricted(title))return -1;
    if(/琴谱|背景视频|歌曲背景|K歌字幕|修复|补帧|重制|AI高清|无水印|翻唱|翻跳|仿唱|教学|伴奏|纯音乐|剪辑|混剪|饭制|串烧|合集|全专辑|预告|花絮|片段|节选|试听|抢先|解说|反应视频|改编|加速|慢速|降调|升调|循环|空耳|搬运|二创|舞蹈版|reaction|remix|\b(?:cover|preview|teaser|trailer|shorts|fancam|mashup)\b/i.test(title))return -1;
    const quoted = [...title.matchAll(/《([^》]+)》/g)];
    if(quoted.length && !quoted.some(m=>norm(m[1])===norm(song.name)))return -1;
    const live=/现场|演唱会|\blive\b|音乐节/i.test(title);
    const lyric=/歌词|字幕版|lyric/i.test(title);
    const mv=/MV|music\s*video|音乐录影带|音乐录像带/i.test(title);
    const audio=/音频|audio|单曲|完整版|官方音源/i.test(title);
    const base=live?10:lyric?20:mv?40:audio?30:-1;
    return base<0?-1:base+Number(norm(title).includes(norm(song.artist)))*2+Number(/官方|official/i.test(title));
  }
  function videoId(s){
    const m=String(s).trim().match(/^(?:https:\/\/(?:www\.)?bilibili\.com\/video\/)?(BV[a-zA-Z0-9]{10})\/?(?:\?([^\s#]*))?(?:#\S*)?$/);
    if(!m)return '';
    const parts=new URLSearchParams(m[2]).getAll('p');
    return parts.every(x=>x==='1')?m[1]:'';
  }
  function sameVideo(m,d){return d.bv===m.bv&&d.uid===m.uid&&d.title===m.title&&Math.abs(m.duration-d.duration)<=2;}
  function order(songs,start,dir,valid){
    const result=[],n=songs.length;
    for(let k=0;k<n;k++){const i=((start+dir*k)%n+n)%n;if(valid(songs[i]))result.push(i);}
    return result;
  }
  return {parse,norm,restricted,rank,videoId,sameVideo,order};
})();
if(typeof module !== "undefined") module.exports=Rules;
