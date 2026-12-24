$ErrorActionPreference = "Stop"

$root = Split-Path -Parent $MyInvocation.MyCommand.Path
$csc = Join-Path $env:WINDIR "Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if (-not (Test-Path $csc)) {
    $csc = Join-Path $env:WINDIR "Microsoft.NET\Framework\v4.0.30319\csc.exe"
}
if (-not (Test-Path $csc)) {
    throw "Не найден csc.exe из .NET Framework 4. Он входит в состав Windows."
}

$dist = Join-Path $root "dist"
New-Item -ItemType Directory -Force -Path $dist | Out-Null

$sources = @(
    (Join-Path $root "src\Program.cs"),
    (Join-Path $root "src\MainForm.cs"),
    (Join-Path $root "src\AppConfig.cs"),
    (Join-Path $root "src\CursorMover.cs"),
    (Join-Path $root "src\NativeMethods.cs"),
    (Join-Path $root "src\ScreenGeometry.cs")
)

$exe = Join-Path $dist "CursorMove.exe"
$manifest = Join-Path $root "src\app.manifest"

& $csc /nologo /target:winexe /optimize+ /platform:anycpu /win32manifest:$manifest /out:$exe /r:System.dll /r:System.Drawing.dll /r:System.Windows.Forms.dll $sources
if ($LASTEXITCODE -ne 0) {
    throw "Сборка не удалась."
}

Copy-Item -Force (Join-Path $root "CursorMove.ini") (Join-Path $dist "CursorMove.ini")
Copy-Item -Force (Join-Path $root "README.md") (Join-Path $dist "README.md")

Write-Host "Готово: $exe"
