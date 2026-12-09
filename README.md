# Sapientia Workshop 2026

- `UI/` - Blazor front end
- `WebApi/` - PartsOrderTracker ASP.NET Core API
- `Worker/` - PartsOrderTracker background service that advances order statuses and notifies the API, which pushes updates to the UI through SignalR

Open `Sapientia_Workshop_2026.slnx` to work on all three apps.

## Docker

```bash
cp .env.example .env   # set a random AUTH_SIGNING_KEY
docker compose up --build
```

- UI: http://localhost:8080
- API: http://localhost:8080/api (Swagger: http://localhost:8080/api/swagger)
- MongoDB: `localhost:27017` (credentials in `docker-compose.env`)

Caddy is the only published web port: `/api/*` goes to the API, everything else
to the Blazor UI. All images are built for `linux/amd64`, also on Apple Silicon.

### Building the images

`docker-compose.yaml` has no `build:` sections, so the three app images have to
be built and pushed separately. Run from the repo root, with `MYUSERNAME`
replaced by your registry user:

```bash
docker build --platform linux/amd64 -f WebApi/Dockerfile -t registry.sapi.click/MYUSERNAME/parts-order-tracker-api:latest .
docker build --platform linux/amd64 -f Worker/Dockerfile -t registry.sapi.click/MYUSERNAME/parts-order-tracker-worker:latest .
docker build --platform linux/amd64 -f UI/Dockerfile -t registry.sapi.click/MYUSERNAME/parts-order-tracker-ui:latest .

docker push registry.sapi.click/MYUSERNAME/parts-order-tracker-api:latest
docker push registry.sapi.click/MYUSERNAME/parts-order-tracker-worker:latest
docker push registry.sapi.click/MYUSERNAME/parts-order-tracker-ui:latest
```

The build context is the repo root for all three. `--platform linux/amd64` is
required on Apple Silicon. The UI's `API_BASE_URL` is
written into `/usr/share/nginx/html/appsettings.json` at container start by
`docker/ui-entrypoint.sh`, so it is a runtime environment variable, not a build
arg. Deploy the pushed images with `docker compose up -d`.

For local development images instead, `docker compose -f docker-compose.dev.yaml build`
builds all three from source.

Users register and sign in with a username and password. Accounts are stored in
MongoDB; the API hashes passwords with Argon2id and issues its own JWTs.

On the first start against an empty database the API seeds a small sample
catalogue (`Services/PartSeeder.cs`), reusing the product photos shipped in
`UI/wwwroot/data/images`, so a fresh deployment immediately has parts to browse
and order. Seeding is skipped whenever the `parts` collection already holds
documents, and it is idempotent across restarts.
