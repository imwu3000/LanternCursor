# 灯影 · LanternCursor

给 Windows 鼠标挂一盏会摇晃的老式油灯。录教程时，观众也能看清你在什么位置按了哪个键。

A portable Windows cursor companion with a swinging lantern, a warm glow and click indicators for screen recordings. The control panel is in Simplified Chinese.

**[下载 v1.1.1 · Windows x64](https://github.com/imwu3000/LanternCursor/releases/latest)** · [使用说明](使用说明.md) · [高清演示](灯影演示.mp4)

![油灯跟随指针摆动，依次演示单击、双击和右键](docs/lantern.gif)

## 开始使用

解压后双击 **灯影.exe**。在控制面板的夜景上试一下鼠标，调好油灯大小、光晕半径和亮度后，点「收起」即可在托盘运行。程序适用于 Windows 10 / 11 x64，需要 .NET Framework 4.8。

### 局部放大（v1.1.1 新增）

**双击滚轮中键** 即可开启跟随鼠标的圆形放大镜，再双击退出。录教程时，指向需要讲解的细节即可。面板提供 0.5×、1×、1.5×、2× 和 2.5×，默认 2×。放大期间会暂时隐藏油灯，保留点击提示。

开启中键手势后，单击中键需等系统双击判定结束。若指针已移开，单击可能取消。需要原生中键操作时，可关闭面板里的「局部放大」。

| 操作 | 观众看到的提示 |
| --- | --- |
| 单击左键 | 金黄色 `*1` 和一圈涟漪 |
| 双击左键 | 原地换成青色 `**2` 和双圈涟漪 |
| 单击右键 | 橙红色「右」，鼠标图案的右键亮起 |

提示在点击处停留约一秒。鼠标移开后，观众仍能看见刚才点了哪里。双击判断跟随 Windows 的时间和距离设置。

- **Ctrl + Alt + L** 暂停或恢复。单击托盘里的油灯可重新打开面板。
- **只显示点击** 可在面板中关闭「摇曳油灯」，保留「点击提示」。
- **录屏** 建议捕获整个显示器并录制鼠标指针。单窗口采集可能漏掉特效图层。
- **本地设置** 保存在程序同目录的 `灯影.ini`。程序无需联网，不保存点击历史，也不会修改系统指针。

演示中的夜景用于展示效果。运行时会保留你的桌面背景和鼠标指针。

## 从源码构建

在安装了 .NET Framework 4.8 的 64 位 Windows 上，打开 PowerShell 并切换到项目根目录。若此目录的灯影正在运行，请先从托盘退出。

```powershell
.\build.ps1
```

输出文件为 `灯影.exe`。构建脚本调用系统的 C# 编译器，无需额外下载 NuGet 包。

生成静态预览时可运行以下命令。

```powershell
.\build.ps1 -TestBuild
.\build\test.exe preview
```

预览图片位于 `build` 目录。测试专用代码由 `TEST` 编译条件隔离，正式版不包含自动点击测试。
