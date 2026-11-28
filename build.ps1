$ErrorActionPreference = "Stop"

$root = Split-Path -Parent $MyInvocation.MyCommand.Path
$fx = "C:\Windows\Microsoft.NET\Framework64\v4.0.30319"
$csc = Join-Path $fx "csc.exe"

Add-Type -AssemblyName System.Drawing

# Generate multi-resolution app.ico from master artwork assets\app_icon.png
$iconPng = Join-Path $root "assets\app_icon.png"
$icoPath = Join-Path $root "app.ico"
if (-not (Test-Path $iconPng)) { throw "Missing master icon asset: $iconPng" }

$sizes = @(16, 24, 32, 48, 64, 128, 256)
$pngList = New-Object System.Collections.Generic.List[byte[]]
$srcImg = [System.Drawing.Image]::FromFile($iconPng)
try {
    foreach ($sz in $sizes) {
        $bmp = New-Object System.Drawing.Bitmap($sz, $sz, [System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
        $g = [System.Drawing.Graphics]::FromImage($bmp)
        $g.Clear([System.Drawing.Color]::Transparent)
        $g.InterpolationMode = [System.Drawing.Drawing2D.InterpolationMode]::HighQualityBicubic
        $g.SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::HighQuality
        $g.PixelOffsetMode = [System.Drawing.Drawing2D.PixelOffsetMode]::HighQuality
        $g.CompositingQuality = [System.Drawing.Drawing2D.CompositingQuality]::HighQuality
        if ($sz -le 24) {
            $trim = [float]($srcImg.Width * 0.045)
            $srcRect = New-Object System.Drawing.RectangleF($trim, $trim, ($srcImg.Width - 2 * $trim), ($srcImg.Height - 2 * $trim))
            $dstRect = New-Object System.Drawing.RectangleF(0, 0, $sz, $sz)
            $g.DrawImage($srcImg, $dstRect, $srcRect, [System.Drawing.GraphicsUnit]::Pixel)
        } else {
            $g.DrawImage($srcImg, 0, 0, $sz, $sz)
        }
        $g.Dispose()

        $ms = New-Object System.IO.MemoryStream
        $bmp.Save($ms, [System.Drawing.Imaging.ImageFormat]::Png)
        $pngList.Add($ms.ToArray())
        $ms.Dispose()
        $bmp.Dispose()
    }
} finally {
    $srcImg.Dispose()
}

$fs = [System.IO.File]::Create($icoPath)
$bw = New-Object System.IO.BinaryWriter($fs)
$bw.Write([uint16]0)
$bw.Write([uint16]1)
$bw.Write([uint16]$sizes.Count)

$offset = 6 + (16 * $sizes.Count)
for ($i = 0; $i -lt $sizes.Count; $i++) {
    $sz = $sizes[$i]
    $data = $pngList[$i]
    $bw.Write([byte]($(if ($sz -eq 256) { 0 } else { $sz })))
    $bw.Write([byte]($(if ($sz -eq 256) { 0 } else { $sz })))
    $bw.Write([byte]0)
    $bw.Write([byte]0)
    $bw.Write([uint16]1)
    $bw.Write([uint16]32)
    $bw.Write([uint32]$data.Length)
    $bw.Write([uint32]$offset)
    $offset += $data.Length
}
foreach ($data in $pngList) { $bw.Write($data) }
$bw.Dispose()
$fs.Dispose()

$manifest = Join-Path $root "app.manifest"
$commonRefs = @(
    "/reference:$fx\System.dll",
    "/reference:$fx\System.Drawing.dll",
    "/reference:$fx\System.Windows.Forms.dll",
    "/reference:$fx\System.Runtime.Serialization.dll",
    "/reference:$fx\System.Xml.dll"
)

# 1. Build AudioSwitcher.exe
$outExe = Join-Path $root "AudioSwitcher.exe"
$sources = Get-ChildItem (Join-Path $root "src") -Filter "*.cs" | Select-Object -ExpandProperty FullName
$appArgs = @(
    "/nologo", "/target:winexe", "/platform:x64", "/optimize+",
    "/out:$outExe", "/win32manifest:$manifest", "/win32icon:$icoPath",
    "/resource:$icoPath,app.ico",
    "/resource:$iconPng,app_icon.png"
) + $commonRefs + $sources
& $csc @appArgs
if ($LASTEXITCODE -ne 0) { throw "AudioSwitcher compilation failed ($LASTEXITCODE)" }

# 2. Build Uninstall.exe
$uninstExe = Join-Path $root "Uninstall.exe"
$uninstSrc = Join-Path $root "installer\UninstallMain.cs"
$uninstArgs = @(
    "/nologo", "/target:winexe", "/platform:x64", "/optimize+",
    "/out:$uninstExe", "/win32manifest:$manifest", "/win32icon:$icoPath",
    "/resource:$icoPath,app.ico",
    "/resource:$iconPng,app_icon.png",
    "/reference:$fx\System.dll",
    "/reference:$fx\System.Drawing.dll",
    "/reference:$fx\System.Windows.Forms.dll",
    $uninstSrc
)
& $csc @uninstArgs
if ($LASTEXITCODE -ne 0) { throw "Uninstall compilation failed ($LASTEXITCODE)" }

# 3. Build AudioSwitcherSetup.exe (bundles AudioSwitcher.exe + Uninstall.exe + app.ico + app_icon.png)
$setupExe = Join-Path $root "AudioSwitcherSetup.exe"
$setupSrc = Join-Path $root "installer\SetupMain.cs"
$setupArgs = @(
    "/nologo", "/target:winexe", "/platform:x64", "/optimize+",
    "/out:$setupExe", "/win32manifest:$manifest", "/win32icon:$icoPath",
    "/resource:$outExe,AudioSwitcher.exe",
    "/resource:$uninstExe,Uninstall.exe",
    "/resource:$icoPath,app.ico",
    "/resource:$iconPng,app_icon.png",
    "/reference:$fx\System.dll",
    "/reference:$fx\System.Drawing.dll",
    "/reference:$fx\System.Windows.Forms.dll",
    $setupSrc
)
& $csc @setupArgs
if ($LASTEXITCODE -ne 0) { throw "Setup compilation failed ($LASTEXITCODE)" }

Write-Host "Built successfully:"
Write-Host " - $outExe"
Write-Host " - $uninstExe"
Write-Host " - $setupExe"
