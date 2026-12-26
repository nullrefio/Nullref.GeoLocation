<#
.SYNOPSIS
  Runs the Nullref GeoLocation API in Docker Desktop, using the PostgreSQL already on this machine.
.EXAMPLE
  .\docker\install.ps1                 # build + start API, open Swagger
  .\docker\install.ps1 -Down           # stop the API container
  .\docker\install.ps1 -Migrate        # also apply migrations + seed data to your local DB first
  .\docker\install.ps1 -Port 8080      # different API host port
  .\docker\install.ps1 -ConnectionString "Host=host.docker.internal;Port=5432;Database=geolocation;Username=postgres;Password=secret"
#>
[CmdletBinding()]
param(
  [switch]$Down,
  [switch]$Migrate,
  [switch]$NoBrowser,
  [int]$Port = 5200,
  [string]$ConnectionString
)
# Continue (not Stop): docker/compose write warnings and progress to stderr, which PowerShell 5.1
# would otherwise turn into terminating errors. Failures are detected via $LASTEXITCODE instead.
$ErrorActionPreference = 'Continue'
$compose = Join-Path $PSScriptRoot 'docker-compose.yml'

if (-not (Get-Command docker -ErrorAction SilentlyContinue)) {
  throw "docker not found. Install Docker Desktop: https://www.docker.com/products/docker-desktop/"
}
cmd /c "docker info >nul 2>&1"
if ($LASTEXITCODE -ne 0) { throw "Docker Desktop isn't running. Start it, wait for the engine to be ready, then re-run." }

$env:API_PORT = $Port
if ($ConnectionString) { $env:GEO_DB_CONNECTION = $ConnectionString }

if ($Down) { docker compose -f $compose --profile migrate down; Write-Host "Stopped."; return }

if ($Migrate) {
  Write-Host "Applying migrations + seed data to your local database..."
  docker compose -f $compose --profile migrate run --rm --build migrate
  if ($LASTEXITCODE -ne 0) { throw "Migrations failed (is local Postgres running and reachable from Docker? see docker\README.md)." }
}

Write-Host "Building and starting GeoLocation API..."
docker compose -f $compose up -d --build api
if ($LASTEXITCODE -ne 0) {
  Write-Host "`nStartup failed. Recent logs:" -ForegroundColor Red
  docker compose -f $compose logs --tail 50 api
  exit 1
}

$url = "http://localhost:$Port/api/swagger"
Write-Host "Waiting for API at $url ..."
$ok = $false
for ($i = 0; $i -lt 30; $i++) {
  try { if ((Invoke-WebRequest "$url/index.html" -UseBasicParsing -TimeoutSec 3).StatusCode -eq 200) { $ok = $true; break } } catch {}
  Start-Sleep -Seconds 2
}
if (-not $ok) {
  docker compose -f $compose logs --tail 50 api
  throw "API didn't become ready in time."
}

Write-Host "`nGeoLocation API is running:" -ForegroundColor Green
Write-Host "  Website : http://localhost:$Port/"
Write-Host "  Swagger : $url"
Write-Host "  API     : http://localhost:$Port/api/v1/location"
Write-Host "  Database: your local Postgres (default: geolocation db, user postgres / password postgres)"
Write-Host "Stop with: .\docker\install.ps1 -Down"
if (-not $NoBrowser) { Start-Process "http://localhost:$Port/" }
