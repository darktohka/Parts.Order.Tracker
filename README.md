# Sapientia Workshop 2026

- `UI/` - Blazor front end
- `WebApi/` - PartsOrderTracker ASP.NET Core API
- `Worker/` - PartsOrderTracker background service that advances order statuses and notifies the API, which pushes updates to the UI through SignalR

Open `Sapientia_Workshop_2026.slnx` to work on all three apps.

## Docker

```bash
cp docker-compose.env.example docker-compose.env   # set a random AUTH_SIGNING_KEY
docker compose --env-file docker-compose.env up --build
```

- UI: http://localhost:8080
- API: http://localhost:8080/api (Swagger: http://localhost:8080/api/swagger)
- MongoDB: `localhost:27017` (credentials in `docker-compose.env`)

Caddy is the only published web port: `/api/*` goes to the API, everything else
to the Blazor UI. All images are built for `linux/amd64`, also on Apple Silicon.

Users register and sign in with a username and password. Accounts are stored in
MongoDB; the API hashes passwords with Argon2id and issues its own JWTs.

On the first start against an empty database the API seeds a small sample
catalogue (`Services/PartSeeder.cs`), reusing the product photos shipped in
`UI/wwwroot/data/images`, so a fresh deployment immediately has parts to browse
and order. Seeding is skipped whenever the `parts` collection already holds
documents, and it is idempotent across restarts.
