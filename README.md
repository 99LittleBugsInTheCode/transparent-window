# 窗口透明度（Transparent Window）

一个免安装的 Windows 小工具：把**任意顶层窗口**的整体透明度调到 **1% – 100%**，实时生效，关闭工具时自动还原。

适用系统：**Windows 10 / Windows 11**（x64 与 x86），只依赖系统自带的 .NET Framework 4.x，不需要安装 .NET SDK 或任何运行库。

![界面](docs/ui.png)

## 功能

- **1% – 100% 调节**，滑块步进 1%，并带 100% / 75% / 50% / 25% 快捷按钮。
- **自定义全局快捷键**：每条快捷键绑定一个透明度（例如 10% → Ctrl+Alt+J），可任意增删，全部全局生效，主界面收起后照用。
- **目标窗口全局快捷键**：上一个目标窗口 / 下一个目标窗口 / 点选目标窗口。
- **两种选窗口方式**：点“目标窗口”卡片从列表里选；或按点选快捷键后直接点屏幕上的任意窗口。
- **托盘右键菜单**：显示主界面、快捷键设置…、设置透明度（100% / 75% / 50% / 25% / 1%）、还原全部窗口、退出。
- **自动还原**：退出时恢复每个窗口的原始状态（原本就带透明度的窗口会恢复原透明度，而不是一律 100%）。
- **单实例**：重复启动会唤起已运行的窗口，不会出现两个工具互相抢窗口。
- 窗口置顶、高 DPI 感知、自绘深色界面。

## 快速使用

1. 双击 **run.bat**，或直接运行 **dist\TransparentWindow.exe**。
2. 选择要调节的窗口：
   - 点“目标窗口”卡片 → 在弹出的列表里双击目标窗口；或
   - 点卡片右侧的**准星**按钮（或按点选快捷键）→ 再点一下屏幕上的目标窗口（Esc 取消）。
3. 拖动滑块即可实时看到效果（最小 1%）。
4. 关闭工具窗口会自动还原所有被调整过的窗口。

> 想把本工具收起来继续用快捷键：点右上角“—”，它会缩到系统托盘，双击图标可恢复。

### 默认快捷键

| 快捷键 | 作用 |
| --- | --- |
| Ctrl + Alt + 0 | 目标窗口 → 100% |
| Ctrl + Alt + ↑ | 目标窗口 → 75% |
| Ctrl + Alt + ↓ | 目标窗口 → 50% |
| Ctrl + Alt + ← | 上一个目标窗口 |
| Ctrl + Alt + → | 下一个目标窗口 |
| Ctrl + Alt + P | 进入点选目标窗口模式（再点窗口即可选中） |

以上全部可在设置里改成任意组合键。

## 快捷键设置

点主界面右上角的**齿轮**，或托盘右键 → **快捷键设置…** 打开：

![快捷键设置](docs/settings.png)

- **透明度快捷键**：左侧填目标透明度（1–100），右侧点一下输入框再按下组合键即可录制。
  用 **＋ 添加快捷键** 增加条目，**✕** 删除条目，**恢复默认** 还原默认配置。
- **目标窗口快捷键**：上一个 / 下一个 / 点选，同样点击录制。
- **微调步进**：配合滑块方向键使用的步进值（1–50）。
- 录制时：Backspace 清除，Esc 取消；必须带至少一个修饰键（Ctrl/Alt/Shift/Win）。
- 保存时会检查**重复绑定**并给出提示；若某个组合键已被其它程序占用，会弹出托盘气泡提示对应的失败项。

设置保存在 **%APPDATA%\TransparentWindow\settings.ini**（不可写时自动回退到程序目录）。文件是纯文本，也可以手工编辑：

    [general]
    step=5
    [target]
    target_prev=3,37      ; 3 = Ctrl+Alt，37 = ←
    target_next=3,39
    target_pick=3,80      ; 80 = P
    [actions]
    action0=100,3,48,1    ; 100%, Ctrl+Alt, 0, 启用
    action1=10,3,74,1     ; 10%,  Ctrl+Alt, J, 启用

修饰键位：1=Alt、2=Ctrl、4=Shift、8=Win（可相加，如 3 = Ctrl+Alt）。按键支持十进制或 0x 前缀。

## 效果

下面是把前景窗口调到 **45%** 的效果（前景窗口能看到后面的彩色窗口）：

![透明度效果](docs/transparency.png)

## 兼容性与限制

实现方式是 Win32 的 WS_EX_LAYERED + SetLayeredWindowAttributes(LWA_ALPHA)，对绝大多数普通 Win32 窗口（浏览器、记事本、Office、资源管理器、各类客户端等）都有效。

需要注意的情况：

