param(
    [Parameter(Mandatory = $true)]
    [string] $OutputPath,
    [switch] $Tests
)

$ErrorActionPreference = 'Stop'
$framework = Join-Path $env:WINDIR 'Microsoft.NET\Framework\v4.0.30319'
$compiler = Join-Path $framework 'csc.exe'
if (-not (Test-Path -LiteralPath $compiler)) { throw 'Windows C# compiler not found.' }

# Both entry points compile the same pet code and embedded images.
$options = @(
    '/nologo', '/platform:x86', '/codepage:65001', "/out:$OutputPath"
    '/resource:assets\food\food.png,Food'
    '/resource:assets\motion\idle-sheet.png,Idle'
    "/r:$framework\WPF\PresentationFramework.dll"
    "/r:$framework\WPF\PresentationCore.dll"
    "/r:$framework\WPF\WindowsBase.dll"
    "/r:$framework\System.Xaml.dll"
    "/r:$framework\Accessibility.dll"
    "/r:$framework\System.Windows.Forms.dll"
    "/r:$framework\System.Drawing.dll"
    "/r:$framework\System.dll"
    '/r:System.Xml.dll'
)
# The .NET Framework compiler expects the target before its first source file.
if ($Tests) {
    $options += '/target:exe', '/main:XiaoJiMaoDesktopPet.Tests'
} else {
    $options += '/target:winexe', '/optimize+'
}
$options += '/recurse:src\*.cs'
if ($Tests) { $options += '/recurse:tests\*.cs' }

Push-Location -LiteralPath (Split-Path -Parent $PSScriptRoot)
try {
    # Keep the source art in one place. Both the game and the tests use the same cards.
    foreach ($index in 1..8) {
        $card = @(Get-ChildItem -LiteralPath 'art\expedition\postcards' -Filter ("{0:D2}-*.png" -f $index))
        if ($card.Count -ne 1) { throw "Expected one postcard for slot $index." }
        $options += "/resource:$($card[0].FullName),Postcard$index"
    }
    & $compiler @options
    if ($LASTEXITCODE -ne 0) { throw "Compilation failed: $LASTEXITCODE" }
} finally {
    Pop-Location
}
