@echo off
setlocal enabledelayedexpansion

REM =====================================================================
REM  Copy the LOCAL geolocation database to the LIVE server and make it
REM  the production geolocation database (geolookup.cc). 
REM
REM    1. local sanity check (state / city / zip row counts)
REM    2. pg_dump -Fc (custom format, already compressed) of the local
REM       database, no owners or ACLs; the dump is test-listed and the row
REM       count of every public table is written beside it (.counts)
REM    3. SHA-256 of the dump
REM    4. scp of the dump, the counts and deploy\restore-dump.sh to the server
REM    5. SHA-256 checked on the server
REM    6. deploy\restore-dump.sh on the server stops the API, restores into a
REM       scratch database (geolocation_new), compares every count, then swaps
REM       it in. The previous production database is kept as
REM       geolocation_old_TIMESTAMP; nothing is dropped for you.
REM
REM  The API (and so the website's lookups) is down while this runs: it is a
REM  small database, expect a few minutes. Other projects on the shared
REM  server are not touched.
REM
REM    push-db-to-server.bat              dump, upload, restore, swap
REM    push-db-to-server.bat dump-only    stop after step 2 = a local backup (check the dump first)
REM
REM  The migrate job is NOT run after the swap: its seeder reloads any dataset whose hash differs from
REM  dataset_version, so a stale SeedData in the last deployed image would overwrite what you just pushed.
REM  If the code or EF migrations changed, run deploy.bat FIRST, then push. To also run the migrate job
REM  after the swap:   set GEO_RUN_MIGRATE=1
REM
REM  Local connection: GEO_PGHOST, GEO_PGPORT, GEO_PGDATABASE, GEO_PGUSER,
REM  GEO_PGPASSWORD (default localhost:5432, geolocation, postgres/postgres).
REM  Dumps go to %GEO_DATA_DIR%\backups (default D:\geo\backups).
REM  Server settings come from deploy.local.bat, same as deploy.bat.
REM =====================================================================
set REMOTE_DIR=geolocation
if exist "%~dp0deploy.local.bat" call "%~dp0deploy.local.bat"
REM Major version of the production postgres (postgis/postgis:18-...). A newer local pg_dump makes archives the server cannot read.
set SERVER_PGMAJOR=18
REM =====================================================================

set ROOT=%~dp0
if not defined GEO_DATA_DIR set GEO_DATA_DIR=D:\geo
set DUMP_DIR=%GEO_DATA_DIR%\backups
if not defined GEO_PGHOST set GEO_PGHOST=localhost
if not defined GEO_PGPORT set GEO_PGPORT=5432
if not defined GEO_PGDATABASE set GEO_PGDATABASE=geolocation
if not defined GEO_PGUSER set GEO_PGUSER=postgres
if not defined GEO_PGPASSWORD set GEO_PGPASSWORD=postgres
set PGPASSWORD=%GEO_PGPASSWORD%
set RUNENV=
if "%GEO_RUN_MIGRATE%"=="1" set RUNENV=RUN_MIGRATE=1

REM --- find the PostgreSQL client tools -------------------------------
where pg_dump >nul 2>&1
if errorlevel 1 call :findpg
where pg_dump >nul 2>&1
if errorlevel 1 goto :nopg

for /f "tokens=3" %%V in ('pg_dump --version') do set PGVER=%%V
for /f "delims=." %%M in ("%PGVER%") do set PGMAJOR=%%M
echo Local client tools: PostgreSQL %PGVER%
if %PGMAJOR% GTR %SERVER_PGMAJOR% goto :pgtoonew

if not exist "%ROOT%deploy\restore-dump.sh" ( echo Missing deploy\restore-dump.sh & exit /b 2 )
if not exist "%ROOT%deploy\table-counts.sql" ( echo Missing deploy\table-counts.sql & exit /b 2 )
if /I not "%~1"=="dump-only" if not defined LIGHTSAIL_HOST ( echo Set LIGHTSAIL_HOST and SSH_KEY in deploy.local.bat - see deploy.local.bat.example & exit /b 2 )
if /I not "%~1"=="dump-only" if not exist "%SSH_KEY%" ( echo SSH key not found: %SSH_KEY% & exit /b 2 )
if not exist "%DUMP_DIR%" mkdir "%DUMP_DIR%"

echo.
echo *** This replaces the PRODUCTION geolocation database on %LIGHTSAIL_HOST% with a copy of ***
echo *** the local %GEO_PGDATABASE% database. The API is down while it restores.              ***
echo *** The old production database is kept on the server as geolocation_old_TIMESTAMP.      ***
echo.
if /I "%~1"=="dump-only" (
  echo dump-only: nothing will be uploaded.
) else (
  set /p CONFIRM="Type YES (all caps) to continue: "
  if not "!CONFIRM!"=="YES" ( echo Aborted - nothing was done. & exit /b 1 )
)

if /I not "%~1"=="dump-only" icacls "%SSH_KEY%" /inheritance:r >nul
if /I not "%~1"=="dump-only" icacls "%SSH_KEY%" /grant:r "%USERNAME%:R" >nul
set SSHFLAGS=-i "%SSH_KEY%" -o BatchMode=yes -o ConnectTimeout=20 -o ServerAliveInterval=30 -o StrictHostKeyChecking=accept-new

for /f %%T in ('powershell -NoProfile -Command "Get-Date -Format yyyyMMdd-HHmmss"') do set STAMP=%%T
set DUMPNAME=geolocation-%STAMP%.dump
set DUMP=%DUMP_DIR%\%DUMPNAME%
set COUNTS=%DUMP%.counts

echo.
echo === [1/6] Local sanity check ===
set STATES=
set CITIES=
set ZIPS=
for /f %%N in ('psql -X -At -h %GEO_PGHOST% -p %GEO_PGPORT% -U %GEO_PGUSER% -d %GEO_PGDATABASE% -c "SELECT count(*) FROM public.state"') do set STATES=%%N
for /f %%N in ('psql -X -At -h %GEO_PGHOST% -p %GEO_PGPORT% -U %GEO_PGUSER% -d %GEO_PGDATABASE% -c "SELECT count(*) FROM public.city"') do set CITIES=%%N
for /f %%N in ('psql -X -At -h %GEO_PGHOST% -p %GEO_PGPORT% -U %GEO_PGUSER% -d %GEO_PGDATABASE% -c "SELECT count(*) FROM public.zip"') do set ZIPS=%%N
if not defined ZIPS goto :nolocal
if not defined CITIES goto :nolocal
if not defined STATES goto :nolocal
echo Local rows: %STATES% states, %CITIES% cities, %ZIPS% ZIPs
if %STATES% LSS 50 goto :toosmall
if %CITIES% LSS 20000 goto :toosmall
if %ZIPS% LSS 30000 goto :toosmall

echo.
echo === [2/6] Dumping to %DUMP% (custom format, compression level 6) ===
if exist "%COUNTS%" del "%COUNTS%"
psql -X -At -h %GEO_PGHOST% -p %GEO_PGPORT% -U %GEO_PGUSER% -d %GEO_PGDATABASE% -f "%ROOT%deploy\table-counts.sql" > "%COUNTS%"
if errorlevel 1 goto :error
for /f %%C in ('find /c /v "" ^< "%COUNTS%"') do set COUNTED=%%C
if %COUNTED% LSS 5 ( echo Only %COUNTED% tables counted - the counts file is not usable. & goto :error )
pg_dump -h %GEO_PGHOST% -p %GEO_PGPORT% -U %GEO_PGUSER% -d %GEO_PGDATABASE% -Fc -Z 6 --no-owner --no-acl -f "%DUMP%"
if errorlevel 1 goto :error
pg_restore --list "%DUMP%" > "%DUMP%.list"
if errorlevel 1 goto :error
for /f %%C in ('find /c /v "" ^< "%DUMP%.list"') do set LISTED=%%C
if %LISTED% LSS 40 ( echo The dump lists only %LISTED% entries - not a usable backup. & goto :error )
del "%DUMP%.list"
for %%F in ("%DUMP%") do echo Dump size: %%~zF bytes, %LISTED% entries, %COUNTED% tables counted. Counts in %COUNTS%
if /I "%~1"=="dump-only" ( echo dump-only: done. & exit /b 0 )

echo.
echo === [3/6] Hashing the dump ===
for /f %%H in ('powershell -NoProfile -Command "(Get-FileHash -Algorithm SHA256 -LiteralPath '%DUMP%').Hash.ToLower()"') do set LOCALHASH=%%H
echo SHA-256: %LOCALHASH%

echo.
echo === [4/6] Uploading to the server (restarts from zero if the connection drops) ===
ssh %SSHFLAGS% %LIGHTSAIL_HOST% "mkdir -p %REMOTE_DIR%/restore" <nul
if errorlevel 1 goto :error
scp %SSHFLAGS% "%ROOT%deploy\restore-dump.sh" %LIGHTSAIL_HOST%:%REMOTE_DIR%/restore-dump.sh
if errorlevel 1 goto :error
scp %SSHFLAGS% "%COUNTS%" %LIGHTSAIL_HOST%:%REMOTE_DIR%/restore/%DUMPNAME%.counts
if errorlevel 1 goto :error
set ATTEMPTS=3
:upload
scp %SSHFLAGS% "%DUMP%" %LIGHTSAIL_HOST%:%REMOTE_DIR%/restore/%DUMPNAME%
if errorlevel 1 (
  set /a ATTEMPTS-=1
  if !ATTEMPTS! gtr 0 ( echo   upload failed, retrying... & goto :upload )
  goto :error
)

echo.
echo === [5/6] Verifying the upload ===
ssh %SSHFLAGS% %LIGHTSAIL_HOST% "cd %REMOTE_DIR%/restore && echo '%LOCALHASH%  %DUMPNAME%' | sha256sum -c -" <nul
if errorlevel 1 ( echo *** Hash mismatch after upload - nothing was restored. *** & goto :error )

echo.
echo === [6/6] Restoring on the server (scratch database, count check, then swap) ===
ssh %SSHFLAGS% %LIGHTSAIL_HOST% "sed -i 's/\r$//' %REMOTE_DIR%/restore-dump.sh && %RUNENV% bash %REMOTE_DIR%/restore-dump.sh $HOME/%REMOTE_DIR%/restore/%DUMPNAME%" <nul
if errorlevel 1 goto :error

echo.
echo === Production geolocation database replaced. Checking the live API ===
curl.exe -fsS -m 30 --retry 6 --retry-delay 5 --retry-connrefused -o NUL -w "GET /api/v1/location/states -> HTTP %%{http_code}\n" https://geolookup.cc/api/v1/location/states
if errorlevel 1 echo WARNING: the live API did not answer cleanly. Check docker compose logs api on the server.
echo The uploaded dump is still on the server in ~/%REMOTE_DIR%/restore - delete it when you are happy.
echo The previous database is on the server as geolocation_old_TIMESTAMP - drop it when you are happy.
goto :eof

:nopg
echo pg_dump.exe not found. Add the PostgreSQL bin folder to PATH.
exit /b 2

:pgtoonew
echo Local pg_dump is version %PGMAJOR%, newer than the server (PostgreSQL %SERVER_PGMAJOR%): the server could not read its dumps.
echo Use PostgreSQL %SERVER_PGMAJOR% or older client tools, or raise SERVER_PGMAJOR here after upgrading the server.
exit /b 2

:nolocal
echo Could not read the local database %GEO_PGDATABASE% on %GEO_PGHOST%:%GEO_PGPORT% - is it running, and are the GEO_PG settings right?
exit /b 1

:toosmall
echo Refusing to push: the local database looks incomplete (expected at least 50 states, 20000 cities, 30000 ZIPs).
echo Run the DataBuilder and Migrations first.
exit /b 1

:error
echo.
echo *** PUSH FAILED - see the error above. The live database was only changed if the step-6 swap line was printed. ***
exit /b 1

:findpg
REM Newest PostgreSQL under Program Files (folders sort 14, 15, 16 ... so the last match wins).
set PGBIN=
for /d %%D in ("C:\Program Files\PostgreSQL\*") do if exist "%%D\bin\pg_dump.exe" set "PGBIN=%%D\bin"
if defined PGBIN set "PATH=%PGBIN%;%PATH%"
goto :eof
