# Baut ToolBox.exe mit dem in Windows enthaltenen C#-Compiler (.NET Framework 4.x)
$ErrorActionPreference = 'Stop'
$src = Split-Path -Parent $MyInvocation.MyCommand.Path
$out = Join-Path (Split-Path $src -Parent) 'ToolBox.exe'
$csc = "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe"

# Das Programm-Symbol (src\app.ico, der Werkzeugkasten aus der App) liegt fertig im Repo.
# Die Schrift für Überschriften und Knöpfe (src\fonts, SIL Open Font License) wird in die exe eingebettet.

# ---- Kompilieren ----
& $csc /nologo /target:winexe /optimize+ /codepage:65001 `
    "/win32icon:$src\app.ico" "/win32manifest:$src\app.manifest" `
    "/resource:$src\fonts\BarlowCondensed-Bold.ttf,ToolBox.Display.ttf" `
    /r:System.Windows.Forms.dll /r:System.Drawing.dll /r:System.Security.dll `
    "/out:$out" "$src\ToolBox.cs"
if ($LASTEXITCODE -ne 0) { throw "Kompilieren fehlgeschlagen" }
Write-Host "Fertig: $out" -ForegroundColor Green
