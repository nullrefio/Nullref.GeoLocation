# Run GeoLocation locally in Docker Desktop

Runs a single container (the API, which also serves the website at `/`); it uses the **PostgreSQL already installed on your machine**
(no Postgres container). No .NET SDK or private NuGet feed needed - the image builds from source.

    docker\install.bat            (or: .\docker\install.ps1)

| What     | Where                                   |
|----------|-----------------------------------------|
| Website  | http://localhost:5200/                  |
| Swagger  | http://localhost:5200/api/swagger       |
| REST API | http://localhost:5200/api/v1/location/* |

## Database connection
Default (matches AGENTS.md local setup):
`Host=host.docker.internal;Port=5432;Database=geolocation;Username=postgres;Password=postgres`

Override with `-ConnectionString "..."` or the `GEO_DB_CONNECTION` env var. Inside the container use
`host.docker.internal`, never `localhost`.

If the API can't connect: make sure local Postgres is running, `listen_addresses` allows connections
from Docker (e.g. `*`), and `pg_hba.conf` permits the user/password from Docker's address range.

## Options
`-Port 8080` (API port), `-Down` (stop), `-NoBrowser`, `-Migrate` (apply EF migrations + seed data to
your local DB first - only needed if the schema/data isn't there yet; idempotent).

Rebuild after code changes: re-run `install.ps1`.
Separate from `deploy/` (production Lightsail). Point the ApiClient / Website at `http://localhost:5200`.
