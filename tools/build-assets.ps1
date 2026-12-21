$ErrorActionPreference='Stop'
$projectRoot = Split-Path -Parent $PSScriptRoot
$source = Join-Path $projectRoot 'art/animation'
$destination = Join-Path $projectRoot 'assets/motion'
$sheets = @('idle', 'walk', 'sleep', 'wake', 'petting', 'feed', 'fall', 'land', 'cry')
foreach ($name in $sheets) {
    $sheet = Join-Path $source "$name-sheet.png"
    if (!(Test-Path -LiteralPath $sheet -PathType Leaf)) { throw "缺少已确认的动画图集 $sheet" }
}
New-Item -ItemType Directory -Path $destination -Force | Out-Null
foreach ($name in $sheets) {
    Copy-Item -LiteralPath (Join-Path $source "$name-sheet.png") -Destination $destination -Force
}
$travel = Join-Path $projectRoot 'assets/expedition'
New-Item -ItemType Directory -Path $travel -Force | Out-Null
foreach ($name in @('standing.png','walk.png')) {
    Copy-Item -LiteralPath (Join-Path $projectRoot "art/expedition/$name") -Destination $travel -Force
}
Copy-Item -LiteralPath (Join-Path $projectRoot 'art/treasures/treasures.png') -Destination $travel -Force

# Keep the approved runtime clips in sync with the reviewed timing sheet.
$names = [ordered]@{ A02='Expect'; A03='Pout'; B02='Wave'; B03='Jump'; C01='Yawn'; C02='Peek' }
$motion = Join-Path $projectRoot 'art/personality/motion'
$manifest = Join-Path $projectRoot 'assets/approved-animations.xml'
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

$food = Join-Path $projectRoot 'assets/food'
New-Item -ItemType Directory -Path $food -Force | Out-Null
Copy-Item -LiteralPath (Join-Path $projectRoot 'art/food/food.png') -Destination $food -Force

# Export runtime postcards at the travel journal's display width (796px) to keep the package lightweight.
Add-Type -AssemblyName System.Drawing
$postcardsOut = Join-Path $projectRoot 'assets/expedition/postcards'
New-Item -ItemType Directory -Path $postcardsOut -Force | Out-Null
$jpegCodec = [System.Drawing.Imaging.ImageCodecInfo]::GetImageEncoders() | Where-Object { $_.MimeType -eq 'image/jpeg' } | Select-Object -First 1
$encoderParams = New-Object System.Drawing.Imaging.EncoderParameters(1)
$encoderParams.Param[0] = New-Object System.Drawing.Imaging.EncoderParameter([System.Drawing.Imaging.Encoder]::Quality, [long]90)
try {
    foreach ($index in 1..8) {
        $cards = @(Get-ChildItem -LiteralPath (Join-Path $projectRoot 'art/expedition/postcards') -Filter ("{0:D2}-*.png" -f $index))
        if ($cards.Count -ne 1) { throw "缺少或重复的明信片原稿 #$index" }
        $srcFile = $cards[0]
        $dstFile = Join-Path $postcardsOut ("{0:D2}.jpg" -f $index)
        if ((Test-Path -LiteralPath $dstFile) -and (Get-Item -LiteralPath $dstFile).LastWriteTimeUtc -ge $srcFile.LastWriteTimeUtc) { continue }
        $srcImg = [System.Drawing.Image]::FromFile($srcFile.FullName)
        try {
            $w = 796
            $h = [int][Math]::Round($srcImg.Height * $w / [double]$srcImg.Width)
            $bmp = New-Object System.Drawing.Bitmap($w, $h, [System.Drawing.Imaging.PixelFormat]::Format24bppRgb)
            try {
                $g = [System.Drawing.Graphics]::FromImage($bmp)
                try {
                    $g.CompositingQuality = [System.Drawing.Drawing2D.CompositingQuality]::HighQuality
                    $g.InterpolationMode = [System.Drawing.Drawing2D.InterpolationMode]::HighQualityBicubic
                    $g.SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::HighQuality
                    $g.PixelOffsetMode = [System.Drawing.Drawing2D.PixelOffsetMode]::HighQuality
                    $g.DrawImage($srcImg, 0, 0, $w, $h)
                } finally { $g.Dispose() }
                $bmp.Save($dstFile, $jpegCodec, $encoderParams)
            } finally { $bmp.Dispose() }
        } finally { $srcImg.Dispose() }
    }
} finally {
    $encoderParams.Dispose()
}
