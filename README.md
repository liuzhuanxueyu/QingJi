# 轻记 · 清新柔和的多窗口桌面便签

「轻记」是一款面向 Windows 10 / 11 的轻量桌面便签工具：薄荷绿与奶油色系的柔和界面、每张便签一个独立小窗、随时唤起速记、支持插入和查看图片，并且**免安装、绿色便携、解压即用**。

## 下载使用

前往 [Releases](https://github.com/liuzhuanxueyu/QingJi/releases/latest) 下载 **QingJi-Portable-v1.0.0.zip**，完整解压后打开 `轻记便签` 文件夹，双击 `轻记便签.exe` 即可。

- 不需要安装 .NET 或 SQLite（使用 Windows 自带的 .NET Framework 4.x 与 `winsqlite3.dll`）。
- 首次运行如果被 SmartScreen 提示，点「更多信息 → 仍要运行」即可。
- 首次打开会带一条「欢迎来到轻记」示例便签，可以直接删除它开始使用。

## 功能

- **多窗口便签**：每张便签都是一个独立的小窗，可同时打开多个、自动错位层叠，关掉小窗不会删除便签。
- **自动保存**：停止输入约半秒自动写入，关闭小窗、切换小窗或退出前也会兜底保存。
- **快速速记**：`Ctrl+Alt+N` 随时唤起居中的速记小窗，写完按 `Ctrl+Enter` 存档，点击提示条即可打开。
- **插入与查看图片**：支持「插入图片」按钮、`Ctrl+V` 粘贴、把图片拖进窗口；底部缩略图条点击后用查看器看大图，支持缩放、拖动、切换与 `Esc` 关闭，右键可移除。
- **轻量富文本**：标题、正文，加粗 / 斜体 / 下划线 / 项目符号列表，链接点击可用。
- **6 种柔和纸色**：奶白、薄荷、蜜桃、薰衣草、晴空、奶油黄，点一下换个心情。
- **窗口置顶与删除**：单条便签可置顶；删除便签前二次确认，图片与文字一并清理。
- **托盘与单实例**：主窗口关闭后收进系统托盘；重复启动会唤回已有主窗口；重启后恢复上次打开的小窗与位置。
- **搜索与整理**：主界面支持按标题 / 正文搜索、置顶到列表最前、最近便签卡片。

## 数据存放与迁移

所有数据与配置都保存在**程序所在文件夹**中，不写注册表、不写 AppData：

```
轻记便签/
├── 轻记便签.exe
├── data.db          # SQLite：便签文字、富文本、标题、纸色、窗口位置、设置、图片相对路径
└── images/          # 图片原图，按便签 ID 分文件夹
```

- 数据库里的图片路径都是 `images/便签ID/图片ID.jpg` 这样的相对路径，主窗口位置、打开的小窗列表等配置都存放在 `data.db` 的 `settings` 表。
- **备份 / 迁移**：先从托盘菜单「退出轻记」，再把整个文件夹复制走即可，换路径、换电脑都不会丢数据。
- **重置数据**：退出后删除 `data.db` 与 `images/`，再次启动会重新生成示例便签。
- 图片支持 PNG / JPG / BMP / GIF / TIFF；WebP、HEIC 暂不支持。

## 从源码构建

环境：Windows 10 / 11，使用系统自带的 .NET Framework 4.x 编译器 `csc.exe`，无需额外 SDK。

```powershell
powershell -ExecutionPolicy Bypass -File .\src\build.ps1
```

脚本会编译 `src\*.cs`、嵌入图标与欢迎插画，用 `--seed-only` 生成干净的初始 `data.db` 与示例图片，并在 `release\` 下输出可执行目录和绿色便携版压缩包。

> 说明：仓库中的欢迎插画以 Base64 文本 `src/assets/welcome.jpg.b64` 保存（脚本自动解码为 `src/assets/welcome.jpg`）；`src/assets/app.ico` 缺少时会调用 `src/tools/IconGen.cs` 自动生成，因此克隆后无需额外下载素材即可构建。

## 目录结构

```
.
├── README.md
├── .gitignore
└── src
    ├── build.ps1             # 编译与打包脚本
    ├── app.manifest          # DPI 与系统版本清单
    ├── Program.cs            # 入口、单实例、异常提示
    ├── QingAppContext.cs     # 托盘、热键、窗口与便签管理
    ├── MainForm.cs           # 主界面（搜索 / 列表 / 最近便签）
    ├── NoteForm.cs           # 便签小窗（编辑、自动保存、图片）
    ├── QuickCaptureForm.cs   # 速记小窗
    ├── ImageViewerForm.cs    # 图片查看器
    ├── Panels.cs             # 侧栏列表、Hero、最近便签、图片缩略图条
    ├── BaseControls.cs       # 圆角窗体、按钮、搜索框、提示条、确认框
    ├── DataStore.cs          # SQLite 数据层与欢迎便签
    ├── Sqlite.cs             # winsqlite3.dll P/Invoke 封装
    ├── Theme.cs              # 主题色、纸张配色、图标与缩略图缓存
    ├── Models.cs / Native.cs # 数据模型、文本工具与 Win32 封装
    ├── assets/               # 应用图标与欢迎插画
    └── tools/IconGen.cs      # 生成多尺寸 app.ico 的小工具
```