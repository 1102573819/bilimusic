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

    private bool CanUpdate(object shell, string path)
    {
        if (Directory.Exists(path)) return false;
        if (!File.Exists(path)) return true;
        if ((File.GetAttributes(path) & FileAttributes.ReparsePoint) != 0) return false;
        dynamic old = ((dynamic)shell).CreateShortcut(path);
        try
        {
            string target = old.TargetPath;
            return String.IsNullOrEmpty((string)old.Arguments) &&
                (Matches(target, executable) ||
                 (Matches(Path.GetFileName(target), "BiliMusic.exe") && old.Description == Description));
        }
        finally { Marshal.FinalReleaseComObject((object)old); }
    }

    internal string CreateOrRepair()
    {
        if (!Directory.Exists(desktop))
            throw new DirectoryNotFoundException("找不到当前用户的桌面目录。");
        var folder = Path.GetDirectoryName(executable);
        if (!File.Exists(executable) || CheckFiles(folder) != null)
            throw new IOException("请从完整的解压目录重新启动比利音乐。");
        var shell = NewShell();
        try
        {
            string path = Path.Combine(desktop, LinkName);
            if (!CanUpdate(shell, path))
            {
                path = Path.Combine(desktop, AlternateName);
                if (!CanUpdate(shell, path))
                    throw new IOException("桌面同名快捷方式已被占用，请重命名后重试。");
            }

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
                if (!File.Exists(path)) File.Move(temp, path);
                else if (CanUpdate(shell, path)) File.Replace(temp, path, null);
                else throw new IOException("桌面文件已变化，请重试。");
                return Path.GetFileNameWithoutExtension(path);
            }
            finally { if (File.Exists(temp)) File.Delete(temp); }
        }
        finally { Marshal.FinalReleaseComObject(shell); }
    }
}
