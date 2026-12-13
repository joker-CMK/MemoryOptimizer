# MemoryOptimizer - 构建脚本
$ErrorActionPreference = 'Stop'
$root = $PSScriptRoot
Set-Location $root

Write-Host "============================================" -ForegroundColor Cyan
Write-Host "  MemoryOptimizer - 构建" -ForegroundColor Cyan
Write-Host "============================================" -ForegroundColor Cyan
Write-Host ""

# 定位 .NET Framework 编译器（Windows 自带，无需装 SDK）
$candidates = @(
    @{ Csc = "C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe"; Fw = "C:\Windows\Microsoft.NET\Framework64\v4.0.30319" },
    @{ Csc = "C:\Windows\Microsoft.NET\Framework\v4.0.30319\csc.exe";   Fw = "C:\Windows\Microsoft.NET\Framework\v4.0.30319" }
)
$tool = $candidates | Where-Object { Test-Path $_.Csc } | Select-Object -First 1
if (-not $tool) {
    Write-Host "[错误] 找不到 C# 编译器 csc.exe" -ForegroundColor Red
    Write-Host "       请安装 .NET Framework 4.x" -ForegroundColor Yellow
    Write-Host "       https://dotnet.microsoft.com/download/dotnet-framework" -ForegroundColor Yellow
    exit 1
}
Write-Host "[1/3] 编译器: $($tool.Csc)" -ForegroundColor Green

$src = Join-Path $root "src\MemoryOptimizer.cs"
if (-not (Test-Path $src)) {
    Write-Host "[错误] 找不到源码: $src" -ForegroundColor Red
    exit 1
}

# 规范化为 UTF-8 with BOM —— 源码含中文字符串，缺 BOM 会导致编译后乱码
$content = [System.IO.File]::ReadAllText($src, [System.Text.Encoding]::UTF8)
[System.IO.File]::WriteAllText($src, $content, (New-Object System.Text.UTF8Encoding($true)))
Write-Host "[2/3] 源码编码已规范化为 UTF-8 BOM" -ForegroundColor Green

# 编译
$dist = Join-Path $root "dist"
New-Item -ItemType Directory -Path $dist -Force | Out-Null
$out = Join-Path $dist "MemoryOptimizer.exe"

$cscArgs = @(
    "/target:winexe",
    "/out:$out",
    "/optimize+",
    "/platform:anycpu",
    "/nologo",
    "/reference:$($tool.Fw)\System.dll",
    "/reference:$($tool.Fw)\System.Core.dll",
    "/reference:$($tool.Fw)\System.Windows.Forms.dll",
    "/reference:$($tool.Fw)\System.Drawing.dll",
    $src
)

$result = & $tool.Csc $cscArgs 2>&1
if ($LASTEXITCODE -ne 0) {
    Write-Host "[失败] 编译错误：" -ForegroundColor Red
    $result | ForEach-Object { Write-Host "  $_" -ForegroundColor Red }
    exit 1
}

$f = Get-Item $out
Write-Host "[3/3] 编译成功" -ForegroundColor Green
Write-Host ""
Write-Host "  输出: $out" -ForegroundColor Cyan
Write-Host "  大小: $([math]::Round($f.Length/1KB,1)) KB" -ForegroundColor Cyan
Write-Host ""