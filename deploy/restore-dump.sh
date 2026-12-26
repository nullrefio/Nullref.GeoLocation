#!/usr/bin/env bash
# Server side of ../push-db-to-server.bat. Restores a pg_dump -Fc file as the production geolocation database.
#
#   bash ~/geolocation/restore-dump.sh <dump file>
#
# Safe order of events:
#   1. refuse to run if the disk is too full, or the dump / compose project is missing
#   2. stop the API (the other projects on this server are not touched)
#   3. restore into a SCRATCH database (geolocation_new) as the production user, no owners and no ACLs from the dump
#   4. compare row counts with the <dump>.counts file written next to the dump on the source machine
#   5. only then swap: rename geolocation -> geolocation_old_<stamp>, geolocation_new -> geolocation
#   6. start the API
# Any failure before step 5 leaves the live geolocation database untouched and restarts the API.
#
# SKIP_RESTORE=1  reuse an already restored geolocation_new (after a failure in step 4) instead of restoring again
# RUN_MIGRATE=1   run the `migrate` job after the swap (EF migrations + seed + boundaries). OFF by default: the seeder
#                 reloads any dataset whose hash differs from dataset_version, so with RUN_MIGRATE=1 a stale SeedData
#                 in the last deployed image would overwrite the data you just pushed. Run deploy.bat first if the
#                 code (and its migrations) changed, then push.
# FORCE=1         skip the free-disk check
# The old database is KEPT as geolocation_old_<stamp> so the swap can be undone; drop it yourself once happy.
# No password is needed: psql runs inside the postgres container over its local socket.
set -euo pipefail

DUMP="${1:?usage: restore-dump.sh <dump file>}"
COMPOSE_DIR="${COMPOSE_DIR:-$HOME/geolocation}"
DC=(docker compose -f "$COMPOSE_DIR/docker-compose.yml")
# deploy/.env.example says the server-only .env lives in deploy/; compose itself reads it from the project dir.
if [ ! -f "$COMPOSE_DIR/.env" ] && [ -f "$COMPOSE_DIR/deploy/.env" ]; then
  DC=(docker compose --env-file "$COMPOSE_DIR/deploy/.env" -f "$COMPOSE_DIR/docker-compose.yml")
fi
STAMP="$(date -u +%Y%m%d%H%M%S)"
DB=geolocation
DB_USER=geolocation
SCRATCH=geolocation_new
OLD="${DB}_old_$STAMP"

[ -f "$COMPOSE_DIR/docker-compose.yml" ] || { echo "No $COMPOSE_DIR/docker-compose.yml - has deploy.bat run at least once?"; exit 1; }
[ -f "$DUMP" ] || { echo "Dump not found: $DUMP"; exit 1; }

# </dev/null: "exec -T" would otherwise swallow the stdin of the counts loop below.
psql_pg() { "${DC[@]}" exec -T postgres psql -U "$DB_USER" -d "$1" -At -v ON_ERROR_STOP=1 -c "$2" </dev/null; }

API_STOPPED=0
SWAPPED=0
cleanup() {
  rc=$?
  if [ $rc -ne 0 ] && [ "$API_STOPPED" = 1 ] && [ "$SWAPPED" = 0 ]; then
    echo "*** Failed before the swap: live $DB is untouched. Restarting the API."
    "${DC[@]}" start api || true
  fi
  [ $rc -eq 0 ] || echo "*** restore-dump.sh failed (exit $rc)"
}
trap cleanup EXIT

echo "=== [1/6] Pre-flight ==="
[ -n "$("${DC[@]}" ps -q postgres)" ] || { echo "The postgres container is not running."; exit 1; }
DUMP_BYTES="$(stat -c %s "$DUMP")"
# /var/lib/docker itself is not readable by the deploy user, so measure the filesystem that holds it.
FREE_BYTES="$(df -B1 --output=avail /var/lib | tail -n 1 | tr -d ' ')"
FREE_BYTES="${FREE_BYTES:-0}"
echo "Dump: $DUMP_BYTES bytes; free on the docker filesystem: $FREE_BYTES bytes"
# The restored database is several times the compressed dump, and the old one stays until you drop it.
if [ "$FREE_BYTES" -lt $((DUMP_BYTES * 6)) ] && [ "${FORCE:-0}" != "1" ]; then
  echo "Less than 6x the dump size free on the docker filesystem. Free some space (or FORCE=1)."
  exit 1
