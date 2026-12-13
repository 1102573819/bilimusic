using System;
using System.Collections.Generic;
using System.Linq;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using UI;
class Card{
    public string title,uid,by,bv,time;
    [System.Web.Script.Serialization.ScriptIgnore]public BNode link;
    [System.Web.Script.Serialization.ScriptIgnore]public BNode author;
}
partial class Desktop {
    [DllImport("user32.dll",CharSet=CharSet.Unicode)]static extern int GetWindowText(IntPtr h,StringBuilder s,int n);
    [DllImport("user32.dll")]static extern bool IsWindow(IntPtr h);
    public IntPtr main,video;
    public Card selected;
    public Func<bool> cancelled=()=>false;

    public string Text(IntPtr h){var s=new StringBuilder(500);GetWindowText(h,s,500);return s.ToString();}
    public static void Show(IntPtr h){
        if(h==IntPtr.Zero)return;
        if(IsIconic(h)){ShowWindowAsync(h,9);Thread.Sleep(220);}
        SetForegroundWindow(h);Thread.Sleep(220);
    }
    void Check(){if(cancelled())throw new OperationCanceledException();}
    public BPage Home(bool show){
        var ws=Windows();
        if(!ws.Contains(main))main=ws.FirstOrDefault(h=>Text(h).StartsWith("哔哩哔哩"));
        if(main==IntPtr.Zero){
            Process.Start(path);
            for(int i=0;i<20&&main==IntPtr.Zero;i++){
                Thread.Sleep(350);Check();main=Windows().FirstOrDefault(h=>Text(h).StartsWith("哔哩哔哩"));
            }
        }
        if(main==IntPtr.Zero)throw new Exception("请在客户端打开独立主窗口，退出单窗口模式后重试。");
        if(show||IsIconic(main))Show(main);
        for(int i=0;i<9;i++){
            Check();var p=Read(main);
            if(p.main&&p.search!=null)return p;
            if(i==1)Show(main);
            Thread.Sleep(340);
        }
        throw new Exception("未读到主窗口。请在客户端点一下搜索框，切回比利音乐重试。");
    }
    public static bool Signed(BPage p){
        var nav=p.a.TakeWhile(n=>n!=p.search).Select(n=>n.name).ToList();
        return p.main&&p.search!=null&&nav.Contains("空间")&&nav.Contains("消息")&&!nav.Any(n=>n=="登录"||n=="立即登录"||n=="点击登录"||n=="未登录");
    }
    public static List<Card> Cards(BPage p){
        var result=new List<Card>();Card item=null;
        foreach(var n in p.a.Where(n=>n.type==CT.Hyperlink)){
            var m=Regex.Match(n.val,@"^https://www\.bilibili\.com/video/(BV[a-zA-Z0-9]{10})\b");
            if(m.Success){
                if(item==null||item.bv!=m.Groups[1].Value)item=new Card{bv=m.Groups[1].Value,time=""};
                var t=Regex.Match(n.name,@"\b(\d+:)?\d\d:\d\d$");
                if(t.Success)item.time=t.Value;
                if(n.name!=""){item.title=Regex.Replace(n.name,@"^"+item.bv+@"\s+(MV\s+)?","");item.link=n;}continue;
            }
            if(item==null)continue;
            var up=Regex.Match(n.val,@"^https://space\.bilibili\.com/(\d+)");
            if(up.Success&&item.link!=null){
                item.author=n;item.by=Regex.Split(n.name,@"\s*·\s*\d")[0];item.uid=up.Groups[1].Value;
                if(!result.Any(x=>x.bv==item.bv)&&item.by.Length>0)result.Add(item);
                item=null;
            }
        }
        return result;
    }
    public static void Press(IntPtr h,int key){
        PostMessage(h,0x100,new IntPtr(key),new IntPtr(1));
        PostMessage(h,0x101,new IntPtr(key),new IntPtr(unchecked((int)0xc0000001)));
    }
    public static bool Invoke(BNode n){
        if(n==null)return false;
        var inv=n.el.GetCurrentPattern(10000) as IUIAutomationInvokePattern;
        if(inv!=null){inv.Invoke();return true;}
        var acc=n.el.GetCurrentPattern(10018) as IUIAutomationLegacyIAccessiblePattern;
        if(acc!=null){acc.DoDefaultAction();return true;}return false;
    }
    public List<Card> Search(string query){
        BPage p=Home(true);if(!Signed(p))throw new UnauthorizedAccessException();
        Check();
        var e=p.search.el;var value=e.GetCurrentPattern(10002) as IUIAutomationValuePattern;
        if(value==null)throw new Exception("客户端的搜索框不可用。");
        e.SetFocus();Thread.Sleep(160);value.SetValue(query);Thread.Sleep(250);Check();
        if(value.CurrentValue!=query||!e.CurrentHasKeyboardFocus.Equals(1))throw new Exception("搜索框未获得焦点，请点一下客户端搜索框后重试。");
        Press(main,13);
        for(int i=0;i<14;i++){
            Thread.Sleep(420);Check();p=Read(main);
            var active=p.a.Any(n=>n.type==CT.Document&&n.val.Contains("search.html")&&Uri.UnescapeDataString(n.val.Replace("+"," ")).Contains("keyword="+query));
            if(active){
                var r=Cards(p);if(r.Count>0&&(query.Length!=12||!query.StartsWith("BV")||r.Any(c=>c.bv==query)))return r;
            }
        }
        throw new Exception("客户端没有返回匹配的结果。可在搜索框中输入 BV 号，再点重试。");
    }

