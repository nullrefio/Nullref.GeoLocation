@echo off
setlocal enabledelayedexpansion

REM =====================================================================
REM  Deploy Nullref.GeoLocation's ApiGateway and website to a Linux server
REM  running Docker (see deploy\README.md for the one-time setup).
REM  Put your server settings in deploy.local.bat (copy
REM  deploy.local.bat.example), then double-click this file (or run it from
REM  a terminal) any time you want to push a new deploy.
REM =====================================================================
set REMOTE_DIR=geolocation
if exist "%~dp0deploy.local.bat" call "%~dp0deploy.local.bat"
if not defined LIGHTSAIL_HOST goto :noconfig
if not defined SSH_KEY goto :noconfig
REM =====================================================================

set ROOT=%~dp0
set OUT=%ROOT%deploy-out
set LOGFILE=%ROOT%deploy-run.log
set STATUSFILE=%ROOT%.deploy-exit.tmp

REM =====================================================================
REM  Auto-logging relaunch.
REM  This script runs itself a second time (marked with __RUN__ so it
REM  doesn't loop forever) and pipes its combined stdout+stderr through
REM  PowerShell's Tee-Object, which writes every line to BOTH the console
REM  (so you still watch it live) AND deploy-run.log (so there is always a
REM  real, current log on disk - no more relying on remembering to redirect
REM  output by hand, which is what wasn't actually happening before).
REM
REM  cmd.exe can't reliably surface the real exit code through a pipe (it
REM  reports PowerShell's own exit code instead), so the inner run writes
REM  its true result - 0 or 1 - to a small status file, which this outer
REM  run reads back once the pipe finishes.
REM =====================================================================
if /I "%~1"=="__RUN__" goto :main

del /q "%STATUSFILE%" >nul 2>&1
"%~f0" __RUN__ 2>&1 | powershell -NoProfile -Command "$input | Tee-Object -FilePath '%LOGFILE%'"

set "EXITCODE=1"
if exist "%STATUSFILE%" (
  set /p EXITCODE=<"%STATUSFILE%"
  del /q "%STATUSFILE%" >nul 2>&1
)
echo.
echo Full log saved to: %LOGFILE%
pause
exit /b %EXITCODE%

:noconfig
echo Set LIGHTSAIL_HOST and SSH_KEY: copy deploy.local.bat.example to deploy.local.bat and edit it.
pause
exit /b 2

:main

REM Windows leaves SSH private keys readable by other local accounts by
REM default, which OpenSSH refuses to use ("bad permissions"). Lock the key
REM down to just the current user every run so this never bites again.
icacls "%SSH_KEY%" /inheritance:r >nul
icacls "%SSH_KEY%" /grant:r "%USERNAME%:R" >nul

echo.
echo === [1/6] Cleaning previous build output ===
REM dotnet's incremental build can decide nothing changed (e.g. after a git
REM checkout that doesn't bump file mtimes) and silently reuse a stale
REM bin/obj, so the "new" publish output is byte-identical to last time and
REM Docker's build cache then never recreates the container. Wipe bin/obj
REM for every .NET project first so every deploy is a real rebuild.
for /d /r "%ROOT%src" %%d in (bin,obj) do (
  if exist "%%d" rmdir /S /Q "%%d"
)

echo.
echo === [2/6] Publishing solution (Release) ===
dotnet publish "%ROOT%src\Nullref.GeoLocation.slnx" -c Release
if errorlevel 1 goto :error

echo.
echo === [3/6] Publishing API ===
if exist "%OUT%\api" rmdir /S /Q "%OUT%\api"
dotnet publish "%ROOT%src\Nullref.Geolocation.ApiGateway\Nullref.Geolocation.ApiGateway.csproj" -c Release -o "%OUT%\api"
if errorlevel 1 goto :error

echo.
echo === [4/6] Publishing DB migrations ===
if exist "%OUT%\migrations" rmdir /S /Q "%OUT%\migrations"
dotnet publish "%ROOT%src\Nullref.Geolocation.DataStorage.Migrations\Nullref.Geolocation.DataStorage.Migrations.csproj" -c Release -o "%OUT%\migrations"
if errorlevel 1 goto :error

REM Data lives outside git: ship the DataBuilder's output (GEO_DATA_DIR\seed, default D:\geo\seed) with the
REM migrations job. Without a manifest.json there, the old bundled CSVs are used.
if not defined GEO_DATA_DIR set "GEO_DATA_DIR=D:\geo"
if exist "%GEO_DATA_DIR%\seed\manifest.json" (
  echo Including seed data from %GEO_DATA_DIR%\seed
  if exist "%OUT%\migrations\SeedData" rmdir /S /Q "%OUT%\migrations\SeedData"
  xcopy /E /I /Y "%GEO_DATA_DIR%\seed" "%OUT%\migrations\SeedData" >nul
  if errorlevel 1 goto :error
) else (
  echo WARNING: no %GEO_DATA_DIR%\seed\manifest.json - deploying the old bundled seed CSVs. Run the DataBuilder first.
)

REM Local-only dev settings (gitignored) should never ship to the server -
REM they'd otherwise silently win over the docker-compose environment values.
if exist "%OUT%\api\appsettings.development.json" del /Q "%OUT%\api\appsettings.development.json"
if exist "%OUT%\migrations\appsettings.development.json" del /Q "%OUT%\migrations\appsettings.development.json"

echo.
echo === [5/6] Building website (React) ===
REM The built site ships to ~/geolocation/dist on the server, where
REM a reverse proxy serves it (and proxies /api/ to geo-api). It calls same-origin /api/v1, so no API URL needs configuring.
pushd "%ROOT%src\Nullref.Geolocation.Website"
call npm ci --no-audit --no-fund
if errorlevel 1 ( popd & goto :error )
call npm run build
if errorlevel 1 ( popd & goto :error )
popd
if exist "%OUT%\dist" rmdir /S /Q "%OUT%\dist"
xcopy /E /I /Y "%ROOT%src\Nullref.Geolocation.Website\dist" "%OUT%\dist" >nul
if errorlevel 1 goto :error

echo.
echo === [6/6] Staging compose files, uploading to the server, restarting containers ===

copy /Y "%ROOT%deploy\docker-compose.yml"     "%OUT%\docker-compose.yml" >nul
copy /Y "%ROOT%deploy\Dockerfile.api"         "%OUT%\Dockerfile.api" >nul
copy /Y "%ROOT%deploy\Dockerfile.migrations"  "%OUT%\Dockerfile.migrations" >nul
if errorlevel 1 goto :error

REM All ssh/scp calls below use BatchMode (no interactive password / host-key
REM prompts - a hang if there's no terminal), a ConnectTimeout (fails fast if
REM the network to the server is down), and StrictHostKeyChecking=accept-new
REM (auto-accept on first connect instead of blocking for a "yes").
set SSHFLAGS=-i "%SSH_KEY%" -o BatchMode=yes -o ConnectTimeout=20 -o StrictHostKeyChecking=accept-new

echo [6a/6e] mkdir remote dir
set ATTEMPTS=5
:retry5a
ssh %SSHFLAGS% %LIGHTSAIL_HOST% "mkdir -p %REMOTE_DIR% %REMOTE_DIR%/dist" <nul
if errorlevel 1 (
  set /a ATTEMPTS-=1
  if !ATTEMPTS! gtr 0 ( echo   connection dropped, retrying... & goto :retry5a )
  goto :error
)

REM Bundle everything into ONE archive instead of scp-ing a framework-dependent
REM publish output (100+ small DLLs/resource files) one at a time - each file
REM over scp is its own round trip, so this is dramatically faster. Windows
REM ships tar.exe (bsdtar) by default since Win10 1803, no install needed.
if exist "%ROOT%deploy-out.tar.gz" del /Q "%ROOT%deploy-out.tar.gz"
echo [6b/6e] Bundling deploy-out.tar.gz
tar -czf "%ROOT%deploy-out.tar.gz" -C "%OUT%" .
if errorlevel 1 goto :error

echo [6c/6e] Uploading archive via scp (this may take a minute - the seed
echo         CSVs in the migrations output make this bundle bigger than a
echo         typical API-only publish)
set ATTEMPTS=5
:retry5c
scp %SSHFLAGS% "%ROOT%deploy-out.tar.gz" %LIGHTSAIL_HOST%:%REMOTE_DIR%.tar.gz <nul
if errorlevel 1 (
  set /a ATTEMPTS-=1
  if !ATTEMPTS! gtr 0 ( echo   connection dropped, retrying... & goto :retry5c )
  goto :error
)
if exist "%ROOT%deploy-out.tar.gz" del /Q "%ROOT%deploy-out.tar.gz"

REM NOTE: extracting on top won't delete files removed on your side, and never
REM touches the server's own .env - that file only ever lives on the server
REM (see deploy/.env.example).
echo [6d/6e] Extracting archive on server
REM dist/ is bind-mounted into the reverse proxy's container, so its
REM CONTENTS are cleared (stale hashed assets) but the directory itself is
REM kept - deleting it would leave nginx pointing at a dead inode.
set ATTEMPTS=5
:retry5d
ssh %SSHFLAGS% %LIGHTSAIL_HOST% "find %REMOTE_DIR%/dist -mindepth 1 -delete && tar -xzf %REMOTE_DIR%.tar.gz -C %REMOTE_DIR% && rm %REMOTE_DIR%.tar.gz && chmod -R a+rX %REMOTE_DIR%/dist" <nul
if errorlevel 1 (
  set /a ATTEMPTS-=1
  if !ATTEMPTS! gtr 0 ( echo   connection dropped, retrying... & goto :retry5d )
  goto :error
)

echo [6e/6e] Building and restarting containers (pulling images / migrating +
echo         seeding ~52 states / ~29.5k cities / ~41k ZIPs may take a few
echo         minutes on first deploy)
set ATTEMPTS=5
:retry5e
REM One-time PostgreSQL 16 -> 18 move: `docker compose down` (keeps volumes)
REM stops the old postgres, then the legacy PG16 volume (<project>_pgdata) is
REM deleted if it still exists. Postgres now uses the new <project>_pgdata18
REM volume, which starts empty on the first deploy; the migrate job rebuilds
REM the schema and re-seeds all geo data from the Migrations project. On later
REM deploys the rm is a harmless no-op and pgdata18 persists, so the database
REM is NOT wiped each time (migrate is idempotent). The `down` does cause a
REM few seconds of API downtime per deploy.
REM --force-recreate guarantees the containers are actually replaced even if
REM Docker decided the rebuilt image is byte-identical to the previous one
REM (e.g. no source changes, or a cached layer) - otherwise Compose can leave
REM the OLD container process running untouched, which is how a deploy can
REM "succeed" while the API keeps serving stale code. This project has no
REM web/certbot service of its own (see deploy/README.md), so there's nothing
REM to restart afterward beyond these three containers - the external reverse
REM proxy reaches geo-api by container name on its own.
ssh %SSHFLAGS% %LIGHTSAIL_HOST% "cd %REMOTE_DIR% && docker compose down --remove-orphans && (docker volume rm %REMOTE_DIR%_pgdata >/dev/null 2>&1 || true) && docker compose up -d --build --force-recreate" <nul
if errorlevel 1 (
  set /a ATTEMPTS-=1
  if !ATTEMPTS! gtr 0 ( echo   connection dropped, retrying... & goto :retry5e )
  goto :error
)

echo.
echo === Deploy complete ===
echo Website: https://geolookup.cc/
echo API:     https://geolookup.cc/api/v1/location/states  (Swagger: /api/swagger)
echo (First deploy? See deploy\README.md for the one-time DNS/reverse-proxy wiring this depends on.)
echo 0 > "%STATUSFILE%"
goto :eof

:error
echo.
echo *** DEPLOY FAILED - see the error above ***
echo 1 > "%STATUSFILE%"
exit /b 1