fi

echo "=== [2/6] Stopping the API ==="
"${DC[@]}" stop api
API_STOPPED=1

if [ "${SKIP_RESTORE:-0}" = "1" ]; then
  echo "=== [3/6] SKIP_RESTORE=1: reusing the existing $SCRATCH database ==="
  EXISTS="$(psql_pg postgres "SELECT count(*) FROM pg_database WHERE datname = '$SCRATCH'")"
  [ "$EXISTS" = "1" ] || { echo "$SCRATCH does not exist; run without SKIP_RESTORE."; exit 1; }
else
  echo "=== [3/6] Restoring into $SCRATCH (pg_restore inside the postgres container) ==="
  psql_pg postgres "DROP DATABASE IF EXISTS $SCRATCH WITH (FORCE)"
  psql_pg postgres "CREATE DATABASE $SCRATCH OWNER $DB_USER"
  # The dump is streamed on stdin; the postgres container's own pg_restore is the same major version as the server.
  # The dump's CREATE EXTENSION postgis runs here, which needs a superuser: the image's POSTGRES_USER is one.
  "${DC[@]}" exec -T postgres pg_restore -U "$DB_USER" -d "$SCRATCH" --no-owner --no-acl --exit-on-error < "$DUMP"
fi

echo "=== [4/6] Comparing row counts with the source ==="
COUNTS="$DUMP.counts"
if [ -f "$COUNTS" ]; then
  CHECKED=0
  while read -r table expected; do
    [ -n "$table" ] || continue
    actual="$(psql_pg "$SCRATCH" "SELECT count(*) FROM public.\"$table\"")"
    echo "$table: source $expected, restored $actual"
    if [ "$actual" != "$expected" ]; then
      echo "Count mismatch on $table. The live database was NOT changed."
      exit 1
    fi
    CHECKED=$((CHECKED + 1))
  done < <(tr -d '\r' < "$COUNTS")   # the file is written by a Windows batch file: CRLF
  [ "$CHECKED" -ge 5 ] || { echo "Only $CHECKED tables in $COUNTS - not a real counts file. The live database was NOT changed."; exit 1; }
else
  echo "No $COUNTS file: refusing to swap without a count check."
  exit 1
fi
# Same extension as the dump asked for, and the spatial data is readable.
psql_pg "$SCRATCH" "SELECT 'postgis ' || postgis_lib_version()"

echo "=== [5/6] Swapping $SCRATCH in as $DB (old one kept as $OLD) ==="
psql_pg postgres "SELECT pg_terminate_backend(pid) FROM pg_stat_activity WHERE datname IN ('$DB','$SCRATCH') AND pid <> pg_backend_pid()" >/dev/null
psql_pg postgres "ALTER DATABASE $DB RENAME TO $OLD"
psql_pg postgres "ALTER DATABASE $SCRATCH RENAME TO $DB"
SWAPPED=1

echo "=== [6/6] Starting the API ==="
if [ "${RUN_MIGRATE:-0}" = "1" ]; then
  echo "RUN_MIGRATE=1: running the migrate job (EF migrations, seed, boundaries)"
  "${DC[@]}" run --rm migrate
else
  echo "Skipping the migrate job (set RUN_MIGRATE=1 to run it)."
fi
"${DC[@]}" start api
sleep 5
"${DC[@]}" ps
echo
echo "Done. Production $DB is now the restored copy."
echo "Previous database kept as $OLD. When you are satisfied:"
echo "  docker compose -f $COMPOSE_DIR/docker-compose.yml exec -T postgres psql -U $DB_USER -d postgres -c 'DROP DATABASE $OLD'"
echo "To undo the swap instead: stop api, rename $DB -> ${DB}_bad, $OLD -> $DB (psql -d postgres), start api."
