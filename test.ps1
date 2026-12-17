$ErrorActionPreference='Stop'
$testOutput = Join-Path $PSScriptRoot ("XiaoJiMao.tests-" + [Guid]::NewGuid().ToString('N') + '.exe')
Push-Location -LiteralPath $PSScriptRoot
try {
    & (Join-Path $PSScriptRoot 'tools\compile.ps1') -OutputPath $testOutput -Tests
    & $testOutput
    if ($LASTEXITCODE -ne 0) { throw '验证失败' }
} finally {
    Pop-Location
    if (Test-Path -LiteralPath $testOutput) { Remove-Item -LiteralPath $testOutput }
}
