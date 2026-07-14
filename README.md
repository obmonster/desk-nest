# DeskNest

DeskNest 是使用 C#、.NET 8 和 WPF 编写的轻量 Windows 桌面围栏工具。它不修改 Windows 原生桌面图标，而是用独立透明窗口显示指定文件夹中的项目。

当前版本提供：

- 多个独立的半透明桌面分组；
- Windows Shell 真实文件、文件夹及快捷方式图标；
- 首次运行自动创建“程序”和“文件夹”分组；
- “程序”分组合并用户桌面与公共桌面；
- 自定义分组名称和来源文件夹；
- 双击打开文件或文件夹；
- 从桌面或资源管理器拖入项目时只保存引用，不移动原文件；
- 支持拖动图标调整顺序，并自动保存排列；
- 拖动、缩放、折叠和展开分组；
- 自动监听文件夹内容变化；
- 通过分组右键菜单完成配置和退出；
- 自动保存各分组的名称、文件夹、位置、尺寸和折叠状态。

用户配置保存在：

```text
%LOCALAPPDATA%\DeskNest\settings.json
```

## 开发环境

安装 .NET 8 SDK，或使用带有“.NET 桌面开发”工作负载的 Visual Studio 2022。

```powershell
dotnet restore
dotnet build
dotnet run
```

## 生成安装程序

安装 Inno Setup 6：

```powershell
winget install --id JRSoftware.InnoSetup -e
```

最简单的方式是在项目根目录双击：

```text
publish.bat
```

运行打包脚本：

```powershell
.\scripts\package.ps1
```

安装包输出到：

```text
bin\Installer\DeskNest-Setup-1.0.0-win-x64.exe
```
