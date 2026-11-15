$ErrorActionPreference = 'Stop'
Set-Location -LiteralPath $PSScriptRoot
$compiler = Join-Path $env:WINDIR 'Microsoft.NET\Framework\v4.0.30319\csc.exe'
if (-not (Test-Path -LiteralPath $compiler)) { throw '找不到 Windows 自带的 C# 编译器。' }
$framework = Join-Path $env:WINDIR 'Microsoft.NET\Framework\v4.0.30319'
$wpf = Join-Path $framework 'WPF'
& $compiler /nologo /target:winexe /platform:x86 /optimize+ /out:XiaoJiMao.exe /r:"$wpf\PresentationFramework.dll" /r:"$wpf\PresentationCore.dll" /r:"$wpf\WindowsBase.dll" /r:"$framework\System.Xaml.dll" /r:"$framework\System.Windows.Forms.dll" /r:"$framework\System.Drawing.dll" /r:"$framework\System.dll" Pet.cs SpriteLibrary.cs
if ($LASTEXITCODE -ne 0) { throw "编译失败：$LASTEXITCODE" }
Write-Host "已生成 $((Resolve-Path 'XiaoJiMao.exe').Path)"
