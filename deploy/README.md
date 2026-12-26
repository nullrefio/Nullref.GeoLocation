# Deploying

`deploy.bat` (repo root) builds the API, migrations and website, uploads them to a Linux server running Docker
and restarts the containers. `push-db-to-server.bat` copies a local database over the deployed one.

## One-time setup

1. **Server settings:** copy `deploy.local.bat.example` to `deploy.local.bat` (gitignored) and set your SSH
   host and key.
2. **Network:** on the server, run `docker network create shared-web`.
3. **Database password:** copy `deploy/.env.example` to `~/geolocation/.env` on the server and set
   `POSTGRES_PASSWORD`.
4. **Website folder:** create `~/geolocation/dist` as your SSH user, so Docker does not create it as root.
5. **Reverse proxy:** `docker-compose.yml` has no web server. Point your own nginx (or similar), attached to the
   `shared-web` network, at `http://geo-api:8080` for `/api/`, serve `~/geolocation/dist` for everything else,
   and terminate TLS there.
6. **DNS:** point your domain at the server.
7. **Firewall:** open 80 and 443. Keep the Postgres port (5441) closed or limited to your own IP.

The API has no authentication and Swagger UI is public at `/api/swagger`. Add protection at the proxy if that
is not what you want.
