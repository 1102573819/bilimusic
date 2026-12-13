using System;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;

// Only the local panel can request a shortcut. Paths never come from web content.
internal sealed class Portable
{
    private readonly string desktop, executable, marker;
    private const string LinkName = "比利音乐.lnk";
    private const string AlternateName = "比利音乐（便携版）.lnk";
    private const string Description = "比利音乐 · B 站歌单播放器";

    internal Portable(string desktop, string executable, string settings)
    {
        this.desktop = desktop;
        this.executable = Path.GetFullPath(executable);
        marker = Path.Combine(settings, "shortcut-choice.txt");
    }

    internal static string CheckFiles(string folder)
    {
        var required = new[] {
            "BiliMusic.exe.config", "DesktopUI.dll", @"lib\Microsoft.Web.WebView2.Core.dll",
            @"lib\Microsoft.Web.WebView2.WinForms.dll", @"lib\WebView2Loader.dll"
        };
        var missing = required.Where(file => !File.Exists(Path.Combine(folder, file))).ToArray();
        if (missing.Length == 0) return null;
        return "比利音乐缺少以下文件：\n\n" + String.Join("\n", missing) +
            "\n\n请完整解压 Windows x64 运行包，再从解压目录启动 BiliMusic.exe。" +
            "不要单独移动 EXE。启动后可在「设置」中创建桌面快捷方式。\n\n当前目录：" + folder;
    }

    internal bool FirstRun { get { return !File.Exists(marker); } }
    internal bool AutoRepairEnabled { get { return !FirstRun && File.ReadAllText(marker).Trim() == "created"; } }

    internal void Remember(bool enabled)
    {
        File.WriteAllText(marker, enabled ? "created" : "declined");
    }

    private static object NewShell()
    {
        var type = Type.GetTypeFromProgID("WScript.Shell");
        if (type == null) throw new InvalidOperationException("系统无法使用 Windows 快捷方式组件。");
        return Activator.CreateInstance(type);
    }

    private static bool Matches(string a, string b)
    {
        return String.Equals(a, b, StringComparison.OrdinalIgnoreCase);
    }

    private enum LinkState { Missing, Unrelated, Current, Broken, OtherCopy }

    private LinkState Inspect(object shell, string path)
    {
        if (Directory.Exists(path)) return LinkState.Unrelated;
        if (!File.Exists(path)) return LinkState.Missing;
        if ((File.GetAttributes(path) & FileAttributes.ReparsePoint) != 0) return LinkState.Unrelated;
        dynamic old = null;
        try
        {
            old = ((dynamic)shell).CreateShortcut(path);
            string target = old.TargetPath;
            if (!String.IsNullOrEmpty((string)old.Arguments) || String.IsNullOrEmpty(target))
                return LinkState.Unrelated;
            if (Matches(target, executable))
                return Matches((string)old.WorkingDirectory, Path.GetDirectoryName(executable))
                    ? LinkState.Current : LinkState.Broken;
            if (!Matches(Path.GetFileName(target), "BiliMusic.exe") || old.Description != Description)
                return LinkState.Unrelated;
            return File.Exists(target) ? LinkState.OtherCopy : LinkState.Broken;
        }
        catch (COMException) { return LinkState.Unrelated; }
        finally { if ((object)old != null) Marshal.FinalReleaseComObject((object)old); }
    }

    internal void RepairOnStartup()
    {
        if (AutoRepairEnabled) CreateOrRepair(true);
    }

    internal string CreateOrRepair(bool automatic = false)
    {
        if (!Directory.Exists(desktop))
            throw new DirectoryNotFoundException("找不到当前用户的桌面目录。");
        var folder = Path.GetDirectoryName(executable);
        if (!File.Exists(executable) || CheckFiles(folder) != null)
            throw new IOException("请从完整的解压目录重新启动比利音乐。");
        var shell = NewShell();
        try
        {
            var paths = new[] { Path.Combine(desktop, LinkName), Path.Combine(desktop, AlternateName) };
            var states = paths.Select(p => Inspect(shell, p)).ToArray();
            // Prefer repairing an existing link over creating a duplicate, even if the main name is free again.
            int index = Array.IndexOf(states, LinkState.Current);
            if (index < 0) index = Array.IndexOf(states, LinkState.OtherCopy);
            if (index < 0) index = Array.IndexOf(states, LinkState.Broken);
            if (index < 0) index = Array.IndexOf(states, LinkState.Missing);
            if (index < 0) throw new IOException("桌面同名快捷方式已被占用，请重命名后重试。");
            string path = paths[index];
            if (automatic && (states[index] == LinkState.Current || states[index] == LinkState.OtherCopy))
                return Path.GetFileNameWithoutExtension(path);

            // Write a fresh link so stale arguments and run-as settings cannot be inherited.
            string temp = Path.Combine(desktop, ".bilimusic-" + Guid.NewGuid().ToString("N") + ".lnk");
            try
            {
                dynamic link = ((dynamic)shell).CreateShortcut(temp);
                try
                {
                    link.TargetPath = executable;
                    link.WorkingDirectory = folder;
                    link.IconLocation = executable + ",0";
                    link.Description = Description;
                    link.Save();
                }
                finally { Marshal.FinalReleaseComObject((object)link); }
                dynamic check = ((dynamic)shell).CreateShortcut(temp);
                try
                {
                    if (!Matches((string)check.TargetPath, executable) || !Matches((string)check.WorkingDirectory, folder))
                        throw new IOException("快捷方式路径校验失败，请检查解压目录。");
                }
                finally { Marshal.FinalReleaseComObject((object)check); }
                if (Inspect(shell, path) != states[index]) throw new IOException("桌面文件已变化，请重试。");
                if (states[index] == LinkState.Missing) File.Move(temp, path);
                else File.Replace(temp, path, null);
                return Path.GetFileNameWithoutExtension(path);
            }
            finally { if (File.Exists(temp)) File.Delete(temp); }
        }
        finally { Marshal.FinalReleaseComObject(shell); }
    }
}
