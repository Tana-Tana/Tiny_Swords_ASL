# Builds ASLServer~/dist/asl_server/asl_server.exe (onedir).
# The Unity build hook copies that folder into <Game>_Data/StreamingAssets/ASLServer.
$ErrorActionPreference = 'Stop'
$venvPython = Join-Path $PSScriptRoot '.venv\Scripts\python.exe'   # made by setup_venv.ps1
$python = if ($env:ASL_PYTHON) { $env:ASL_PYTHON } elseif (Test-Path $venvPython) { $venvPython } else { 'python' }
Push-Location $PSScriptRoot
try {
    & $python -m PyInstaller --noconfirm --clean asl_server.spec
    if ($LASTEXITCODE -ne 0) { throw "PyInstaller failed with exit code $LASTEXITCODE" }
    $exe = Join-Path $PSScriptRoot 'dist\asl_server\asl_server.exe'
    if (-not (Test-Path $exe)) { throw "Build output missing: $exe" }
    $sizeMb = [math]::Round(((Get-ChildItem (Split-Path $exe) -Recurse | Measure-Object Length -Sum).Sum / 1MB), 0)
    Write-Host "Built $exe ($sizeMb MB)"
} finally {
    Pop-Location
}
