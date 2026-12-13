@echo off
setlocal
cd /d "%~dp0"

echo ============================================
echo   MemoryOptimizer - Build Script
echo ============================================
echo.

set "CSC64=C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
set "CSC32=C:\Windows\Microsoft.NET\Framework\v4.0.30319\csc.exe"
set "FW64=C:\Windows\Microsoft.NET\Framework64\v4.0.30319"
set "FW32=C:\Windows\Microsoft.NET\Framework\v4.0.30319"

if exist "%CSC64%" goto use64
if exist "%CSC32%" goto use32
goto notfound

:use64
set "CSC=%CSC64%"
set "FW=%FW64%"
goto build

:use32
set "CSC=%CSC32%"
set "FW=%FW32%"
goto build

:notfound
echo [ERROR] C# compiler csc.exe not found.
echo         Please install .NET Framework 4.x:
echo         https://dotnet.microsoft.com/download/dotnet-framework
echo.
pause
exit /b 1

:build
echo [1/3] Compiler: %CSC%
echo [2/3] Normalizing source encoding to UTF-8 BOM...
powershell -NoProfile -ExecutionPolicy Bypass -Command "$p = 'src\MemoryOptimizer.cs'; if (-not (Test-Path $p)) { exit 2 }; $c = [IO.File]::ReadAllText((Resolve-Path $p).Path, [Text.Encoding]::UTF8); [IO.File]::WriteAllText((Resolve-Path $p).Path, $c, (New-Object Text.UTF8Encoding($true)))"
if errorlevel 1 (
  echo [ERROR] src\MemoryOptimizer.cs not found.
  pause
  exit /b 1
)

if not exist "dist" mkdir "dist"

"%CSC%" /target:winexe /out:"dist\MemoryOptimizer.exe" /optimize+ /platform:anycpu /nologo ^
 /reference:"%FW%\System.dll" ^
 /reference:"%FW%\System.Core.dll" ^
 /reference:"%FW%\System.Windows.Forms.dll" ^
 /reference:"%FW%\System.Drawing.dll" ^
 "src\MemoryOptimizer.cs"

if errorlevel 1 (
  echo.
  echo [FAILED] Compilation failed. See errors above.
  pause
  exit /b 1
)

echo [3/3] Done.
echo.
echo [OK] Output: dist\MemoryOptimizer.exe
echo.
pause