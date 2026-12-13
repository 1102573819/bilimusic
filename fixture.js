function runTest(){
 db.volume=8;db.muted=false;db.songs=Rules.parse('第一首 - 歌手\n第二首 - 歌手\n第三首 - 歌手').songs;
 db.songs.forEach((s,i)=>{const bv='BV000000000'+(i+1);db.matches[key(s)]={bv,title:'本地静音测试 '+bv,by:'测试',uid:'123',duration:8};});
 render();begin(0,1);
 let i=0,stage=0;
 const timer=setInterval(()=>{
  send('test',{text:'STATE '+i+' '+current+' '+$('msg').textContent});
  if(current===0&&progress&&stage===0){send('test',{text:'minimize'});action(2);stage=1;}
  else if(current===0&&stage===1&&latest?.paused){action(2);send('seek',{value:.64});stage=2;}
  if(mode==='idle'){clearInterval(timer);send('test',{text:'done'});}
  i++;
 },1000);
}
