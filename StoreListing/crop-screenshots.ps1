# Crops tall phone screenshots to the 1:2 shape Google Play accepts (long side at most 2x the short side).
# Put raw phone screenshots (PNG/JPG) in StoreListing\screenshots\raw, then run:
#   powershell -ExecutionPolicy Bypass -File StoreListing\crop-screenshots.ps1
# Output: StoreListing\screenshots\play_01.png, play_02.png, ...
Add-Type -AssemblyName System.Drawing
$raw = Join-Path $PSScriptRoot 'screenshots\raw'
$out = Join-Path $PSScriptRoot 'screenshots'
New-Item -ItemType Directory -Force $raw | Out-Null
$i = 0
Get-ChildItem $raw -File | Where-Object { $_.Extension -match '\.(png|jpe?g)$' } | Sort-Object Name | ForEach-Object {
  $src = [System.Drawing.Image]::FromFile($_.FullName)
  $w = $src.Width; $h = $src.Height
  # at most 1:2 portrait, cropped from the centre (trims status bar / nav bar evenly)
  $th = [Math]::Min($h, 2 * $w)
  $tw = [Math]::Min($w, 2 * $h)
  $x = [int](($w - $tw) / 2); $y = [int](($h - $th) / 2)
  $dst = New-Object System.Drawing.Bitmap($tw, $th)
  $g = [System.Drawing.Graphics]::FromImage($dst)
  $g.DrawImage($src, (New-Object System.Drawing.Rectangle(0, 0, $tw, $th)), (New-Object System.Drawing.Rectangle($x, $y, $tw, $th)), [System.Drawing.GraphicsUnit]::Pixel)
  $i++
  $file = Join-Path $out ('play_{0:00}.png' -f $i)
  $dst.Save($file, [System.Drawing.Imaging.ImageFormat]::Png)
  $g.Dispose(); $dst.Dispose(); $src.Dispose()
  "$($_.Name) ${w}x$h -> $(Split-Path $file -Leaf) ${tw}x$th"
}
if ($i -eq 0) { "No screenshots found in $raw" }
