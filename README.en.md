# ChatGPT Zen for Windows

[中文](README.md) · [Download for Windows x64](https://github.com/JoJoJoinme/chatgpt-zen-windows/releases/latest) · [MIT license](LICENSE)

Press **Ctrl + Alt + Z** in an open ChatGPT desktop conversation to hide the top menu, conversation header, and left navigation rail. Continue reading or typing in the same window. Press the shortcut again to restore it.

![Illustration showing the same text and composer before and after the menus are hidden](docs/before-after.svg)

## Getting started

1. Download the `windows-x64` ZIP from [Releases](https://github.com/JoJoJoinme/chatgpt-zen-windows/releases/latest), extract it, and run **ChatGPTZen.exe**. It runs as your normal Windows user. The executable is unsigned. Source builds are supported.
2. Return to the ChatGPT main window you want to use. For the largest reading area, you can first enter the application's own fullscreen mode with **F11**.
3. Press **Ctrl + Alt + Z** to toggle Zen. **Ctrl + Alt + Esc** performs an emergency restore. Switching to another application also exits Zen.

Run **Restore.cmd** if you need to restore the window without a hotkey. **Quit.cmd** restores the window and exits both helper processes. There is no automatic startup entry. The tray menu and most runtime messages are in Chinese.

## How it behaves

The default `mode=keep` gets the chat viewport bounds from Windows UI Automation and covers the margins with a color sampled from the page edge. The conversation and composer receive input directly. Their layout stays in place. Hiding the bars leaves a blank margin of the same size. ChatGPT can still update or scroll a streaming conversation.

Tested with the packaged Windows x64 desktop app `OpenAI.Codex 26.1201.5006.0`, one 4K monitor, and 150% scaling. If the layout cannot be identified, the tool leaves the window alone. You can configure manual insets in [settings.ini](settings.ini) in 96-DPI logical pixels. Settings are read on entry.

Experimental `mode=fill` tries to enlarge the window and may reflow text. The tested ChatGPT build clamps fullscreen window dimensions. The tool keeps the original layout in this case. Negative display coordinates and multiple scale factors are covered by geometry tests. A physical mixed-DPI, two-monitor setup has not been validated. See the [verification notes](docs/verification.md).

## Privacy and recovery

The utility works offline. It does not patch or inject into ChatGPT, read credentials, chat databases, clipboard data or composer values, or send messages. The normal color sampler reads a few edge pixels. Recovery information and diagnostic logs remain under `%LOCALAPPDATA%\ChatGPTZen`. An independent process checks the original window's identity before restoring it if the main process stops.

## Build and test

On x64 Windows with the .NET Framework 4.x desktop components and x64 framework compiler installed, run the following in PowerShell. No NuGet restore is required.

```powershell
.\source\Build.ps1
.\tests\Run-GeometryTests.ps1
```

The build writes `ChatGPTZen.exe` to the repository root. The geometry suite only operates on a test window. The optional [live acceptance suite](tests/Run-LiveTests.ps1) toggles a real ChatGPT window, simulates the utility's two hotkeys, and checks recovery after stopping its own helper. It saves selected screen edges locally and is calibrated to the tested 4K/150% layout. It does not run in CI.

This is an independent community utility. It is unaffiliated with OpenAI. ChatGPT is a product of OpenAI.