    public bool IsMin(){return IsIconic(video);}
    public IUIAutomationElement doc,playButton;public string expected;
    public IUIAutomationElement Document(IntPtr h){
        Wake(h);var root=u.ElementFromHandle(h);
        return root.FindFirst(TreeScope.TreeScope_Descendants,u.CreatePropertyCondition(30003,50030));
    }
    public static string Url(IUIAutomationElement el){
        return (el.GetCurrentPropertyValue(30045) as string)??"";
    }
    public static string Body(IUIAutomationElement el){
        var pat=el.GetCurrentPattern(10014) as IUIAutomationTextPattern;
        return pat==null?"":pat.DocumentRange.GetText(3200);
    }
    public bool Own(){
        if(doc==null||selected==null||video==IntPtr.Zero||!IsWindow(video))return false;
        if(Text(video)!=expected)return false;
        try{if(Url(doc).Contains("bvid="+selected.bv))return true;}catch{}
        try{var next=Document(video);if(next!=null&&Url(next).Contains("bvid="+selected.bv)){doc=next;return true;}}catch{}
        return false;
    }
    public void Open(Card c){
        Check();if(!Invoke(c.link))throw new Exception("客户端视频入口不可用。");
        for(int i=0;i<18;i++){
            Thread.Sleep(380);
            foreach(var h in Windows().Where(h=>h!=main&&Text(h).Length>0)){
                try{
                    var el=Document(h);
                    if(el==null||!Url(el).Contains("bvid="+c.bv))continue;
                    var title=Text(h);
                    if(title.Length<2||!Regex.Replace(c.title,@"\s","").EndsWith(Regex.Replace(title,@"\s","")))continue;
                    c.title=title;
                    doc=el;video=h;selected=c;expected=title;
                    playButton=doc.FindFirst(TreeScope.TreeScope_Descendants,u.CreatePropertyCondition(30005,"播放/暂停"));
                    ResetPlayer();if(background)Behind(video);
                    return;
                }catch(COMException){}
            }
        }
        throw new Exception("没有识别到独立播放器，请在客户端开启多窗口并核对视频。");
    }
    public void Close(){
        var h=video;
        if(h!=IntPtr.Zero&&Windows().Contains(h)&&selected!=null){
            if(IsIconic(h)&&Text(h)==expected){ShowWindowAsync(h,9);Thread.Sleep(350);}
            if(Own()||(Text(h)==expected&&expected==selected.title&&Render(h)==IntPtr.Zero)){
                PostMessage(h,0x10,IntPtr.Zero,IntPtr.Zero);Thread.Sleep(380);
            }
        }
        video=IntPtr.Zero;selected=null;doc=null;playButton=null;
    }
}
