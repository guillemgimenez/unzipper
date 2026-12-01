# Compila Unzipper y genera dist\Unzipper-Setup.exe
# Requisitos: Windows con .NET Framework 4.x (viene con Windows). No hace falta Visual Studio.
$ErrorActionPreference = 'Stop'
$root = $PSScriptRoot
$dist = Join-Path $root 'dist'
$stage = Join-Path $dist 'app'
$src = Join-Path $root 'src'

$csc = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
if (-not (Test-Path $csc)) { throw "No se encuentra csc.exe: $csc" }

$ico = Join-Path $root 'assets\unzipper.ico'
if (-not (Test-Path $ico)) { & (Join-Path $root 'tools\make-icon.ps1') }

Remove-Item $dist -Recurse -Force -ErrorAction SilentlyContinue
New-Item -ItemType Directory -Force $stage | Out-Null

function Compile($out, $sources, $extra) {
    $args = @('/nologo', '/target:winexe', '/optimize+', '/codepage:65001', "/out:$out",
        "/win32icon:$ico", "/win32manifest:$(Join-Path $src 'app.manifest')",
        '/r:System.dll', '/r:System.Core.dll', '/r:System.Drawing.dll', '/r:System.Windows.Forms.dll') + $extra + $sources
    & $csc @args
    if ($LASTEXITCODE -ne 0) { throw "Fallo al compilar $out" }
}

$shared = 'Strings.cs', 'Config.cs', 'Registrar.cs', 'Dialogs.cs' | ForEach-Object { Join-Path $src $_ }

# 1) Aplicación
$appSrc = $shared + ('Extractor.cs', 'ProgressForm.cs', 'SettingsForm.cs', 'Tray.cs', 'Program.cs' | ForEach-Object { Join-Path $src $_ })
Compile (Join-Path $stage 'Unzipper.exe') $appSrc @('/r:Microsoft.VisualBasic.dll')

# 2) 7-Zip (7z.exe + 7z.dll) y su licencia
Copy-Item (Join-Path $root 'third_party\7zip\*') $stage
Copy-Item (Join-Path $root 'LICENSE') (Join-Path $stage 'LICENSE-Unzipper.txt')

# 3) Instalador con todo dentro
$payload = Join-Path $dist 'payload.zip'
Add-Type -AssemblyName System.IO.Compression.FileSystem
[System.IO.Compression.ZipFile]::CreateFromDirectory($stage, $payload, [System.IO.Compression.CompressionLevel]::Optimal, $false)
$setupSrc = $shared + (Join-Path $src 'Setup.cs')
Compile (Join-Path $dist 'Unzipper-Setup.exe') $setupSrc @("/resource:$payload,payload.zip", '/r:System.IO.Compression.dll', '/r:System.IO.Compression.FileSystem.dll')
Remove-Item $payload

Write-Host ''
Write-Host "Listo:" -ForegroundColor Green
Write-Host "  Instalador: $(Join-Path $dist 'Unzipper-Setup.exe')"
Write-Host "  Portable:   $stage"
