$ErrorActionPreference='Stop'
Set-Location -LiteralPath $PSScriptRoot
$framework=Join-Path $env:WINDIR 'Microsoft.NET\Framework\v4.0.30319'
$wpf=Join-Path $framework 'WPF'
$sources= & (Join-Path $PSScriptRoot 'PetInputs.ps1')
$sources+=@('Tests.cs','FoodTests.cs','DiningTests.cs','KitchenTests.cs','PlayTests.cs','CatchTests.cs','RunnerTests.cs')
$testOutput=Join-Path $PSScriptRoot ("XiaoJiMao.tests-"+[Guid]::NewGuid().ToString('N')+'.exe')
try {
    & "$framework\csc.exe" /nologo /target:exe /platform:x86 /codepage:65001 /main:XiaoJiMaoDesktopPet.Tests "/out:$testOutput" /r:"$wpf\PresentationFramework.dll" /r:"$wpf\PresentationCore.dll" /r:"$wpf\WindowsBase.dll" /r:"$framework\System.Xaml.dll" /r:"$framework\Accessibility.dll" /r:System.Windows.Forms.dll /r:System.Drawing.dll /r:System.Xml.dll @sources
    if($LASTEXITCODE -ne 0){throw '测试编译失败'}
    & $testOutput
    if($LASTEXITCODE -ne 0){throw '验证失败'}
} finally {
    if (Test-Path -LiteralPath $testOutput) { Remove-Item -LiteralPath $testOutput }
}
