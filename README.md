# Desktop Groups

一个使用 C#、.NET 8 和 WPF 编写的 Windows 桌面分组工具原型。

当前版本用于验证最小流程：选择文件夹、列出内容、刷新，以及双击调用系统默认程序打开项目。

## 开发环境

安装以下任一组合：

- Visual Studio 2022 Community，并选择“.NET 桌面开发”工作负载；
- .NET 8 SDK，以及支持 C# 的编辑器。

验证 SDK：

```powershell
dotnet --version
```

## 运行与调试

Visual Studio：

1. 打开 `DesktopGroups.csproj`。
2. 在 `MainWindow.xaml.cs` 的 `ChooseFolder_Click` 或 `LoadFolder` 方法内设置断点。
3. 按 `F5` 启动调试。
4. 选择一个测试文件夹，观察断点和“局部变量”窗口。
5. 使用 `Ctrl+F5` 可不附加调试器运行。

命令行：

```powershell
dotnet restore
dotnet build
dotnet run
```

建议只用临时测试目录调试后续的移动、复制和删除功能。
