# ChatGPT Zen for Windows

[English](README.en.md) · [下载 Windows x64 便携版](https://github.com/JoJoJoinme/chatgpt-zen-windows/releases/latest) · [MIT 许可证](LICENSE)

在正在使用的 ChatGPT 桌面对话里按 **Ctrl + Alt + Z**，隐藏顶部菜单、会话标题行和左侧功能栏。正文和输入框留在原处，可以接着读、接着写。再次按下即可还原。

![两个示意窗口中的文字和输入框位置相同，右侧窗口已隐藏菜单、标题和导航栏](docs/before-after.svg)

## 使用

1. 从 [Releases](https://github.com/JoJoJoinme/chatgpt-zen-windows/releases/latest) 下载名称中带有 `windows-x64` 的 ZIP，解压后双击 **ChatGPTZen.exe**。无需管理员权限。程序未签名，也可以从源码自行构建。
2. 切回希望继续使用的 ChatGPT 主窗口。想要更大的阅读面积，可以先按应用自己的 **F11**。
3. 按 **Ctrl + Alt + Z** 进入或退出。需要紧急还原时按 **Ctrl + Alt + Esc**。切换到其他应用也会退出专注模式。

热键不可用时，双击 **Restore.cmd** 可以单独执行恢复。双击 **Quit.cmd** 会先恢复，再关闭工具并释放热键。工具不设置开机启动。

## 画面与兼容性

默认设置 `mode=keep`。程序从 Windows 可访问性接口取得正文范围，用正文边缘的背景色遮住其余部分。正文和输入框所在区域仍由 ChatGPT 直接接收鼠标和键盘。在这个模式下，隐藏栏占用的空间会留白，文字不会因切换而重新换行。应用里正在生成的回复仍会正常更新。要用模型选择器或标题栏里的按钮，先退出专注模式即可。

已在 Windows x64、ChatGPT 桌面安装包 `OpenAI.Codex 26.1201.5006.0`、单块 4K 屏幕和 150% 缩放下实测。不同版本的界面可能改变。自动识别失败时，工具会保留原画面。可以在 [settings.ini](settings.ini) 选择手动边距，单位为 96 DPI 下的逻辑像素，下一次进入时生效。

实验设置 `mode=fill` 尝试扩大原窗口，可能引起文字重排。实测版本的 F11 窗口会限制尺寸，因此会保留原布局。多屏负坐标和多档 DPI 已做几何测试，尚未在两块混合 DPI 的物理显示器上验收。更多边界见 [验证记录](docs/verification.md)。

## 隐私与恢复

程序不修改 ChatGPT 安装包，不注入 DLL，也不读取聊天数据库、凭据、剪贴板或输入框的值。日常使用时只采样少量边缘像素来确定背景色，无需网络连接。

通知区域里是主程序，另有一个独立恢复进程。工具在改变窗口位置或可见区域前把恢复信息写到 `%LOCALAPPDATA%\ChatGPTZen`。主程序意外结束时，恢复进程会检查窗口身份并还原。这个目录还包含本地诊断日志，请勿直接公开。

## 从源码构建

在带有 .NET Framework 4.x 桌面组件及其 x64 编译器的 Windows 环境中，通过 PowerShell 运行以下命令。构建不下载 NuGet 包。

```powershell
.\source\Build.ps1
.\tests\Run-GeometryTests.ps1
```

生成的 `ChatGPTZen.exe` 位于仓库根目录。几何测试只操作测试程序自己的窗口。可选的[真机测试](tests/Run-LiveTests.ps1)会临时切换真实 ChatGPT 窗口、模拟本工具的两个热键，并验证主程序意外结束后的恢复。它会把部分界面边缘图像写到本地临时目录，适用于已校准的 4K/150% 布局，默认不运行。

这是独立的社区工具，与 OpenAI 无隶属关系。ChatGPT 为 OpenAI 的产品。
