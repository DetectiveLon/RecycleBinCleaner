# Builds BinScope and copies the single exe next to this script.
# Requires the .NET SDK (6 or newer) and internet access for the net48 reference assemblies on first build.
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $MyInvocation.MyCommand.Path
$proj = Join-Path $root 'src\BinScope\BinScope.csproj'
dotnet build $proj -c Release --nologo
if ($LASTEXITCODE -ne 0) { throw "Build failed (exit $LASTEXITCODE)" }
$exe = Join-Path $root 'src\BinScope\bin\Release\net48\BinScope.exe'
if (-not (Test-Path -LiteralPath $exe)) { throw "Build output not found: $exe" }
$dest = Join-Path $root 'BinScope.exe'
Get-Process -Name BinScope -ErrorAction SilentlyContinue | ForEach-Object { $_.Kill(); Start-Sleep -Milliseconds 400 }
Copy-Item -LiteralPath $exe -Destination $dest -Force
$kb = [math]::Round((Get-Item -LiteralPath $dest).Length / 1KB)
Write-Host "Built $dest ($kb KB)"
