$ErrorActionPreference = 'Stop'
& (Join-Path $PSScriptRoot 'tools\build-assets.ps1')
$stagedExe = Join-Path $PSScriptRoot ("XiaoJiMao.build-" + [Guid]::NewGuid().ToString('N') + '.exe')
$program = Join-Path $PSScriptRoot 'XiaoJiMao.personality.exe'
try {
    & (Join-Path $PSScriptRoot 'tools\compile.ps1') -OutputPath $stagedExe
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
