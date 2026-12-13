# 比利音乐 · BiliMusic

比利音乐是一个 Windows 11 桌面歌单工具。把「歌名 - 歌手」文本导入面板，为每首歌选定一支 B 站视频，之后就可以按歌单顺序播放。每首歌只需要匹配一次，歌单和选择记录保存在本机。

**非官方项目，与哔哩哔哩无隶属或合作关系。** 项目不包含音乐、视频或账号数据。

## 下载 Windows 版

在 [最新发布页](https://github.com/1102573819/bilimusic/releases/latest) 的 **Assets** 中下载文件名以 `windows-x64.zip` 结尾的便携版。无需安装。

1. 把压缩包完整解压到准备长期保留的文件夹，双击 **BiliMusic.exe**。请保留同目录的 `BiliMusic.exe.config`、`DesktopUI.dll` 和 `lib` 文件夹。
2. 初次启动时，选 **创建或更新** 就能从桌面打开程序。选 **暂不创建** 会保留现有桌面布局，之后不再询问。
3. v0.1.3 起，选过创建的用户在启动时会自动补建缺失的快捷方式，或修复目标程序已不存在的快捷方式。可在 **设置** 里关闭自动修复。旧版本仍可启动时，点 **设置 → 创建或修复桌面快捷方式** 切换到当前版本。请勿单独移动 EXE。

**旧版启动报错 `0x80131515`** 时，请下载 v0.1.2 或更新版本，解压到新文件夹后运行一次，更新桌面快捷方式。现有歌单和视频匹配会保留。

适用于 Windows 11 x64，需要 .NET Framework 4.x 和 [Microsoft Edge WebView2 Runtime](https://developer.microsoft.com/microsoft-edge/webview2/)。GitHub 自动生成的 **Source code** 压缩包需要自行编译。

### 核对 v0.1.3 便携版

下载后可在压缩包所在目录打开 PowerShell，运行 `Get-FileHash .\BiliMusic-v0.1.3-windows-x64.zip -Algorithm SHA256`，与 [v0.1.3 发布页](https://github.com/1102573819/bilimusic/releases/tag/v0.1.3) 的 SHA-256 核对。若结果不同，请勿运行。

运行包中的 `BiliMusic.exe` 和 `DesktopUI.dll` 使用「比利音乐」自签名证书。Windows 默认不信任该证书，可能提示未知发布者。请勿为了消除提示而将证书添加到系统受信任根证书库。自行编译的文件不含此签名。

## 使用前请了解

程序通过 Windows 无障碍接口或网页界面搜索视频、读取标题与播放进度，并执行切歌。B 站[用户使用协议](https://game.bilibili.com/licence/h5/)第 4.2.11 条限制未经事先明确书面许可使用自动程序、脚本等获取平台服务、内容或数据，也涉及协助他人获取。**自动搜索和连播可能涉及这些限制。** 请先核实适用协议及所需授权。公开源码、免费使用或登录普通账号均不代表获得平台授权。

请仅选择有权观看的内容。程序不下载媒体、不提取媒体地址、不绕过会员或地区限制。检测到「试看」就会跳过，包括画质体验提示。界面文字可能缺失或延迟，程序无法鉴定发布者是否拥有版权。

## 从源码运行

准备 Windows 11 x64、.NET Framework 4.x 和 [Microsoft Edge WebView2 Runtime](https://developer.microsoft.com/microsoft-edge/webview2/)。首次构建需要联网访问 NuGet。

1. 下载并解压本仓库，或用 Git 克隆仓库。
2. 进入项目目录，双击 `build.cmd` 或在 PowerShell 中运行 `.\build.cmd`。
3. 构建成功后双击 `BiliMusic.exe`。请保留同目录的 `BiliMusic.exe.config`、`DesktopUI.dll` 和 `lib` 文件夹。

首次构建会从本机 Windows 类型库生成 UI Automation 互操作程序集，并从 [NuGet](https://www.nuget.org/packages/Microsoft.Web.WebView2/1.0.4370.26) 获取指定版本的 WebView2 SDK，核对 SHA-256 后提取运行所需的三个组件。构建脚本见 [build.cmd](build.cmd) 和 [tools](tools)。第三方许可及声明见 [LICENSE.txt](lib/LICENSE.txt) 和 [NOTICE.txt](lib/NOTICE.txt)，仅适用于相应第三方组件。

## 建立歌单

点 **导入文本**，粘贴歌单或打开 [示例歌单](示例歌单.txt)。每行一首，短横线两侧各留一个空格。

```text
修星星的人 - 周深
耀眼的我们 - 周深
```

选中一行，点 **选视频**，从候选中预览，或粘贴 BV 号。核对发布者、作品版本和时长后保存匹配。点 **从选中曲目连播** 开始播放。未匹配的曲目会跳过，遍历一轮后停止。

| 操作 | 默认全局快捷键 |
| --- | --- |
| 上一首 / 下一首 | Ctrl + Shift + ← / → |
| 播放 / 暂停 | Ctrl + Shift + 空格 |
| 增减音量 | Ctrl + Shift + ↑ / ↓ |
| 静音 | Ctrl + Shift + M |

## 兼容性和隐私

- 优先使用哔哩哔哩 Windows 客户端，在 1.17.4 多窗口模式下测试。未检测到客户端时使用独立的 WebView2 窗口。需自行完成登录。
- 搜索和播放会在 B 站留下相应记录，也可能替换正在看的视频。切歌时客户端窗口可能短暂获得焦点。客户端音量控制可能影响同一应用的其他窗口。
- 歌单和匹配关系保存在 `%LOCALAPPDATA%\BiliMusicDesk`。请勿上传这个目录。程序不读取登录凭据。
- 客户端或网页改版可能影响登录识别、进度和连播。详见 [使用说明](使用说明.md)。

## 本地测试

- `node rules.test.cjs` 检查歌单解析、候选排序、视频地址校验和连播顺序。Node.js 仅用于开发测试。
- 退出主程序后运行 `test-local.cmd`。测试会在临时目录验证快捷方式创建、修复和同名文件保护，再用本地无声 WAV 测试网页播放器、暂停、进度拖动和试看跳过。测试使用独立配置，不改动真实桌面。
