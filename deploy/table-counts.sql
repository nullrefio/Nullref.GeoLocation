-- Row count of every ordinary table in the public schema, one "table count" line each.
-- Written beside the dump by push-db-to-server.bat and compared with the restored copy by restore-dump.sh.
-- Includes the EF migrations history table, so a different number of applied migrations is caught too.
-- spatial_ref_sys belongs to the PostGIS extension (recreated by CREATE EXTENSION), so it is left out.
SELECT table_name || ' ' || (xpath('/row/c/text()', query_to_xml(format('SELECT count(*) AS c FROM %I.%I', table_schema, table_name), false, true, '')))[1]::text
FROM information_schema.tables
WHERE table_schema = 'public' AND table_type = 'BASE TABLE' AND table_name <> 'spatial_ref_sys'
ORDER BY table_name;
