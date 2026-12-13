using System;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Web.Script.Serialization;
using System.Windows.Forms;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.WinForms;

[assembly: AssemblyTitle("比利音乐")]
[assembly: AssemblyProduct("比利音乐")]
[assembly: AssemblyVersion("0.1.3.0")]
[assembly: AssemblyFileVersion("0.1.3.0")]

static class Start {
    [DllImport("user32.dll")] static extern bool SetProcessDPIAware();
    public static string Dir=AppDomain.CurrentDomain.BaseDirectory;
    [STAThread] static void Main(string[] args){
        SetProcessDPIAware();
        string missing=Portable.CheckFiles(Dir);
        if(missing!=null){
            MessageBox.Show(missing,"比利音乐 · 请完整解压",MessageBoxButtons.OK,MessageBoxIcon.Warning);
            return;
        }
#if LOCAL_TEST
        const string instance=@"Local\BiliMusicPanel_LocalTest";
#else
        const string instance=@"Local\BiliMusicPanel_1";
#endif
        using(var mutex=new System.Threading.Mutex(false,instance)){
            try{if(!mutex.WaitOne(0)){MessageBox.Show("比利音乐已打开，请查看任务栏。");return;}}catch(System.Threading.AbandonedMutexException){}
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            try{Run(args);}catch(Exception e){MessageBox.Show(e.Message,"比利音乐 · 启动错误");}
        }
    }
    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.NoInlining)]
    static void Run(string[] args){
#if LOCAL_TEST
        Application.Run(new Desk(true));
#else
        Application.Run(new Desk(false));
#endif
    }
}
class Msg { public string uid{get;set;}  public string cmd{get;set;} public string text{get;set;} public int token{get;set;} public double value{get;set;} public string[] keys{get;set;} }
partial class Desk:Form {
    [DllImport("user32.dll")] static extern bool RegisterHotKey(IntPtr h,int id,uint mod,uint key);
    [DllImport("user32.dll")] static extern bool UnregisterHotKey(IntPtr h,int id);
    readonly JavaScriptSerializer json=new JavaScriptSerializer{MaxJsonLength=8000000};
    readonly Form browser=new Form{Text="比利音乐  /  哔哩哔哩",StartPosition=FormStartPosition.Manual};
    readonly WebView2 panel=new WebView2{Dock=DockStyle.Fill};
    readonly WebView2 site=new WebView2{Dock=DockStyle.Fill};
    readonly Timer poll=new Timer{Interval=600};
    CoreWebView2Environment environment;
    Form profile;
    Portable portable;
    bool autoShortcut;
    string shortcutWarning="";
    readonly string folder=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"BiliMusicDesk");
    string file,mode="idle",bv="",script;
    bool busy,ready,closing,testing;
    int token;
    string[] registered=new string[0];
    static string Resource(string name){
        using(var r=new StreamReader(Assembly.GetExecutingAssembly().GetManifestResourceStream(name),Encoding.UTF8))return r.ReadToEnd();
    }
    public Desk(bool test){
        testing=test;if(!test)desktop=new Desktop();
        if(test){folder=Path.Combine(folder,"fixture");var timeout=new Timer{Interval=36000};timeout.Tick+=(o,e)=>Close();timeout.Start();}
        Icon=Icon.ExtractAssociatedIcon(Application.ExecutablePath);
        browser.Icon=Icon;
        Text="比利音乐  ·  B 站音乐";StartPosition=FormStartPosition.Manual;
        var area=Screen.PrimaryScreen.WorkingArea;
        double scale;using(var g=CreateGraphics())scale=g.DpiX/96.0;
        Width=Math.Min((int)(438*scale),area.Width-10);Height=Math.Min((int)(670*scale),area.Height-22);
        MinimumSize=new Size(350,450);Location=new Point(area.Right-Width-12,area.Top+(area.Height-Height)/2);
        browser.Bounds=new Rectangle(area.Left+8,area.Top+12,Math.Max(640,area.Width-Width-32),area.Height-24);
        Controls.Add(panel);browser.Controls.Add(site);
        browser.FormClosing+=(o,e)=>{if(!closing&&e.CloseReason==CloseReason.UserClosing){e.Cancel=true;browser.WindowState=FormWindowState.Minimized;}};
        FormClosing+=(o,e)=>{closing=true;poll.Stop();if(native){try{desktop.Close();}catch{}}if(login!=null)login.Dispose();Unbind();if(profile!=null)profile.Dispose();browser.Dispose();};
        Shown+=async (o,e)=>{try{await Init();}catch(Exception ex){if(testing)File.WriteAllText(Path.Combine(folder,"error.txt"),ex.ToString());else MessageBox.Show(ex.ToString(),"比利音乐 · 未能启动");Close();}};
    }
    async Task Init(){
        Directory.CreateDirectory(folder);file=Path.Combine(folder,"library.json");
        if(!testing){
            portable=new Portable(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory),Application.ExecutablePath,folder);
            try{
                autoShortcut=portable.AutoRepairEnabled;
                portable.RepairOnStartup();
            }catch(Exception ex){shortcutWarning="快捷方式自动修复失败。"+ex.Message;}
        }
        CoreWebView2Environment.SetLoaderDllFolderPath(Path.Combine(Start.Dir,"lib"));
        var env=await CoreWebView2Environment.CreateAsync(null,Path.Combine(folder,"WebView"));
        environment=env;
        await panel.EnsureCoreWebView2Async(env);
        await site.EnsureCoreWebView2Async(env);
        var p=panel.CoreWebView2;var w=site.CoreWebView2;
        p.Settings.AreDefaultContextMenusEnabled=false;
        p.Settings.AreBrowserAcceleratorKeysEnabled=false;
        p.Settings.IsZoomControlEnabled=false;
        p.NavigationStarting+=(o,e)=>{if(e.Uri!="about:blank"&&!e.Uri.StartsWith("data:text/html"))e.Cancel=true;};
        p.NewWindowRequested+=(o,e)=>e.Handled=true;
        p.WebMessageReceived+=async (o,e)=>{
            if(e.Source!="about:blank")return;
            try{await Dispatch(json.Deserialize<Msg>(e.WebMessageAsJson));}
            catch(Exception err){Send(new{type="error",text=err.Message});}
        };
        w.Settings.IsWebMessageEnabled=false;
        w.Settings.AreHostObjectsAllowed=false;
        w.DownloadStarting+=(o,e)=>e.Cancel=true;
        w.PermissionRequested+=(o,e)=>e.State=CoreWebView2PermissionState.Deny;
        w.NavigationStarting+=(o,e)=>{
            if(e.Uri=="about:blank"||testing&&e.Uri.StartsWith("data:text/html"))return;
            string id=VideoId(e.Uri);
            if(mode=="search"&&id!=""){e.Cancel=true;BeginInvoke(new Action(()=>Preview(id)));return;}
            if(mode=="search"&&e.Uri.StartsWith("https://search.bilibili.com/")){ready=false;return;}
            if((mode=="preview"||mode=="play")&&id!=""&&id==bv){ready=false;return;}
            e.Cancel=true;
        };
        w.NewWindowRequested+=(o,e)=>{
            e.Handled=true;var id=VideoId(e.Uri);
            if(mode=="search"&&id!="")BeginInvoke(new Action(()=>Preview(id)));
        };
        w.DOMContentLoaded+=(o,e)=>{if(mode!="idle"&&site.Source!=null&&VideoId(site.Source.AbsoluteUri)==bv&&bv!="")ready=true;};
        w.NavigationCompleted+=(o,e)=>{
            if(e.IsSuccess)ready=true;
            else if(e.WebErrorStatus!=CoreWebView2WebErrorStatus.OperationCanceled)
                Send(new{type="failed",token,text="网页加载失败 · "+e.WebErrorStatus.ToString()});
        };
        script="(()=>{"+Resource("rules")+"\n"+Resource("player")+"\n})()";
        poll.Tick+=async (o,e)=>await Poll();
        poll.Start();
        string logo;
        using(var image=Assembly.GetExecutingAssembly().GetManifestResourceStream("logo"))
        using(var bytes=new MemoryStream()){image.CopyTo(bytes);logo=Convert.ToBase64String(bytes.ToArray());}
        panel.NavigateToString(Resource("panel").Replace("/*LOGO*/",logo).Replace("/*RULES*/",Resource("rules")).Replace("/*APP*/",Resource("app")+(testing?Resource("fixtureJS"):"")));
    }
    string VideoId(string url){
        if(testing)return bv;
        var m=Regex.Match(url??"",@"^https://(?:www\.)?bilibili\.com/video/(BV[A-Za-z0-9]{10})(?:[/?#]|$)");
        return m.Success?m.Groups[1].Value:"";
    }
    void Send(object obj){if(!closing)panel.CoreWebView2.PostWebMessageAsJson(json.Serialize(obj));}
    void ShowSite(){
        if(!browser.Visible)browser.Show();
        browser.WindowState=FormWindowState.Normal;browser.Activate();
    }
    void Open(string kind,string id){
        mode=kind;bv=id;ready=false;
        if(mode=="preview"||!browser.Visible)ShowSite();
        if(testing){site.NavigateToString(Resource("fixture").Replace("{{ID}}",id).Replace("{{PROMPT}}",id.EndsWith("02")?"登录 免费享高清视频 试看30秒":""));return;}
        site.CoreWebView2.Navigate("https://www.bilibili.com/video/"+id+"/");
    }
    void Preview(string id){
        if(mode!="search")return;
        Send(new{type="picked",token,bv=id});Open("preview",id);
    }
    async Task ShowProfile(string uid){
        if(!Regex.IsMatch(uid??"","^[0-9]{1,20}$")||mode!="preview")return;
        if(profile!=null)profile.Dispose();
        var window=new Form{Text="核对发布者 · UID "+uid,Width=900,Height=650,StartPosition=FormStartPosition.CenterScreen};
        profile=window;
        var view=new WebView2{Dock=DockStyle.Fill};
        window.Controls.Add(view);window.Show();
        await view.EnsureCoreWebView2Async(environment);
        if(window.IsDisposed)return;
        var w=view.CoreWebView2;
        w.Settings.IsWebMessageEnabled=false;
        w.Settings.AreHostObjectsAllowed=false;
        w.NewWindowRequested+=(o,e)=>e.Handled=true;
        w.DownloadStarting+=(o,e)=>e.Cancel=true;
        w.PermissionRequested+=(o,e)=>e.State=CoreWebView2PermissionState.Deny;
        w.NavigationStarting+=(o,e)=>{if(!e.Uri.StartsWith("https://space.bilibili.com/"))e.Cancel=true;};
        w.Navigate("https://space.bilibili.com/"+uid);
    }
    async Task Dispatch(Msg m){
        if(m.cmd=="auth"||m.cmd=="login"){await Account(m.cmd=="login");return;}
        if(native&&Regex.IsMatch(m.cmd,"^(profile|show|search|preview|play|stop|pause|resume|volume|mute|seek)$")){await Route(m);return;}
        switch(m.cmd){
        case "load":
            Send(new{type="load",data=File.Exists(file)?File.ReadAllText(file):"",testing,native,
                askShortcut=!testing&&portable.FirstRun,autoShortcut,shortcutWarning});break;
        case "shortcut":
            if(testing)return;
            if(m.value!=0 && m.value!=1 && m.value!=2)return;
            string result="";
            try{
                if(m.value!=0)result="桌面快捷方式「"+portable.CreateOrRepair()+"」已指向当前程序。";
                if(m.value!=2){
                    portable.Remember(m.value==1);
                    autoShortcut=m.value==1;
                    result+=autoShortcut?"已开启自动修复。":"自动修复已关闭，现有快捷方式不会删除。";
                }
                shortcutWarning="";
            }catch(Exception ex){
                shortcutWarning=result+"未能完成快捷方式设置。"+ex.Message;
                Send(new{type="shortcut",ok=false,allowDismiss=m.value==0,autoShortcut,text=shortcutWarning});break;
            }
            Send(new{type="shortcut",ok=true,autoShortcut,text=result});break;
        case "save":
            if(testing)break;
            json.DeserializeObject(m.text);
            File.WriteAllText(file+".tmp",m.text,new UTF8Encoding(false));
            if(File.Exists(file))File.Replace(file+".tmp",file,file+".bak");else File.Move(file+".tmp",file);
            Send(new{type="saved"});break;
        case "hotkeys": Bind(m.keys);break;
        case "pin": TopMost=m.value==1;break;
        case "show": ShowSite();break;
        case "profile": if(token==m.token)await ShowProfile(m.text);break;
        case "search":
            if(String.IsNullOrEmpty(m.text)||m.text.Length>260)return;
            token=m.token;mode="search";bv="";ready=false;ShowSite();
            site.CoreWebView2.Navigate("https://search.bilibili.com/all?keyword="+Uri.EscapeDataString(m.text));break;
        case "preview":case "play":
            if(!Regex.IsMatch(m.text,@"^BV[A-Za-z0-9]{10}$"))return;
            token=m.token;Open(m.cmd,m.text);break;

        case "stop":
            token=m.token;mode="idle";ready=false;bv="";
            site.CoreWebView2.Navigate("about:blank");browser.Hide();break;
        case "pause":case "resume":case "volume":case "mute":case "seek":
            if(m.token!=token||!ready||VideoId(site.Source.AbsoluteUri)!=bv||bv=="")return;
            string v=json.Serialize(Math.Max(0,Math.Min(1,m.value)));
            string act=m.cmd=="pause"?"v.pause()":m.cmd=="resume"?"v.play().catch(()=>{})":m.cmd=="mute"?"v.muted="+(m.value==1?"true":"false"):m.cmd=="volume"?"v.volume="+v:"if(isFinite(v.duration))v.currentTime=v.duration*"+v;
            await site.ExecuteScriptAsync("(()=>{const v=document.querySelector('#bilibili-player video, .bpx-player-container video');if(v){"+act+";}})()");break;
        case "test":
            if(testing&&m.text=="minimize")browser.WindowState=FormWindowState.Minimized;
            if(testing){File.AppendAllText(Path.Combine(folder,"test.txt"),m.text+"\n");if(m.text=="done")BeginInvoke(new Action(Close));}break;
        }
    }
    async Task Poll(){
        if(native){await SampleClient();return;}
        if(busy||!ready||mode=="idle"||closing)return;
        int t=token;string k=mode;
        busy=true;
        try{
            var url=site.Source.AbsoluteUri;
            if(k=="search"?!url.StartsWith("https://search.bilibili.com/"):VideoId(url)!=bv){
                if(url!="about:blank")Send(new{type="failed",token=t,text="页面已切换"});return;
            }
            var data=await site.ExecuteScriptAsync(testing?script.Replace("id(location.pathname)","document.body.dataset.id"):script);
            if(t==token&&k==mode&&ready&&!closing&&data!="null")
                Send(new{type="page",token=t,mode=k,data=json.DeserializeObject(data)});
        }catch(Exception e){if(!closing&&token==t)Send(new{type="failed",token=t,text=e.Message});}
        finally{busy=false;}
    }
    void Unbind(){for(int i=0;i<registered.Length;i++)UnregisterHotKey(Handle,200+i);registered=new string[0];}
    int TryBind(string[] keys){
        registered=keys;
        for(int i=0;i<keys.Length;i++){
            if(String.IsNullOrEmpty(keys[i]))continue;
            string[] s=keys[i].Split('+');int mod,key;
            if(s.Length!=2||!int.TryParse(s[0],out mod)||mod<1||mod>7||!int.TryParse(s[1],out key)||key<8||key>254||
                !RegisterHotKey(Handle,200+i,(uint)(mod|0x4000),(uint)key))return i;
        }
        return -1;
    }
    void Bind(string[] keys){
        if(keys==null||keys.Length!=6)return;
        var old=registered;Unbind();int bad=TryBind(keys);
        if(bad>=0){Unbind();TryBind(old);}
        Send(new{type="bound",bad,keys=registered});
    }
    protected override void WndProc(ref Message m){
        if(m.Msg==0x312&&panel.CoreWebView2!=null)Send(new{type="hot",index=m.WParam.ToInt32()-200});
        base.WndProc(ref m);
    }
}
