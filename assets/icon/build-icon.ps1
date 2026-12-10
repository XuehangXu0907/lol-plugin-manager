# Builds src/PluginManager/leagueforge.ico from leagueforge.svg (32 px and up) and leagueforge-small.svg (16-24 px).
# Edge (headless) renders each SVG once at 512 px on a transparent background; GDI+ scales it down to every size.
# Entries: 32-bit BGRA bitmaps with an AND mask for 16-64 px, a PNG for 256 px.
# Run by hand when the icon changes; CI does not need it.
param(
    [string]$Out = (Join-Path $PSScriptRoot '..\..\src\PluginManager\leagueforge.ico'),
    [string]$Edge = 'C:\Program Files (x86)\Microsoft\Edge\Application\msedge.exe',
    [string]$WorkDir = (Join-Path ([IO.Path]::GetTempPath()) 'leagueforge-icon')
)
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing

New-Item -ItemType Directory -Force $WorkDir | Out-Null

function Render-Svg([string]$svgPath, [string]$pngPath) {
    $svg = Get-Content -LiteralPath $svgPath -Raw -Encoding UTF8
    $html = Join-Path $WorkDir ([IO.Path]::GetFileNameWithoutExtension($svgPath) + '.html')
    $page = '<!DOCTYPE html><html><head><meta charset="utf-8"><style>html,body{margin:0;background:transparent}' +
        'svg{display:block;width:512px;height:512px}</style></head><body>' + $svg + '</body></html>'
    [IO.File]::WriteAllText($html, $page, (New-Object Text.UTF8Encoding $false))
    if (Test-Path -LiteralPath $pngPath) { Remove-Item -LiteralPath $pngPath }
    $uri = ([Uri]$html).AbsoluteUri
    $args = @('--headless=new', '--disable-gpu', '--hide-scrollbars', '--force-device-scale-factor=1',
        '--default-background-color=00000000', "--user-data-dir=$WorkDir\profile", "--screenshot=$pngPath",
        '--window-size=512,512', $uri)
    $p = Start-Process -FilePath $Edge -ArgumentList $args -PassThru -WindowStyle Hidden
    if (-not $p.WaitForExit(60000)) { $p.Kill(); throw "Edge did not finish rendering $svgPath" }
    if (-not (Test-Path -LiteralPath $pngPath)) { throw "Edge wrote no screenshot for $svgPath" }
    $bmp = [Drawing.Bitmap]::FromFile($pngPath)
    try {
        if ($bmp.GetPixel(0, 0).A -ne 0) { throw "The render of $svgPath is not transparent at the corner" }
    } finally { $bmp.Dispose() }
}

function Scale([Drawing.Bitmap]$source, [int]$size) {
    $bmp = New-Object Drawing.Bitmap $size, $size, ([Drawing.Imaging.PixelFormat]::Format32bppArgb)
    $g = [Drawing.Graphics]::FromImage($bmp)
    try {
        $g.CompositingMode = [Drawing.Drawing2D.CompositingMode]::SourceCopy
        $g.CompositingQuality = [Drawing.Drawing2D.CompositingQuality]::HighQuality
        $g.InterpolationMode = [Drawing.Drawing2D.InterpolationMode]::HighQualityBicubic
        $g.PixelOffsetMode = [Drawing.Drawing2D.PixelOffsetMode]::HighQuality
        $attributes = New-Object Drawing.Imaging.ImageAttributes
        $attributes.SetWrapMode([Drawing.Drawing2D.WrapMode]::TileFlipXY)
        $g.DrawImage($source, (New-Object Drawing.Rectangle 0, 0, $size, $size), 0, 0, $source.Width, $source.Height,
            [Drawing.GraphicsUnit]::Pixel, $attributes)
    } finally { $g.Dispose() }
    return $bmp
}

# BITMAPINFOHEADER + bottom-up BGRA rows + AND mask (1 = transparent), as an icon entry expects.
function Dib-Bytes([Drawing.Bitmap]$bmp) {
    $n = $bmp.Width
    $ms = New-Object IO.MemoryStream
    $w = New-Object IO.BinaryWriter $ms
    $maskStride = [int]([Math]::Ceiling($n / 32.0) * 4)
    $w.Write([int]40); $w.Write([int]$n); $w.Write([int]($n * 2)); $w.Write([int16]1); $w.Write([int16]32)
    $w.Write([int]0); $w.Write([int]($n * $n * 4 + $maskStride * $n)); $w.Write([int]0); $w.Write([int]0)
    $w.Write([int]0); $w.Write([int]0)
    for ($y = $n - 1; $y -ge 0; $y--) {
        for ($x = 0; $x -lt $n; $x++) {
            $c = $bmp.GetPixel($x, $y)
            $w.Write([byte]$c.B); $w.Write([byte]$c.G); $w.Write([byte]$c.R); $w.Write([byte]$c.A)
        }
    }
    for ($y = $n - 1; $y -ge 0; $y--) {
        $row = New-Object byte[] $maskStride
        for ($x = 0; $x -lt $n; $x++) {
            if ($bmp.GetPixel($x, $y).A -eq 0) { $row[[int][Math]::Floor($x / 8)] = $row[[int][Math]::Floor($x / 8)] -bor (0x80 -shr ($x % 8)) }
        }
        $w.Write($row)
    }
    $w.Flush()
    return $ms.ToArray()
}

function Png-Bytes([Drawing.Bitmap]$bmp) {
    $ms = New-Object IO.MemoryStream
    $bmp.Save($ms, [Drawing.Imaging.ImageFormat]::Png)
    return $ms.ToArray()
}

$largePng = Join-Path $WorkDir 'large.png'
$smallPng = Join-Path $WorkDir 'small.png'
Render-Svg (Join-Path $PSScriptRoot 'leagueforge.svg') $largePng
Render-Svg (Join-Path $PSScriptRoot 'leagueforge-small.svg') $smallPng
$large = [Drawing.Bitmap]::FromFile($largePng)
$small = [Drawing.Bitmap]::FromFile($smallPng)

$entries = @()
try {
    foreach ($size in 16, 20, 24, 32, 40, 48, 64, 256) {
        $source = if ($size -le 24) { $small } else { $large }
        $bmp = Scale $source $size
        try {
            $bmp.Save((Join-Path $WorkDir "icon-$size.png"), [Drawing.Imaging.ImageFormat]::Png)
            $bytes = if ($size -eq 256) { Png-Bytes $bmp } else { Dib-Bytes $bmp }
            $entries += , @($size, $bytes)
        } finally { $bmp.Dispose() }
    }
} finally {
    $large.Dispose(); $small.Dispose()
}

$ms = New-Object IO.MemoryStream
$w = New-Object IO.BinaryWriter $ms
$w.Write([int16]0); $w.Write([int16]1); $w.Write([int16]$entries.Count)
$offset = 6 + 16 * $entries.Count
foreach ($e in $entries) {
    $size = $e[0]; $bytes = $e[1]
    $dim = if ($size -ge 256) { 0 } else { $size }
    $w.Write([byte]$dim); $w.Write([byte]$dim); $w.Write([byte]0); $w.Write([byte]0)
    $w.Write([int16]1); $w.Write([int16]32); $w.Write([int]$bytes.Length); $w.Write([int]$offset)
    $offset += $bytes.Length
}
foreach ($e in $entries) { $w.Write([byte[]]$e[1]) }
$w.Flush()
$full = [IO.Path]::GetFullPath($Out)
[IO.File]::WriteAllBytes($full, $ms.ToArray())
Write-Host "Wrote $full ($($ms.Length) bytes); previews in $WorkDir"
