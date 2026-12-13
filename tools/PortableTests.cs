using System;
using System.IO;
using System.Linq;

static class PortableTests
{
    static void Check(bool ok, string name)
    {
        if (!ok) throw new Exception(name);
        Console.WriteLine("OK: " + name);
    }

    static string Package(string root, string version)
    {
        string dir = Directory.CreateDirectory(Path.Combine(root, version)).FullName;
        var exe = Path.Combine(dir, "BiliMusic.exe");
        File.WriteAllText(exe, "");
        Check(Portable.CheckFiles(dir).Contains(@"lib\Microsoft.Web.WebView2.WinForms.dll"), "standalone EXE warning");
        Directory.CreateDirectory(Path.Combine(dir, "lib"));
        foreach (string file in new[] { "DesktopUI.dll", @"lib\Microsoft.Web.WebView2.Core.dll",
                 @"lib\Microsoft.Web.WebView2.WinForms.dll", @"lib\WebView2Loader.dll" })
            File.WriteAllText(Path.Combine(dir, file), "");
        Check(Portable.CheckFiles(dir).Contains("BiliMusic.exe.config"), "missing assembly search configuration");
        File.WriteAllText(Path.Combine(dir, "BiliMusic.exe.config"), "");
        Check(Portable.CheckFiles(dir) == null, "complete package");
        return exe;
    }

    [STAThread]
    static void Main()
    {
        string root = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "test-" + Guid.NewGuid().ToString("N"));
        var desk = Directory.CreateDirectory(Path.Combine(root, "模拟 桌面")).FullName;
        try
        {
            var first = Package(root, "旧版本");
            var next = Package(root, "新版 便携");
            var app = new Portable(desk, first, root);
            app.RepairOnStartup();
            Check(Directory.GetFiles(desk).Length == 0, "first launch waits for consent");
            Check(app.FirstRun, "prompt on first launch");
            app.Remember(false);
            app.RepairOnStartup();
            Check(!new Portable(desk, first, root).FirstRun && Directory.GetFiles(desk).Length == 0, "decline persists");
            var path = Path.Combine(desk, app.CreateOrRepair() + ".lnk");
            app.Remember(true);
            dynamic shell = Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell"));
            Check((string)shell.CreateShortcut(path).TargetPath == first, "create");
            var moved = new Portable(desk, next, root);
            Check(!moved.FirstRun && moved.AutoRepairEnabled, "remember across upgrades");
            moved.RepairOnStartup();
            Check((string)shell.CreateShortcut(path).TargetPath == first, "keep a working link to another version");
            File.Delete(first);
            moved.RepairOnStartup();
            Check((string)shell.CreateShortcut(path).TargetPath == next, "repair missing target");
            File.Delete(path);
            moved.RepairOnStartup();
            Check(File.Exists(path), "recreate deleted link");
            var modified = File.GetLastWriteTimeUtc(path);
            moved.RepairOnStartup();
            Check(File.GetLastWriteTimeUtc(path) == modified, "do not rewrite healthy link");
            moved.Remember(false);
            moved.RepairOnStartup();
            Check(File.Exists(path), "disabling auto-repair does not delete the link");
            File.Delete(path);
            moved.RepairOnStartup();
            Check(!File.Exists(path), "respect opt-out after deletion");
            moved.CreateOrRepair();
            dynamic link = shell.CreateShortcut(path);
            Check((string)link.TargetPath == next && (string)link.WorkingDirectory == Path.GetDirectoryName(next)
                && Directory.GetFiles(desk).Length == 1, "repair and update in place");
            link.TargetPath = Path.Combine(root, "other.exe");
            link.Save();
            byte[] before = File.ReadAllBytes(path);
            var other = Path.Combine(desk, moved.CreateOrRepair() + ".lnk");
            Check(other != path && File.ReadAllBytes(path).SequenceEqual(before), "preserve unrelated link");
            link = shell.CreateShortcut(other);
            link.Arguments = "--custom";
            link.Save();
            bool refused = false;
            try { moved.CreateOrRepair(); }
            catch (IOException) { refused = true; }
            Check(refused && (string)shell.CreateShortcut(other).Arguments == "--custom"
                && Directory.GetFiles(desk).Length == 2, "both names occupied");
        }
        finally { Directory.Delete(root, true); }
    }
}
