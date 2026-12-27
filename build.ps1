# Builds Recycle Bin Cleaner and copies the single exe next to this script.
# Requires the .NET SDK (6 or newer) and internet access for the net48 reference assemblies on first build.
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $MyInvocation.MyCommand.Path
$proj = Join-Path $root 'src\RecycleBinCleaner\RecycleBinCleaner.csproj'
dotnet build $proj -c Release --nologo
if ($LASTEXITCODE -ne 0) { throw "Build failed (exit $LASTEXITCODE)" }
$exe = Join-Path $root 'src\RecycleBinCleaner\bin\Release\net48\RecycleBinCleaner.exe'
if (-not (Test-Path -LiteralPath $exe)) { throw "Build output not found: $exe" }
$dest = Join-Path $root 'RecycleBinCleaner.exe'
Get-Process -Name RecycleBinCleaner -ErrorAction SilentlyContinue | ForEach-Object { try { $_.Kill() } catch { } }
Start-Sleep -Milliseconds 400
Copy-Item -LiteralPath $exe -Destination $dest -Force
$kb = [math]::Round((Get-Item -LiteralPath $dest).Length / 1KB)
Write-Host "Built $dest ($kb KB)"
