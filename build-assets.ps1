$ErrorActionPreference='Stop'
Set-Location -LiteralPath $PSScriptRoot
$source = Join-Path $PSScriptRoot 'art/animation'
$destination = Join-Path $PSScriptRoot 'assets/motion'
$sheets = @('idle', 'walk', 'sleep', 'wake', 'petting', 'feed', 'fall', 'land', 'cry')
foreach ($name in $sheets) {
    $sheet = Join-Path $source "$name-sheet.png"
    if (!(Test-Path -LiteralPath $sheet -PathType Leaf)) { throw "缺少已确认的动画图集 $sheet" }
}
New-Item -ItemType Directory -Path $destination -Force | Out-Null
foreach ($name in $sheets) {
    Copy-Item -LiteralPath (Join-Path $source "$name-sheet.png") -Destination $destination -Force
}
$travel = Join-Path $PSScriptRoot 'assets/expedition'
New-Item -ItemType Directory -Path $travel -Force | Out-Null
foreach ($name in @('standing.png','walk.png')) {
    Copy-Item -LiteralPath (Join-Path $PSScriptRoot "art/expedition/$name") -Destination $travel -Force
}
Copy-Item -LiteralPath (Join-Path $PSScriptRoot 'art/treasures/treasures.png') -Destination $travel -Force

# Keep the approved runtime clips in sync with the reviewed timing sheet.
$names = [ordered]@{ A02='Expect'; A03='Pout'; B02='Wave'; B03='Jump'; C01='Yawn'; C02='Peek' }
$motion = Join-Path $PSScriptRoot 'art/personality/motion'
$manifest = Join-Path $PSScriptRoot 'assets/approved-animations.xml'
[xml]$runtime = Get-Content -Raw -Encoding UTF8 -LiteralPath $manifest
[xml]$sourceClips = Get-Content -Raw -Encoding UTF8 -LiteralPath (Join-Path $motion 'animations.xml')
foreach ($id in $names.Keys) {
    $name = $names[$id]
    $clip = $sourceClips.SelectSingleNode("/animations/clip[@name='$id']")
    if (!$clip -or $clip.sheet -ne "$id-sheet.png") { throw "缺少动作 $id" }
    Copy-Item -LiteralPath (Join-Path $motion $clip.sheet) -Destination $destination -Force
    $node = $runtime.ImportNode($clip,$true)
    $node.name = $name
    $node.sheet = 'motion/' + $clip.sheet
    $node.priority = '20'
    $old = $runtime.SelectSingleNode("/animations/clip[@name='$name']")
    if ($old) { [void]$runtime.DocumentElement.ReplaceChild($node,$old) }
    else { [void]$runtime.DocumentElement.AppendChild($node) }
}
$runtime.Save($manifest)

$food = Join-Path $PSScriptRoot 'assets/food'
New-Item -ItemType Directory -Path $food -Force | Out-Null
Copy-Item -LiteralPath (Join-Path $PSScriptRoot 'art/food/food.png') -Destination $food -Force
