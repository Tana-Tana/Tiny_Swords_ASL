# Creates ASLServer~/.venv with the server's requirements. Unity (PythonScript mode) uses this venv
# automatically when it exists, so the global Python needs no packages.
#   powershell -ExecutionPolicy Bypass -File ASLServer~/setup_venv.ps1
$ErrorActionPreference = "Stop"
Set-Location $PSScriptRoot

# mediapipe 0.10.14 supports Python 3.9-3.12 (not 3.13+)
$base = $null
foreach ($v in "3.12", "3.11", "3.10") {
    $exe = & py "-$v" -c "import sys; print(sys.executable)" 2>$null
    if ($LASTEXITCODE -eq 0 -and $exe) { $base = $exe.Trim(); break }
}
if (-not $base) { throw "Python 3.10-3.12 not found. Install Python 3.11 from python.org (with the py launcher)." }
Write-Host "Base Python: $base"

if (-not (Test-Path .venv\Scripts\python.exe)) { & $base -m venv .venv }
& .venv\Scripts\python.exe -m pip install --upgrade pip
& .venv\Scripts\python.exe -m pip install -r requirements-dev.txt
& .venv\Scripts\python.exe -c "import mediapipe, onnxruntime, websockets; print('OK mediapipe', mediapipe.__version__, 'onnxruntime', onnxruntime.__version__)"
