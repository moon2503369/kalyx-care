param()
$root = Split-Path -Parent $MyInvocation.MyCommand.Path
$proj = Join-Path $root "KalyxCare\KalyxCare.csproj"
$dist = Join-Path $root "dist"
$portable = Join-Path $dist "portable"
$installer = Join-Path $dist "installer"
New-Item -ItemType Directory -Force -Path $portable, $installer | Out-Null

# Convert icon if missing
$ico = Join-Path $root "assets\kalyxcare.ico"
if (-not (Test-Path $ico)) {
    python -c "from PIL import Image; Image.open('$root/assets/kalyxcare-icon.png').convert('RGBA').save('$ico', format='ICO', sizes=[(s,s) for s in [16,24,32,48,64,128,256]])"
}

Write-Host "Building portable single-file exe..."
dotnet publish $proj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -o $portable
if ($LASTEXITCODE -ne 0) { Write-Error "Portable build failed"; exit 1 }
$exe = Join-Path $portable "KalyxCare.exe"
Write-Host "Portable: $exe"

# Installer
$iscc = "C:\Program Files (x86)\Inno Setup 6\ISCC.exe"
if (-not (Test-Path $iscc)) { $iscc = "C:\Program Files\Inno Setup 6\ISCC.exe" }
$iss = Join-Path $root "installer\KalyxCare.iss"
if (Test-Path $iscc) {
    & $iscc $iss
    if ($LASTEXITCODE -ne 0) { Write-Warning "Installer build failed; portable still available." }
} else {
    Write-Warning "ISCC.exe not found. Install Inno Setup 6. Fallback: portable exe at $exe"
}