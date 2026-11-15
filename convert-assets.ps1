$ErrorActionPreference = 'Stop'
Set-Location -LiteralPath $PSScriptRoot
$compiler = Join-Path $env:WINDIR 'Microsoft.NET\Framework\v4.0.30319\csc.exe'
if (-not (Test-Path -LiteralPath $compiler)) { throw '找不到 Windows 自带的 C# 编译器。' }
& $compiler /nologo /target:exe /out:AssetConverter.exe /r:System.Drawing.dll AssetConverter.cs
if ($LASTEXITCODE -ne 0) { throw "动作素材编译失败：$LASTEXITCODE" }
& .\AssetConverter.exe
if ($LASTEXITCODE -ne 0) { throw "动作素材转换失败：$LASTEXITCODE" }
Write-Host '已更新 sprites 文件夹和 pixel-preview.png。'
