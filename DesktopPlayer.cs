using System;
using System.Threading;
using System.Runtime.InteropServices;
using System.Text.RegularExpressions;
using System.Linq;
using UI;
partial class Desktop {
    [DllImport("user32.dll")]static extern bool SetWindowPos(IntPtr h,IntPtr after,int x,int y,int cx,int cy,uint flags);
    public static void Behind(IntPtr h){if(h!=IntPtr.Zero)SetWindowPos(h,new IntPtr(1),0,0,0,0,0x13);}
    public bool background=false;
    int last=-1,duration,stale;
    bool paused,reported;
    DateTime changed;
    void ResetPlayer(){last=-1;duration=0;paused=false;reported=false;stale=0;changed=DateTime.UtcNow;}
    static int Seconds(string time){int x=0;foreach(var num in time.Split(':'))x=x*60+int.Parse(num);return x;}
    public void Restore(){
        if(!IsWindow(video)||Text(video)!=expected)return;
        if(IsIconic(video)){
            background=true;ShowWindowAsync(video,9);Thread.Sleep(460);Behind(video);
            var d=Document(video);
            if(d!=null&&Url(d).Contains("bvid="+selected.bv))doc=d;
        }
    }
    string TextNodes(){
        var req=u.CreateCacheRequest();req.AddProperty(30005);req.AutomationElementMode=AutomationElementMode.AutomationElementMode_None;
        var nodes=doc.FindAllBuildCache(TreeScope.TreeScope_Descendants,u.CreatePropertyCondition(30003,50020),req);
        var sb=new System.Text.StringBuilder();int n=Math.Min(1050,nodes.Length);
        for(int i=0;i<n;i++){
            var name=nodes.GetElement(i).CachedName;
            if(name=="简介"&&sb.Length>20&&sb.ToString().Contains("/"))break;
            sb.Append(name).Append(' ');
        }
        return sb.ToString();
    }
    public object Sample(){
        if(selected==null)return null;
        Restore();
        if(!Own()){
            if(++stale<4&&IsWindow(video)&&Text(video)==expected)return null;
            if(last>=duration-5&&duration>6)return new{bv=selected.bv,ended=true};
            throw new OperationCanceledException("播放器已关闭或切换，已停止连播。");
        }
        string body="";
        for(int i=0;i<3;i++){
            try{body=Body(doc);if(body.Length>0)break;}catch(COMException){}
            try{body=TextNodes();if(body.Trim().Length>0)break;}catch(COMException){}
            Thread.Sleep(150);
            try{var fresh=Document(video);if(fresh!=null&&Url(fresh).Contains("bvid="+selected.bv))doc=fresh;}catch(COMException){}
        }
        if(string.IsNullOrWhiteSpace(body)){if(++stale==3){Show(video);Behind(video);}if(stale>8)throw new OperationCanceledException("进度读取中断，请在客户端恢复播放器。");return null;}
        var trial=body.Contains("试看");
        var match=Regex.Match(body,@"(?<!\d)(\d{1,3}:\d\d(?::\d\d)?)\s*/\s*(\d{1,3}:\d\d(?::\d\d)?)");
        string area=match.Success?body.Substring(0,Math.Min(body.Length,match.Index+160)):body.Substring(0,Math.Min(body.Length,1200));
        if(area.Contains("登录后观看")||area.Contains("登录后才可观看"))throw new UnauthorizedAccessException();
        if(trial||Regex.IsMatch(area,@"会员专享|会员专属|大会员限定|充电专属|付费观看|付费解锁|购买后|会员可看|视频已失效|版权限制|地区限制|视频加载失败|无法播放|付费视频|仅限充电|开通大会员观看|充电后观看"))
            return new{bv=selected.bv,blocked=true,trial};
        bool end=Regex.IsMatch(area,@"重新播放|播放结束|重播|即将播放下一个");
        if(!match.Success){
            if(end&&duration>0&&last>=duration-6)return new{bv=selected.bv,ended=true};
            if(++stale>12)throw new OperationCanceledException("读不到播放时间，请检查客户端窗口和播放限制。");
            return null;
        }
        stale=0;
        int t=Seconds(match.Groups[1].Value),len=Seconds(match.Groups[2].Value);
        if(len==0)return null;
        end=(end&&last>=len-6)||t>=len||(last==t&&t==len-1&&!paused&&(DateTime.UtcNow-changed).TotalSeconds>1.8)||(last>=len-5&&t<3&&len>8);
        if(t!=last){paused=false;changed=DateTime.UtcNow;}
        else if((DateTime.UtcNow-changed).TotalSeconds>2.6)paused=true;
        last=t;duration=len;
        object audio=null;
        if(!reported&&t>0){reported=true;try{audio=SessionAudio.Set(path,"read",0);}catch{}}
        return new{audio,bv=selected.bv,title=selected.title,by=selected.by,uid=selected.uid,duration=len,time=t,paused,ended=end,media=4};
    }
    public void Control(string cmd,double value){
        if(selected==null)return;
        Restore();if(!Own())return;
        if(cmd=="pause"||cmd=="resume"){
            if(paused==(cmd=="pause"))return;
            var button=doc.FindFirst(TreeScope.TreeScope_Descendants,u.CreatePropertyCondition(30005,"播放/暂停"));
            if(button==null||!Invoke(new BNode{el=button}))throw new Exception("播放按钮不可用。");
            paused=cmd=="pause";changed=DateTime.UtcNow;return;
        }
        if(cmd=="seek"&&last>=0){
            var old=GetForegroundWindow();Show(video);if(!Own())return;
            int delta=(int)Math.Round((Math.Min(1,Math.Max(0,value))*duration-last)/5.0);
            for(int i=0;i<Math.Min(Math.Abs(delta),160);i++){
                if(i%5==0&&(cancelled()||!Own()))break;
                Press(video,delta>0?39:37);Thread.Sleep(38);
            }
            if(old!=video&&GetForegroundWindow()==video&&IsWindow(old))SetForegroundWindow(old);
            if(background)Behind(video);
            last=-1;changed=DateTime.UtcNow;return;
        }
        if(cmd=="volume"||cmd=="mute")SessionAudio.Set(path,cmd,value);
    }
}
