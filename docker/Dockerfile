# Local/dev image build for Nullref.GeoLocation. Build context = repo root.
# Multi-stage: compiles from source inside Docker, so no local .NET SDK, Node or
# private NuGet feed is required. Targets: `api` (API + website at /) and `migrations`.

# ---- Website (React + Vite) ------------------------------------------------
FROM node:22-alpine AS web
WORKDIR /web
COPY src/Nullref.Geolocation.Website/package.json src/Nullref.Geolocation.Website/package-lock.json ./
RUN npm ci
COPY src/Nullref.Geolocation.Website/ ./
# No VITE_API_URL: the site calls /api/v1 on its own origin, which this API serves.
RUN npm run build

FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /repo/src

COPY src/Directory.Build.props src/Directory.Packages.props ./
COPY docker/nuget.docker.config /nuget.docker.config

# Restore first (separate layer so it's cached until a .csproj changes)
COPY src/Nullref.Geolocation.DataStorage/*.csproj Nullref.Geolocation.DataStorage/
COPY src/Nullref.Geolocation.LocationService/*.csproj Nullref.Geolocation.LocationService/
COPY src/Nullref.Geolocation.ApiGateway/*.csproj Nullref.Geolocation.ApiGateway/
COPY src/Nullref.Geolocation.DataStorage.Migrations/*.csproj Nullref.Geolocation.DataStorage.Migrations/
RUN dotnet restore Nullref.Geolocation.ApiGateway/Nullref.Geolocation.ApiGateway.csproj --configfile /nuget.docker.config \
 && dotnet restore Nullref.Geolocation.DataStorage.Migrations/Nullref.Geolocation.DataStorage.Migrations.csproj --configfile /nuget.docker.config

COPY src/ ./
RUN dotnet publish Nullref.Geolocation.ApiGateway/Nullref.Geolocation.ApiGateway.csproj \
      -c Release --no-restore -o /out/api \
 && dotnet publish Nullref.Geolocation.DataStorage.Migrations/Nullref.Geolocation.DataStorage.Migrations.csproj \
      -c Release --no-restore -o /out/migrations

# ---- API -------------------------------------------------------------------
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS api
WORKDIR /app
COPY --from=build /out/api .
# Built website, served at / by the API (see Program.cs)
COPY --from=web /web/dist ./wwwroot
ENV ASPNETCORE_URLS=http://+:8080
EXPOSE 8080
ENTRYPOINT ["dotnet", "Nullref.Geolocation.ApiGateway.dll"]

# ---- One-off migrations + seed job -----------------------------------------
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS migrations
WORKDIR /app
COPY --from=build /out/migrations .
ENTRYPOINT ["dotnet", "Nullref.Geolocation.DataStorage.Migrations.dll"]
