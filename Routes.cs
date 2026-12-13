using System;
using System.Linq;
using System.Threading.Tasks;
using System.Threading;
using System.Text.RegularExpressions;
using System.Windows.Forms;
using Microsoft.Web.WebView2.WinForms;

partial class Desk{
    Desktop desktop;
    bool signed,verifying;
    bool native {get{return desktop!=null&&desktop.path!=null;}}
    SemaphoreSlim serial=new SemaphoreSlim(1,1);
    Form login;

    async Task WebLogin(){
        if(login!=null&&!login.IsDisposed){login.Show();login.Activate();return;}
        login=new Form{Text="B 站官方网页 · 请手动登录，完成后关闭此窗口",Width=1024,Height=740,StartPosition=FormStartPosition.CenterScreen};
        var view=new WebView2{Dock=DockStyle.Fill};
        login.Controls.Add(view);
        login.FormClosed+=(o,e)=>{if(!closing)Send(new{type="auth",signed=false,text="完成网页登录后，请点「重新检测」。"});};
        login.Show();
        await view.EnsureCoreWebView2Async(environment);
        if(view.IsDisposed)return;
        var w=view.CoreWebView2;
        w.Settings.IsWebMessageEnabled=false;w.Settings.AreHostObjectsAllowed=false;
        w.DownloadStarting+=(o,e)=>e.Cancel=true;
        w.NewWindowRequested+=(o,e)=>e.Handled=true;
        w.NavigationStarting+=(o,e)=>{
            Uri uri;if(!Uri.TryCreate(e.Uri,UriKind.Absolute,out uri)||uri.Scheme!="https"||
              !(uri.Host=="passport.bilibili.com"||uri.Host=="www.bilibili.com"||uri.Host=="account.bilibili.com"))e.Cancel=true;
        };
        w.Navigate("https://passport.bilibili.com/login");
    }
    const string WebState=@"(()=>{ const h=document.querySelector('.bili-header,.international-header,.bili-header__bar,.header-entry,.bili-header__channel'); if(!h)return 0;
      const b=document.querySelector('.header-login-entry,.header-login-entry__text,.header-login-entry__avatar,.login-entry');
      if(b&&b.getClientRects().length&&/登录/.test(b.innerText))return -1;
      return document.querySelector('a.header-avatar-wrap[href*=""space.bilibili.com/""],.header-avatar-wrap a[href*=""space.bilibili.com/""],.header-avatar-wrap img.bili-avatar-img,.header-entry-mini .bili-avatar-img')?1:0;})()";
    async Task Account(bool show){
        if(verifying||testing)return;
        verifying=true;
        try{
            if(native){
                await serial.WaitAsync();
                try{signed=await Task.Run(()=>{desktop.cancelled=()=>closing;var p=desktop.Home(show);return Desktop.Signed(p);});}
                finally{serial.Release();}
            }else{
                if(show){await WebLogin();return;}
                using(var check=new WebView2()){
                    check.Width=2;check.Height=2;Controls.Add(check);check.SendToBack();
                    await check.EnsureCoreWebView2Async(environment);
                    var w=check.CoreWebView2;w.Settings.IsWebMessageEnabled=false;
                    w.NewWindowRequested+=(o,e)=>e.Handled=true;
                    w.Navigate("https://www.bilibili.com/");
                    signed=false;
                    for(int i=0;i<13&&!closing;i++){
                        await Task.Delay(500);
                        if(w.Source==null||!w.Source.StartsWith("https://www.bilibili.com/"))continue;
                        var state=await w.ExecuteScriptAsync(WebState);
                        if(state=="1"){signed=true;break;}
                    }
                    Controls.Remove(check);
                }
            }
            Send(new{type="auth",signed,text=signed?"已识别登录状态":native?"请在哔哩哔哩客户端手动登录，再点「重新检测」。":"请在 B 站官方网页手动登录，再点「重新检测」。"});
        }catch(Exception ex){signed=false;Send(new{type="auth",signed,text="未确认登录状态。"+ex.Message});}
        finally{verifying=false;}
    }
    async Task Route(Msg m){
        bool replace=m.cmd=="stop"||m.cmd=="play"||m.cmd=="preview"||m.cmd=="search";
        if(replace){token=m.token;ready=false;mode=m.cmd=="stop"?"idle":m.cmd;}
        int t=m.token;
        await serial.WaitAsync();
        try{
            if(closing||t!=token)return;
            desktop.cancelled=()=>closing||t!=token;
            if(m.cmd=="profile"){
                if(desktop.selected!=null&&desktop.selected.uid==m.text){
                    await Task.Run(()=>{Desktop.Show(desktop.main);if(!Desktop.Invoke(desktop.selected.author))throw new Exception("请在播放器点击发布者名称。");});
                }
                return;
            }
            if(m.cmd=="show"){await Task.Run(()=>Desktop.Show(desktop.video!=IntPtr.Zero?desktop.video:desktop.main));return;}
            if(replace)await Task.Run(()=>desktop.Close());
            if(m.cmd=="stop")desktop.background=false;
            if(t!=token||m.cmd=="stop")return;
            if(!signed)throw new UnauthorizedAccessException();
            if(m.cmd=="search"){
                desktop.background=false;
                var list=await Task.Run(()=>desktop.Search(m.text));
                if(t==token){Send(new{type="page",token=t,mode="search",data=new{list}});Activate();}
            }else if(m.cmd=="preview"||m.cmd=="play"){
                if(!Regex.IsMatch(m.text,@"^BV[A-Za-z0-9]{10}$"))throw new Exception("BV 号格式错误。");
                if(m.cmd=="preview")desktop.background=false;
                await Task.Run(()=>{
                    var c=desktop.Search(m.text).FirstOrDefault(item=>item.bv==m.text);
                    if(c==null)throw new Exception("未找到对应的 BV 号。");
                    if(!String.IsNullOrEmpty(m.uid)&&m.uid!=c.uid)throw new Exception("发布者与保存的记录不符。");
                    desktop.Open(c);
                    if(desktop.background)Desktop.Behind(desktop.main);
                });
                if(t!=token||closing){await Task.Run(()=>desktop.Close());return;}
                bv=m.text;ready=true;
                Send(new{type="opened",token=t});
                if(!desktop.background&&!closing)Activate();
            }else if(ready)await Task.Run(()=>desktop.Control(m.cmd,m.value));
        }catch(UnauthorizedAccessException){signed=false;ready=false;Send(new{type="auth",signed,text="请在哔哩哔哩客户端登录后重新检测。"});}
        catch(Exception ex){if(t==token)Send(new{type=replace?"failed":"error",token=t,text=ex.Message});}
        finally{serial.Release();}
    }
    async Task SampleClient(){
        if(!ready||closing||mode=="idle"||!serial.Wait(0))return;
        int t=token;
        try{
            var data=await Task.Run(()=>desktop.Sample());
            if(data!=null&&t==token)Send(new{type="page",token=t,mode,data});
        }catch(UnauthorizedAccessException){signed=false;ready=false;Send(new{type="auth",signed,text="客户端登录已失效，请重新登录。"});}
        catch(Exception ex){if(t==token){ready=false;Send(new{type="halt",token=t,text=ex.Message});}}
        finally{serial.Release();}
    }
}
