# 内存优化助手 · MemoryOptimizer

[![Build](https://github.com/joker-CMK/MemoryOptimizer/actions/workflows/build.yml/badge.svg)](https://github.com/joker-CMK/MemoryOptimizer/actions/workflows/build.yml)
[![License: MIT](https://img.shields.io/badge/License-MIT-yellow.svg)](LICENSE)
[![.NET Framework](https://img.shields.io/badge/.NET%20Framework-4.x-512BD4)](https://dotnet.microsoft.com/download/dotnet-framework)
[![Windows](https://img.shields.io/badge/Windows-7%20SP1%2B-0078D6)](https://github.com/joker-CMK/MemoryOptimizer/releases)

> 一个 **27 KB** 单文件、免安装、不联网的 Windows 内存清理小工具。
> 列出当前不属于系统的程序，**你自己勾选要关的**，实时显示能释放多少内存。

**📖 [English Documentation](README_EN.md)**

[功能特性](#功能特性) · [界面说明](#界面说明) · [安全设计](#安全设计) · [系统要求](#系统要求) · [使用方法](#使用方法) · [从源码编译](#从源码编译) · [常见问题](#常见问题)

---

## 这个工具解决什么问题

Windows 内存不够时，系统会把数据往硬盘上的页面文件（pagefile）里搬。你的机器越用越久，后台堆着微信、QQ、浏览器、各种常驻服务，物理内存被占满，**一开工程软件就卡**。

市面上的「内存优化大师」大多靠调用 `EmptyWorkingSet` 把内存强行换出——数据其实还在，只是被赶去硬盘，下次访问又要读回来，**越优化越慢**。这类软件基本是心理安慰。

**这个工具不玩那套。** 它只做一件老实事：把当前跑着的程序列出来，按内存占用排序，告诉你是谁在吃内存，让你**自己决定关掉哪个**。

想清楚这一点再下载：它不是魔法，是把手动关进程这件事做得更直观。

---

## 功能特性

| 特性 | 说明 |
|---|---|
| **单文件** | 一个 27 KB 的 `.exe`，拷到哪都能跑，不写注册表、不留残余 |
| **不联网** | 纯本地运行，没有任何网络请求，不上传任何数据 |
| **实时内存面板** | 顶部显示物理内存总量 / 已用 / 百分比 / 可用，并给状态判断 |
| **按内存排序** | 谁吃得多谁排前面，一眼看清 |
| **同名进程合并** | QQ 开 4 个实例？合并成一行显示总占用，勾一次全关 |
| **智能分类** | 自动识别 微信 / QQ / 钉钉 / 浏览器 / CAD 工程 / 办公 / 本地 AI / 开发工具 / 游戏平台 |
| **风险提示** | 每行带说明，比如「⚠ 工程软件！关闭会丢失未保存的模型或刀路」 |
| **预计释放量** | 勾选时实时汇总「已选 N 项 · 预计释放 XXXX MB」 |
| **只显示非系统进程** | 系统进程根本不会出现在列表里（见下节） |
| **优先优雅关闭** | 先发关闭消息让程序自己存盘退出，2.5 秒不响应才强制结束 |
| **失败有原因** | 权限不足会明确提示，不会静默失败 |
| **高 DPI 友好** | 自动适配缩放，不会糊成一片 |

---

## 界面说明

![界面截图](docs/screenshot.png)

- 灰色带 🔒 的行是受保护的系统进程，**勾不上**
- 双击任意一行可以快速勾选 / 取消
- 底部按钮区可切换「显示系统进程」「隐藏小于 20 MB 的进程」减少干扰

---

## 安全设计

杀进程有风险，所以这个工具在安全上做得比较保守：

### 1. 只列当前会话的进程

Windows 的系统进程（`svchost`、`csrss`、`lsass`、`winlogon` 等 198 个）全部运行在 **Session 0**，而用户程序在 Session 1。程序只枚举当前进程所在的会话：

```csharp
if (p.SessionId != mySession) continue;   // Session 0 系统进程直接看不到
```

这是最硬的一道墙——**系统进程压根不会出现在列表里**。

### 2. 双重保护名单

即使打开「显示系统进程」，以下两类也会被锁定为不可选：

- **进程名黑名单**：`explorer`、`dwm`、`MsMpEng`（Defender）、各类杀毒软件、驱动服务、企业管控软件等 80+ 项
- **路径白保护**：凡是从 `C:\Windows\`、`System32`、`SysWOW64`、`WinSxS` 启动的进程，一律视为系统组件

```csharp
bool prot = Protected.Contains(name) || IsWindowsPath(p);
```

### 3. 二次确认

点「结束选中进程」不会立刻执行，而是弹窗列出：

- 要关哪些程序、各占多少内存
- 总共能释放多少
- 红色警告「程序里未保存的工作会丢失」

**默认按钮在「否」**，必须手动点「是」。

### 4. 优先优雅关闭

```csharp
if (p.MainWindowHandle != IntPtr.Zero) {
    p.CloseMainWindow();                        // 先礼
    if (p.WaitForExit(2500)) return;           // 给它 2.5 秒存盘
}
p.Kill();                                       // 后兵
```

对有窗口的程序，先发标准关闭消息，让它有机会保存文件和正常退出，避免直接砍掉导致数据损坏。

### 5. 绝不结束自己

程序会排除自身 PID，不会自杀。

---

## 系统要求

| 项目 | 要求 |
|---|---|
| 操作系统 | Windows 7 SP1 / 8 / 10 / 11（32 位、64 位均可） |
| 运行库 | **.NET Framework 4.x** |
| 权限 | 普通用户即可（管理员可选） |

> **Windows 10 / 11 自带 .NET Framework 4.8，开箱即用。**
> Windows 7 / 8 可能需要手动安装 [.NET Framework 4.8](https://dotnet.microsoft.com/download/dotnet-framework)。

程序编译为 `AnyCPU`，在 32 位和 64 位系统上都能正常运行。

---

## 使用方法

1. 下载 `MemoryOptimizer.exe`
2. 双击运行（无安装过程）
3. 顶部查看当前内存压力
4. 在列表里**勾选你想关掉的程序**
5. 底部会显示预计释放的内存量
6. 点「结束选中进程」，在确认框里点「是」
7. 完成

### 建议关的

- `ollama`（本地大模型服务，不用时纯占内存）
- 浏览器多余实例
- 游戏启动器（Steam / Epic / WeGame）
- 微信/QQ 的多余实例 —— 但**建议在托盘右键「退出」**，而不是从这里强制结束，否则可能影响消息接收

### 绝对别关的

- **CAD / 工程软件**（`ugraf`、`SLDWORKS`、`acad`、`hypermill`、`Inventor`、`Creo`）—— 会丢失未保存的模型或刀路计算
- **Office 文档**（Word / Excel / PPT）—— 同上
- **IDE**（VS Code、Visual Studio、IDEA）—— 未保存代码会丢
- **任何带 🔒 图标的行** —— 它们是系统组件

---

## 从源码编译

只需要 Windows 自带的 .NET Framework 编译器，**不需要安装 Visual Studio 或 .NET SDK**。

### 方式一：双击 `build.bat`

```bat
build.bat
```

脚本会自动定位 `csc.exe` 并编译，产物输出到 `dist\MemoryOptimizer.exe`。

### 方式二：命令行

```powershell
$csc = "C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
$fw  = "C:\Windows\Microsoft.NET\Framework64\v4.0.30319"

& $csc /target:winexe /out:dist\MemoryOptimizer.exe /optimize+ /platform:anycpu `
    /reference:"$fw\System.dll" `
    /reference:"$fw\System.Core.dll" `
    /reference:"$fw\System.Windows.Forms.dll" `
    /reference:"$fw\System.Drawing.dll" `
    src\MemoryOptimizer.cs
```

### 注意事项

源码文件含中文字符串，**必须保存为 UTF-8 with BOM**，否则编译出的程序会出现乱码。这一点在 `build.ps1` 里会自动处理。

---

## 常见问题

### Q: 双击弹出「Windows 已保护你的电脑」怎么办？

这是 SmartScreen 对未签名 exe 的默认拦截。点 **「更多信息」→「仍要运行」**。

如果想彻底去掉提示：右键 exe → 属性 → 底部勾选 **「解除锁定」** → 确定。

（要消除这个提示需要购买代码签名证书，一年几千块，个人项目不现实。）

### Q: 杀毒软件报毒？

单文件、未签名、会调用 `TerminateProcess` 的 exe，容易触发启发式误报。程序本身：

- ❌ 不联网
- ❌ 不写注册表
- ❌ 不设开机自启
- ❌ 不驻留后台
- ✅ 全部源码在此，可自行编译验证

加白名单即可。

### Q: 为什么有些进程关不掉？

普通权限只能结束同一用户的进程。如果有进程属于其他用户或由服务派生，会提示「权限不足」。

右键 → **以管理员身份运行** 可以解决。但**不建议**在陌生机器上用管理员权限跑，权限过大容易误操作。

### Q: 关掉进程真的能释放内存吗？

能。进程退出后它占用的内存会被系统回收，这部分是真实的、立即生效的——不像 `EmptyWorkingSet` 那种假优化。

但注意：**关掉微信再开，内存还会回来**。这个工具适合临时救急（比如开大工程软件前腾地方），不适合当成常态化的「一键加速」。

### Q: 为什么和任务管理器看到的内存数字不一样？

任务管理器的「内存」列显示的是**工作集（Working Set）**，本工具用的也是同一个值。如果同名进程有多个实例，本工具会把它们**合并求和**，所以单个数字看起来更大。

### Q: 能在 U 盘里随身带吗？

可以。单个 exe，无依赖文件，绿色便携。

---

## 已知限制

- 进程分类基于进程名关键词匹配，**不可能覆盖所有软件**，未识别的会归入「其他」，但仍可正常关闭
- 保护名单是「尽力而为」，在完全陌生的机器上可能有不在名单里的驱动进程。**关闭前请自行判断**
- 无法显示进程的完整路径（普通权限下访问 `MainModule` 会抛异常）
- 没有签名，首次运行会被 SmartScreen 提示

---

## 免责声明

本工具会**强制结束进程**，可能导致未保存的工作丢失、程序状态异常。

**请务必确认你清楚要关闭的是什么程序再操作。** 作者不对因使用本工具造成的任何数据丢失或系统问题负责。

如果你只是想让电脑变快，**加内存条**永远比关进程有效。这个工具是权宜之计，不是解决方案。

---

## License

[MIT](LICENSE) © 2026

---

## 相关

如果你也遇到「内存不够 / 该不该升级」的问题，可以参考这个工具诞生的背景：

一台 16GB 的笔记本，开着 UG(NX) + SolidWorks + hyperMILL，页文件被啃掉 9GB，系统卡到没法干活。任务管理器能看进程，但不能批量关、不按内存排序、不告诉你哪个能关。于是有了这个东西。

**如果这个工具帮到你了，点个 ⭐ Star 就是最好的支持。**
