using System;
using System.Diagnostics;
using System.Drawing;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text.RegularExpressions;
using System.Threading;
using Microsoft.Win32;
using UI;
using AE=UI.IUIAutomationElement;
static class CT{public const int Edit=50004,Document=50030,Hyperlink=50005,Slider=50015;}
class BNode{
    public AE el; public string name="",val="",css="",id="";public int type;public Rectangle box;
    public override string ToString(){return type.ToString()+" "+name.Substring(0,Math.Min(name.Length,46))+" "+val.Split('&')[0]+" ["+css+"] "+id+" "+box;}
}
class BPage{
    public IntPtr h;public List<BNode> a=new List<BNode>();
    public BNode search {get{return a.FirstOrDefault(n=>n.type==CT.Edit&&n.name.Contains("搜索"));}}
    public string doc {get{return a.Where(n=>n.type==CT.Document).Select(n=>n.val).FirstOrDefault(x=>x.Contains("/player.html"))??"";}}
    public string bv {get{return Regex.Match(doc,@"[?&]bvid=(BV\w{10})").Groups[1].Value;}}
    public bool main {get{return a.Any(n=>n.type==CT.Document&&n.val.StartsWith("https://bilipc.bilibili.com/index.html"));}}
}
partial class Desktop {
    public string path;
    public Desktop(){ path=Locate(); }
    public static string Locate(){
        var dirs=new List<string>();
        foreach(var hive in new[]{RegistryHive.CurrentUser,RegistryHive.LocalMachine})
        foreach(var view in new[]{RegistryView.Registry64,RegistryView.Registry32}){
            try{
                using(var reg=RegistryKey.OpenBaseKey(hive,view))
                using(var k=reg.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Uninstall\BiliBili")){
                    if(k==null)continue;
                    string icon=(k.GetValue("DisplayIcon") as string??"").Split(',')[0].Trim('"');
                    if(icon!="")dirs.Add(Path.GetDirectoryName(icon));
                    dirs.Add(k.GetValue("InstallLocation") as string);
                }
            }catch{}
        }
        foreach(string var in new[]{"ProgramFiles","ProgramFiles(x86)","LOCALAPPDATA"})dirs.Add(Path.Combine(Environment.GetEnvironmentVariable(var)??"","bilibili"));
        dirs.Add(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"Programs","bilibili"));
        foreach(var p in Process.GetProcessesByName("哔哩哔哩"))try{dirs.Add(Path.GetDirectoryName(p.MainModule.FileName));}catch{}
        foreach(string dir in dirs.Where(x=>!String.IsNullOrEmpty(x)&&Path.IsPathRooted(x))){
            string f=Path.Combine(dir,"哔哩哔哩.exe"); if(File.Exists(f))return f;
        }
        return null;
    }
    delegate bool Callback(IntPtr h,IntPtr arg);
    [DllImport("user32.dll")]static extern bool EnumWindows(Callback cb,IntPtr x);
    [DllImport("user32.dll")]static extern uint GetWindowThreadProcessId(IntPtr h,out int pid);
    [DllImport("user32.dll")]static extern bool IsWindowVisible(IntPtr h);
    [DllImport("user32.dll")]static extern bool IsIconic(IntPtr h);
    [DllImport("user32.dll")]static extern bool ShowWindowAsync(IntPtr h,int cmd);
    [DllImport("user32.dll")]static extern bool SetForegroundWindow(IntPtr h);
    [DllImport("user32.dll")]static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")]static extern bool PostMessage(IntPtr h,int msg,IntPtr wp,IntPtr lp);
    public List<IntPtr> Windows(){
        var pids=new HashSet<int>();
        foreach(var p in Process.GetProcessesByName("哔哩哔哩"))try{if(String.Equals(p.MainModule.FileName,path,StringComparison.OrdinalIgnoreCase))pids.Add(p.Id);}catch{}
        var list=new List<IntPtr>();
        EnumWindows((h,x)=>{int id;GetWindowThreadProcessId(h,out id);if(pids.Contains(id)&&IsWindowVisible(h))list.Add(h);return true;},IntPtr.Zero);
        return list;
    }
    [DllImport("user32.dll")]static extern bool EnumChildWindows(IntPtr h,Callback cb,IntPtr x);
    [DllImport("user32.dll",CharSet=CharSet.Unicode)]static extern int GetClassName(IntPtr h,System.Text.StringBuilder b,int n);
    [DllImport("oleacc.dll")]static extern int AccessibleObjectFromWindow(IntPtr h,uint id,ref Guid iid,[MarshalAs(UnmanagedType.Interface)]out object ret);
    static IntPtr Render(IntPtr h){
        IntPtr result=IntPtr.Zero;
        EnumChildWindows(h,(w,p)=>{var b=new System.Text.StringBuilder(120);GetClassName(w,b,120);
            if(b.ToString()=="Chrome_RenderWidgetHostHWND"){result=w;return false;}return true;},IntPtr.Zero);
        return result;
    }
    static object Wake(IntPtr h){
        object obj=null;var id=new Guid("618736e0-3c3d-11cf-810c-00aa00389b71");
        var child=Render(h);
        AccessibleObjectFromWindow(h,0xfffffffc,ref id,out obj);
        if(child!=IntPtr.Zero)AccessibleObjectFromWindow(child,0xfffffffc,ref id,out obj);
        return obj;
    }
    IUIAutomation u;
    public BPage Read(IntPtr h){
        object obj=Wake(h);
        var page=new BPage{h=h};
        if(u==null){u=new CUIAutomation8();}
        var req=u.CreateCacheRequest();
        foreach(int id in new[]{30003,30005,30001,30012,30011,30045})req.AddProperty(id);
        var root=u.ElementFromHandle(h);var all=root.FindAllBuildCache(TreeScope.TreeScope_Subtree,u.CreateTrueCondition(),req);
        int count=all.Length;
        for(int i=0;i<count;i++){
            var el=all.GetElement(i);var b=el.CachedBoundingRectangle;
            var n=new BNode{el=el,name=(el.CachedName??"").Trim(),type=el.CachedControlType,css=el.CachedClassName??"",id=el.CachedAutomationId??"",
              box=Rectangle.FromLTRB(b.left,b.top,b.right,b.bottom)};
            if(n.type==CT.Document||n.type==CT.Hyperlink||n.type==CT.Edit&&n.name.Contains("搜索"))
                n.val=el.GetCachedPropertyValue(30045) as string??"";
            page.a.Add(n);
        }
        GC.KeepAlive(obj);return page;
    }
}
