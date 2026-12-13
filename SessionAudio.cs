using System;
using System.Diagnostics;
using System.Runtime.InteropServices;

// Windows Core Audio. Match audio sessions to the installed desktop executable.
static class SessionAudio{
 [ComImport, Guid("BCDE0395-E52F-467C-8E3D-C4579291692E")] class Devices{}
 [ComImport, Guid("A95664D2-9614-4F35-A746-DE8DB63617E6"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
 interface IDevices{void Skip();void Default(int flow,int role,out IDevice device);}
 [ComImport, Guid("D666063F-1587-4E43-81F1-B948E807363F"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
 interface IDevice{void Activate(ref Guid iid,uint ctx,IntPtr parameters,[MarshalAs(UnmanagedType.IUnknown)] out object instance);}
 [ComImport, Guid("77AA99A0-1BD6-484F-8BC7-2C654C9A9B6F"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
 interface IManager{void M1();void M2();void Sessions(out ISessions sessions);}
 [ComImport, Guid("E2F5BB11-0570-40CA-ACDD-3AA01277DEE8"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
 interface ISessions{void Count(out int n);void Get(int i,[MarshalAs(UnmanagedType.IUnknown)]out object s);}
 [ComImport, Guid("BFB7FF88-7239-4FC9-8FA2-07C950BE9C6D"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
 interface IControl{void A();void B();void C();void D();void E();void F();void G();void H();void I();void J();void K();[PreserveSig]int Pid(out int id);}
 [ComImport, Guid("87CE5498-68D6-44E5-9215-6DA47EF883D8"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
 interface IVolume{void Volume(float v,IntPtr ctx);void Read(out float v);void Mute([MarshalAs(UnmanagedType.Bool)]bool m,IntPtr ctx);void Muted([MarshalAs(UnmanagedType.Bool)]out bool m);}
 public static object Set(string path,string cmd,double value){
    IDevice dev;var enumerator=(IDevices)new Devices();enumerator.Default(0,1,out dev);
    var guid=typeof(IManager).GUID;object obj;dev.Activate(ref guid,23,IntPtr.Zero,out obj);
    ISessions ss;((IManager)obj).Sessions(out ss);int n;ss.Count(out n);int found=0;
    for(int i=0;i<n;i++){
        object s;ss.Get(i,out s);int id;
        if(((IControl)s).Pid(out id)<0||id==0)continue;
        try{using(var proc=Process.GetProcessById(id)){if(!String.Equals(proc.MainModule.FileName,path,StringComparison.OrdinalIgnoreCase))continue;}}catch{continue;}
        var vol=(IVolume)s;
        if(cmd=="read"){float level;bool muted;vol.Read(out level);vol.Muted(out muted);return new{level,muted};}
        if(cmd=="volume")vol.Volume((float)Math.Max(0,Math.Min(1,value)),IntPtr.Zero);
        else vol.Mute(value!=0,IntPtr.Zero);
        found++;
    }
    if(found==0)throw new Exception("当前输出设备未找到哔哩哔哩音频会话，请使用客户端音量。");
    return null;
 }
}
