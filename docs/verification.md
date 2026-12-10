# 验证范围 / Verification

以下是首次 Windows x64 发布前的实机结果。可复查的测试程序在 [tests](../tests) 中。界面示意图使用合成内容。原始桌面日志及截图不随项目公开。

| 检查 | 实测结果 |
| --- | --- |
| 窗口结构 | 安装包 OpenAI.Codex 26.1201.5006.0 的顶层窗口为 `Chrome_WidgetWin_1`。`GetMenu` 返回空，可访问性树能识别 File、Edit、View、Help 菜单项、会话标题控件和导航栏。未发现单独的菜单或导航栏子窗口。 |
| 隐藏范围 | 在 3840 × 2160、150% 缩放的全屏窗口中，正文左边距 78、上边距 135 个物理像素。菜单、标题行和导航的采样区域在专注时只剩背景，恢复后重新显示。 |
| 对话与输入 | 原 ChatGPT 窗口、渲染子窗口和可聚焦输入框的身份及位置保持一致。一次接近底部的普通切换中，31 个可见文字元素的纵向位移全部为 0 像素。没有读后端模型标识或发测试消息。持续生成的回复仍可能引起滚动。 |
| 热键及故障恢复 | 切换热键、紧急热键、Restore.cmd 和 Quit.cmd 已在本机验证。测试还在裁剪进行到一半时结束工具自身的进程，独立恢复进程还原了窗口区域和原始放置状态。 |
| 尺寸限制 | 实测 F11 窗口拒绝了超出当前屏幕的尺寸。默认模式保留页面边距，没有在这个状态下获得更大的正文区域。 |

**What was tested.** On a single 4K monitor at 150%, the default mode hid all three chrome areas and kept the existing chat and composer in place. The normal toggle, emergency shortcut and independent recovery were exercised on the real desktop. A moving conversation can still scroll when ChatGPT updates it. The test did not send a message or inspect the backend model.

**What remains unverified.** Mixed-DPI hot-plug on two physical displays, other ChatGPT app versions, live typing through a Chinese IME candidate window and edge-to-edge fill in a normal ChatGPT window. The geometry suite covers 96, 120, 144, 168 and 192 DPI, negative desktop coordinates, adjacent monitors and native window-region round trips.

For a local build, run `source/Build.ps1` and `tests/Run-GeometryTests.ps1`. The optional `tests/Run-LiveTests.ps1` temporarily changes the foreground ChatGPT window and writes local diagnostic output, including selected screen-edge images. Use the calibrated 4K/150% fullscreen layout, exit the resident Zen helper first, and review the output before sharing any of it.
