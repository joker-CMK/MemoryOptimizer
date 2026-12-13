# MemoryOptimizer

> A **27 KB** single-file, portable, offline Windows memory cleanup tool.
> It lists the programs that aren't part of Windows, **you pick what to close**, and it shows how much memory you'll free in real time.

[中文文档](README.md) · [Features](#features) · [Screenshot](#screenshot) · [Safety](#safety-design) · [Requirements](#requirements) · [Build](#build-from-source) · [FAQ](#faq)

---

## The problem it solves

When Windows runs low on memory, it moves data to the pagefile on disk. Your machine accumulates background apps — WeChat, QQ, browsers, dozens of resident services — physical memory fills up, and **the moment you open a real workload, everything stutters**.

Most "memory optimizer" utilities call `EmptyWorkingSet` to force memory out. The data is still there — it's just been pushed to disk, and it has to be read back on the next access. **That makes things slower, not faster.** Those tools are largely placebo.

**This one doesn't play that game.** It does one honest thing: enumerate the running programs, sort by memory usage, show you who's eating your RAM, and let **you** decide what to close.

Understand that before downloading: it's not magic, it's just making "close the process manually" far more comfortable.

---

## Features

| Feature | Description |
|---|---|
| **Single file** | One 27 KB `.exe`. Copy it anywhere. No registry writes, no leftovers |
| **Offline** | Runs entirely locally. Zero network requests, zero telemetry |
| **Live memory panel** | Total / used / percentage / available, plus a status verdict |
| **Sorted by RAM** | Biggest offender first |
| **Merged instances** | 4 QQ processes? Shown as one row with combined usage — close them all with one check |
| **Smart categories** | Detects messaging / browser / CAD / Office / local AI / dev tools / game launchers |
| **Risk hints** | Every row explains what you'd lose, e.g. `⚠ CAD software! Closing loses unsaved models` |
| **Free estimate** | Running total: `Selected 2 · frees ~1,240 MB` |
| **Non-system only** | System processes never appear in the list (see Safety) |
| **Graceful close** | Sends a close message so apps can save, force-kills only after 2.5s |
| **Explains failures** | Says "needs admin rights" instead of failing silently |
| **High-DPI aware** | Scales properly, no blur |

---

## Screenshot

![MemoryOptimizer UI](docs/screenshot.png)

- Rows with a 🔒 are protected system processes — **not selectable**
- Double-click any row to toggle its checkbox
- Bottom bar lets you filter with `Show system processes` / `Hide items under 20 MB`

---

## Safety design

Killing processes is risky, so this tool is deliberately conservative:

### 1. Only the current session is enumerated

Windows system processes (`svchost`, `csrss`, `lsass`, `winlogon`, and ~198 others) all live in **Session 0**, while user applications live in Session 1+. The tool only enumerates its own session:

```csharp
if (p.SessionId != mySession) continue;   // Session 0 processes never appear
```

This is the hardest wall — **system processes simply don't show up**.

### 2. Double protection list

Even with "Show system processes" enabled, two groups stay locked:

- **Name blacklist**: `explorer`, `dwm`, `MsMpEng` (Defender), antivirus products, driver services, enterprise management agents — 80+ entries
- **Path protection**: anything launched from `C:\Windows\`, `System32`, `SysWOW64`, or `WinSxS`

```csharp
bool prot = Protected.Contains(name) || IsWindowsPath(p);
```

### 3. Confirmation dialog

Clicking "Kill selected" doesn't act immediately. It shows exactly which programs will close, how much each uses, the total to be freed, and a red warning about unsaved work.

**The default button is "No."** You must click "Yes" deliberately.

### 4. Graceful first, force second

```csharp
if (p.MainWindowHandle != IntPtr.Zero) {
    p.CloseMainWindow();                 // ask nicely
    if (p.WaitForExit(2500)) return;    // give it 2.5s to save
}
p.Kill();                                // then force
```

For windowed apps, a standard close message is sent first so they can save files and exit cleanly.

### 5. Never kills itself

The tool excludes its own PID.

---

## Requirements

| Item | Requirement |
|---|---|
| OS | Windows 7 SP1 / 8 / 10 / 11 (32-bit and 64-bit) |
| Runtime | **.NET Framework 4.x** |
| Privileges | Standard user (admin optional) |

> Windows 10 / 11 ship with .NET Framework 4.8 — just run it.
> Windows 7 / 8 may need [.NET Framework 4.8](https://dotnet.microsoft.com/download/dotnet-framework) installed.

Compiled as `AnyCPU`, runs natively on both 32-bit and 64-bit systems.

---

## Usage

1. Download `MemoryOptimizer.exe`
2. Double-click (no installer)
3. Check current memory pressure at the top
4. **Tick the programs you want to close**
5. The bottom bar shows how much you'll free
6. Click "Kill selected" and confirm
7. Done

### Good candidates to close

- `ollama` (local LLM server — pure overhead when unused)
- Extra browser instances
- Game launchers (Steam / Epic / WeGame)
- Duplicate WeChat/QQ instances — though **prefer quitting from the system tray** rather than force-killing here

### Never close these

- **CAD / engineering software** (`ugraf`, `SLDWORKS`, `acad`, `hyperMILL`, `Inventor`, `Creo`) — you'll lose unsaved models or toolpath calculations
- **Office documents** (Word / Excel / PowerPoint) — same
- **IDEs** (VS Code, Visual Studio, IDEA) — unsaved code is gone
- **Anything with a 🔒 icon** — system components

---

## Build from source

Only the C# compiler bundled with the .NET Framework is needed. **No Visual Studio, no .NET SDK.**

### Option 1: run `build.bat`

```bat
build.bat
```

The script locates `csc.exe` automatically and outputs `dist\MemoryOptimizer.exe`.

### Option 2: command line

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

### Important

The source contains Chinese string literals and **must be saved as UTF-8 with BOM**, otherwise the compiled UI shows garbled text. `build.ps1` normalizes this automatically.

---

## FAQ

### Q: Windows SmartScreen says "Windows protected your PC"

That's the default for unsigned executables. Click **More info → Run anyway**.

To remove it permanently: right-click the exe → Properties → tick **Unblock** at the bottom → OK.

(Removing it properly requires a code-signing certificate, which costs thousands per year — not realistic for a personal project.)

### Q: My antivirus flags it

A single-file, unsigned exe that calls `TerminateProcess` will trigger heuristics. The program:

- ❌ does not access the network
- ❌ does not write to the registry
- ❌ does not add startup entries
- ❌ does not stay resident
- ✅ all source is right here — build it yourself and verify

Add it to your whitelist.

### Q: Some processes won't close

A standard user can only terminate processes owned by the same user. Processes belonging to other users or spawned by services will report "access denied".

Right-click → **Run as administrator** solves it. **Not recommended** on unfamiliar machines — the privileges are too broad.

### Q: Does closing processes actually free memory?

Yes. When a process exits, its memory is reclaimed immediately and genuinely — unlike the fake optimization of `EmptyWorkingSet`.

But note: **reopen WeChat and the memory comes back**. This tool is for ad-hoc relief (freeing space before launching a heavy app), not a permanent "one-click speedup".

### Q: Why don't the numbers match Task Manager?

Task Manager's "Memory" column shows the **working set**, and so does this tool. If a process name has multiple instances, this tool **sums them**, so a single number looks larger.

### Q: Can I carry it on a USB stick?

Yes. Single exe, no dependencies, fully portable.

---

## Known limitations

- Categorization is keyword-based on the process name — it can't cover every application. Unknown ones fall into "Other" but remain closable
- The protection list is best-effort. On a completely unfamiliar machine there may be driver processes not on it. **Use judgement before closing**
- Full process paths aren't shown (accessing `MainModule` without admin rights throws)
- Unsigned, so SmartScreen prompts on first run

---

## Disclaimer

This tool **force-terminates processes** and can cause loss of unsaved work or abnormal program state.

**Make sure you understand what you're closing before you act.** The author accepts no responsibility for data loss or system issues arising from use of this tool.

If all you want is a faster computer, **adding RAM** will always beat closing processes. This tool is a stopgap, not a solution.

---

## License

[MIT](LICENSE) © 2026

---

## Background

This tool came out of a real problem: a 16 GB laptop running UG (NX) + SolidWorks + hyperMILL simultaneously, with 9 GB of pagefile in use, stuttering too badly to work. Task Manager shows processes but can't batch-kill, doesn't sort by memory, and won't tell you which ones are safe to close.

**If this tool helps you, a ⭐ Star is the best support.**
