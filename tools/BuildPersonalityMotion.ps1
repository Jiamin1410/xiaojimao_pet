param([switch]$WakeOnly)
$ErrorActionPreference='Stop'
Push-Location (Split-Path -Parent $PSScriptRoot)
$tool = Join-Path (Get-Location).Path ("BuildPersonalityMotion-" + [Guid]::NewGuid().ToString('N') + '.exe')
try {
    $net="$env:WINDIR\Microsoft.NET\Framework\v4.0.30319"
    $entry = if ($WakeOnly) { 'WakeStretch' } else { 'PersonalityMotion' }
    & "$net\csc.exe" /nologo /r:System.Xaml.dll /r:System.Drawing.dll /r:System.Xml.Linq.dll `
        "/r:$net\WPF\PresentationCore.dll" "/r:$net\WPF\WindowsBase.dll" `
        "/main:$entry" "/out:$tool" tools\PersonalityKeys.cs tools\PersonalityMotion.cs tools\WakeStretch.cs
    if ($LASTEXITCODE -ne 0) { throw 'Compile failed' }
    & $tool
    if ($LASTEXITCODE -ne 0) { throw 'Motion export failed' }
}
finally {
    if (Test-Path -LiteralPath $tool) { Remove-Item -LiteralPath $tool }
    Pop-Location
}
