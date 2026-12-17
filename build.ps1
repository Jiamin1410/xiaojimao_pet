$ErrorActionPreference = 'Stop'
Set-Location -LiteralPath $PSScriptRoot
& (Join-Path $PSScriptRoot 'build-assets.ps1')
$compiler = Join-Path $env:WINDIR 'Microsoft.NET\Framework\v4.0.30319\csc.exe'
if (-not (Test-Path -LiteralPath $compiler)) { throw 'Windows C# compiler not found.' }
$framework = Join-Path $env:WINDIR 'Microsoft.NET\Framework\v4.0.30319'
$wpf = Join-Path $framework 'WPF'
$stagedExe = Join-Path $PSScriptRoot ("XiaoJiMao.build-" + [Guid]::NewGuid().ToString('N') + '.exe')
$program = Join-Path $PSScriptRoot 'XiaoJiMao.personality.exe'
$sources = & (Join-Path $PSScriptRoot 'PetInputs.ps1')
try {
    & $compiler /nologo /target:winexe /platform:x86 /optimize+ /codepage:65001 "/out:$stagedExe" /r:"$wpf\PresentationFramework.dll" /r:"$wpf\PresentationCore.dll" /r:"$wpf\WindowsBase.dll" /r:"$framework\System.Xaml.dll" /r:"$framework\Accessibility.dll" /r:"$framework\System.Windows.Forms.dll" /r:"$framework\System.Drawing.dll" /r:"$framework\System.dll" /r:System.Xml.dll @sources
    if ($LASTEXITCODE -ne 0) { throw "Build failed: $LASTEXITCODE" }
    try {
        Copy-Item -LiteralPath $stagedExe -Destination $program -Force
    } catch [System.IO.IOException] {
        # An open pet keeps its executable mapped. Preserve it and publish the
        # new build for the next launch without interrupting the running pet.
        $running = Get-Process -Name 'XiaoJiMao.personality' -ErrorAction SilentlyContinue |
            Where-Object { $_.Path -eq $program }
        if (-not $running) { throw }
        $folder = Join-Path $PSScriptRoot 'checkpoints'
        New-Item -ItemType Directory -Path $folder -Force | Out-Null
        $backup = Join-Path $folder ("XiaoJiMao.previous-" + [Guid]::NewGuid().ToString('N') + '.exe')
        [System.IO.File]::Replace($stagedExe, $program, $backup)
        Write-Host "Previous build saved to $backup. Restart the pet to use the new version."
    }
    Write-Host "Built $program"
} finally {
    if (Test-Path -LiteralPath $stagedExe) { Remove-Item -LiteralPath $stagedExe }
}
