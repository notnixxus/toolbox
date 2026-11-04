# Baut ToolBox.exe mit dem in Windows enthaltenen C#-Compiler (.NET Framework 4.x)
$ErrorActionPreference = 'Stop'
$src = Split-Path -Parent $MyInvocation.MyCommand.Path
$out = Join-Path (Split-Path $src -Parent) 'ToolBox.exe'
$csc = "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe"

# ---- Icon erzeugen (rotes T auf Schwarz) ----
Add-Type -AssemblyName System.Drawing
$bmp = New-Object System.Drawing.Bitmap 256, 256
$g = [System.Drawing.Graphics]::FromImage($bmp)
$g.SmoothingMode = 'AntiAlias'
$g.TextRenderingHint = 'AntiAliasGridFit'
$red = [System.Drawing.Color]::FromArgb(220, 20, 40)
$g.Clear([System.Drawing.Color]::FromArgb(14, 14, 14))
$g.DrawRectangle((New-Object System.Drawing.Pen($red, 16)), 8, 8, 240, 240)
$font = New-Object System.Drawing.Font('Segoe UI', 170, [System.Drawing.FontStyle]::Bold, [System.Drawing.GraphicsUnit]::Pixel)
$sf = New-Object System.Drawing.StringFormat
$sf.Alignment = 'Center'; $sf.LineAlignment = 'Center'
$g.DrawString('T', $font, (New-Object System.Drawing.SolidBrush($red)), (New-Object System.Drawing.RectangleF(0, 6, 256, 256)), $sf)
$g.Dispose()
$ms = New-Object System.IO.MemoryStream
$bmp.Save($ms, [System.Drawing.Imaging.ImageFormat]::Png)
$png = $ms.ToArray()
$ico = New-Object System.IO.MemoryStream
$w = New-Object System.IO.BinaryWriter($ico)
$w.Write([UInt16]0); $w.Write([UInt16]1); $w.Write([UInt16]1)
$w.Write([byte]0); $w.Write([byte]0); $w.Write([byte]0); $w.Write([byte]0)
$w.Write([UInt16]1); $w.Write([UInt16]32); $w.Write([UInt32]$png.Length); $w.Write([UInt32]22)
$w.Write($png); $w.Flush()
[System.IO.File]::WriteAllBytes((Join-Path $src 'app.ico'), $ico.ToArray())

# ---- Kompilieren ----
& $csc /nologo /target:winexe /optimize+ /codepage:65001 `
    "/win32icon:$src\app.ico" "/win32manifest:$src\app.manifest" `
    /r:System.Windows.Forms.dll /r:System.Drawing.dll /r:System.Security.dll `
    "/out:$out" "$src\ToolBox.cs"
if ($LASTEXITCODE -ne 0) { throw "Kompilieren fehlgeschlagen" }
Write-Host "Fertig: $out" -ForegroundColor Green