- **目标窗口权限更高**（例如以管理员身份运行的程序）时，普通权限的本工具无法修改它，界面会提示“权限不足”。此时右键以管理员身份运行本工具即可。
- 少数使用 UpdateLayeredWindow 做**逐像素透明**的窗口（部分现代 / UWP / WinUI 应用）无法用整体 alpha 调整，会给出错误提示。
- 只处理**顶层窗口**，不处理子窗口。
- 全局快捷键会被系统级占用者（输入法、截图工具等）抢走；若注册失败，换一个组合键即可。
- 如果工具被任务管理器强杀（非正常退出），透明度不会自动还原；重新打开工具点“还原全部”即可。
- 1% 在系统里换算成 alpha≈3/255，视觉上已接近完全透明。

## 构建

需要 Windows 自带的 .NET Framework 4.x 编译器（Win10/11 默认就有），无需 Visual Studio / .NET SDK：

    build.bat

生成 **dist\TransparentWindow.exe**（单文件，约 95 KB）。

重新生成图标（可选，需要 Python + Pillow）：

    python tools\make_icon.py

## 测试

仓库内附带四层测试，全部是真实窗口读写校验：

    build_tests.bat

| 测试 | 内容 | 用例数 |
| --- | --- | --- |
| dist\test\Probe.exe | 透明度 API：1%/37%/45%/100% alpha 回读、WS_EX_LAYERED 加/移除、原始样式还原、窗口枚举 | 25 |
| dist\test\ConfigProbe.exe | 配置模型与 settings.ini 往返读写、损坏文件容错、快捷键文本格式 | 18 |
| dist\test\CustomHotkeyE2E.exe | 自动写自定义配置并启动程序，验证自定义快捷键、上下目标窗口切换、设置窗口 | 15 |
| dist\test\TrayE2E.exe | 托盘菜单结构、5 个预设项、无目标时禁用、当前值打勾、各菜单项可点击 | 17 |

另有辅助工具：dist\test\ConfigDump.exe（打印生效配置）、dist\test\HotkeyProbe.exe（探测组合键是否被占用）、dist\test\UiE2E.exe（默认快捷键的 UI 全流程）、dist\test\UiProbe.exe（窗口命中诊断）。

运行端到端测试前请先关闭已运行的本工具（单实例互斥会让新实例退出）：

    powershell -c "Get-Process TransparentWindow -EA SilentlyContinue | Stop-Process -Force"
    dist\test\CustomHotkeyE2E.exe
    dist\test\TrayE2E.exe

当前实测环境：Windows 11（10.0.26200），四套测试全部通过（75/75）。

## 目录结构

    transparent-window/
    ├─ src/                    主程序源码（C# / WinForms，C# 5 语法）
    │  ├─ Program.cs           入口、单实例、DPI、崩溃日志
    │  ├─ MainForm.cs          主界面、目标窗口切换、快捷键分发
    │  ├─ SettingsForm.cs      快捷键设置窗口
    │  ├─ WindowPickerForm.cs  窗口列表对话框
    │  ├─ ShortcutBox.cs       快捷键录制输入框
    │  ├─ OpacitySlider.cs     自绘滑块
    │  ├─ TrayMenu.cs          托盘菜单构建（可单独测试）
    │  ├─ HotkeyManager.cs     全局快捷键注册与冲突处理
    │  ├─ HotkeyBinding.cs     快捷键数据模型与文本格式化
    │  ├─ AppConfig.cs         配置模型与默认值
    │  ├─ ConfigStore.cs       settings.ini 读写
    │  ├─ Ui.cs                主题、字体、绘制工具
    │  ├─ OpacityService.cs    透明度设置/还原、窗口枚举
    │  └─ Native.cs            Win32 P/Invoke
    ├─ test/                   各测试源码
    ├─ tools/make_icon.py      图标生成脚本
    ├─ assets/icon.ico         应用图标
    ├─ docs/                   README 截图
    ├─ build.bat               构建主程序
    ├─ build_tests.bat         构建全部测试
    ├─ run.bat                 构建并启动
    └─ dist/                   构建产物

## 原理

1. EnumWindows 枚举可见的顶层窗口，读取标题、进程名、是否已带 WS_EX_LAYERED。
2. 设置透明度时，若窗口还不是分层窗口，则用 SetWindowLongPtr(GWL_EXSTYLE) 加上 WS_EX_LAYERED，再调用 SetLayeredWindowAttributes(hwnd, 0, alpha, LWA_ALPHA)；alpha = round(pct * 255 / 100)，最小为 1。
3. 第一次修改前记录窗口的原始 EXSTYLE / 透明度 / 标志位，退出或点“还原全部”时完整恢复。
4. 快捷键用 RegisterHotKey 注册到主窗口（隐藏时同样有效），WM_HOTKEY 分发到“设置透明度 / 上下切换目标 / 点选目标”。
5. 目标窗口切换维护一个“使用顺序”列表，只在用过的窗口之间循环，避免误切到无关窗口。
6. 取窗口用全局鼠标状态 + WindowFromPoint + GetAncestor(GA_ROOT)，因此可以精确点选任意窗口。
