$ErrorActionPreference = "Stop"

$root = Split-Path -Parent $MyInvocation.MyCommand.Path
$fx = "C:\Windows\Microsoft.NET\Framework64\v4.0.30319"
$csc = Join-Path $fx "csc.exe"

Add-Type -AssemblyName System.Drawing

# Generate multi-resolution app.ico from GDI+ speaker/headphones artwork
$icoPath = Join-Path $root "app.ico"
$sizes = @(16, 32, 48, 256)
$pngList = New-Object System.Collections.Generic.List[byte[]]

foreach ($sz in $sizes) {
    $bmp = New-Object System.Drawing.Bitmap($sz, $sz, [System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
    $g = [System.Drawing.Graphics]::FromImage($bmp)
    $g.SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::AntiAlias
    $g.Clear([System.Drawing.Color]::Transparent)

    $bgBrush = New-Object System.Drawing.SolidBrush([System.Drawing.Color]::FromArgb(255, 24, 34, 48))
    $pad = [float]($sz * 0.06)
    $rect = New-Object System.Drawing.RectangleF($pad, $pad, ($sz - 2 * $pad), ($sz - 2 * $pad))
    $rad = [float]($sz * 0.22)
    $gp = New-Object System.Drawing.Drawing2D.GraphicsPath
    $d = $rad * 2
    $gp.AddArc($rect.X, $rect.Y, $d, $d, 180, 90)
    $gp.AddArc($rect.Right - $d, $rect.Y, $d, $d, 270, 90)
    $gp.AddArc($rect.Right - $d, $rect.Bottom - $d, $d, $d, 0, 90)
    $gp.AddArc($rect.X, $rect.Bottom - $d, $d, $d, 90, 90)
    $gp.CloseFigure()
    $g.FillPath($bgBrush, $gp)

    $penW = [Math]::Max(1.4, $sz * 0.085)
    $arcPen = New-Object System.Drawing.Pen([System.Drawing.Color]::FromArgb(255, 96, 205, 255), $penW)
    $arcPen.StartCap = [System.Drawing.Drawing2D.LineCap]::Round
    $arcPen.EndCap = [System.Drawing.Drawing2D.LineCap]::Round
    $g.DrawArc($arcPen, [float]($sz * 0.22), [float]($sz * 0.20), [float]($sz * 0.56), [float]($sz * 0.56), 185, 170)

    $cupBrush = New-Object System.Drawing.SolidBrush([System.Drawing.Color]::White)
    $g.FillRectangle($cupBrush, [float]($sz * 0.17), [float]($sz * 0.48), [float]($sz * 0.16), [float]($sz * 0.28))
    $g.FillRectangle($cupBrush, [float]($sz * 0.67), [float]($sz * 0.48), [float]($sz * 0.16), [float]($sz * 0.28))

    $g.Dispose()
    $bgBrush.Dispose(); $gp.Dispose(); $arcPen.Dispose(); $cupBrush.Dispose()

    $ms = New-Object System.IO.MemoryStream
    $bmp.Save($ms, [System.Drawing.Imaging.ImageFormat]::Png)
    $pngList.Add($ms.ToArray())
    $ms.Dispose()
    $bmp.Dispose()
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
    "/out:$outExe", "/win32manifest:$manifest", "/win32icon:$icoPath"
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
    "/reference:$fx\System.dll",
    "/reference:$fx\System.Drawing.dll",
    "/reference:$fx\System.Windows.Forms.dll",
    $uninstSrc
)
& $csc @uninstArgs
if ($LASTEXITCODE -ne 0) { throw "Uninstall compilation failed ($LASTEXITCODE)" }

# 3. Build AudioSwitcherSetup.exe (bundles AudioSwitcher.exe + Uninstall.exe + app.ico)
$setupExe = Join-Path $root "AudioSwitcherSetup.exe"
$setupSrc = Join-Path $root "installer\SetupMain.cs"
$setupArgs = @(
    "/nologo", "/target:winexe", "/platform:x64", "/optimize+",
    "/out:$setupExe", "/win32manifest:$manifest", "/win32icon:$icoPath",
    "/resource:$outExe,AudioSwitcher.exe",
    "/resource:$uninstExe,Uninstall.exe",
    "/resource:$icoPath,app.ico",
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
