using System;
using System.Reflection;
using System.Reflection.Emit;
using System.Runtime.InteropServices;
using System.Runtime.InteropServices.ComTypes;
class Gen:ITypeLibImporterNotifySink {
 [DllImport("oleaut32.dll",CharSet=CharSet.Unicode,PreserveSig=false)]static extern void LoadTypeLibEx(string f,int mode,out ITypeLib lib);
 public void ReportEvent(ImporterEventKind kind,int code,string msg){if(kind!=ImporterEventKind.NOTIF_TYPECONVERTED)Console.WriteLine(msg);}
 public Assembly ResolveRef(object t){return null;}
 static void Main(){
    ITypeLib lib;LoadTypeLibEx(Environment.SystemDirectory+@"\UIAutomationCore.dll",2,out lib);
    var asm=new TypeLibConverter().ConvertTypeLibToAssembly(lib,"DesktopUI.dll",TypeLibImporterFlags.TransformDispRetVals,new Gen(),null,null,"UI",null);
    asm.Save("DesktopUI.dll");
 }
}
