# Pitaya Pro

## Overview
Pitaya Pro is a cross-platform mobile application designed for rare dragon fruit farm management. It provides a central digital platform for growers to record farm information, monitor crop development, and track farming activities to eventually support data-driven insights.

## Key Features (Proposed MVP)
* **Farm & Block Management**: Create and manage farms, plots, and basic growing conditions.
* **Activity Tracking**: Record fertiliser applications, pruning activities, and observations.
* **Crop Lifecycle**: Record flowering lifecycles, pollination, and fruit set/harvest results.

## Proposed Technology Stack
* **Mobile Client**: Flutter
* **Backend API**: ASP.NET Core (.NET 10), a single API - no separate FastAPI service (see [ADR 0001](docs/adr/0001-ef-core-instead-of-fastapi.md))
* **Database**: PostgreSQL (Npgsql.EntityFrameworkCore.PostgreSQL, plugin to allow EF Core to talk)
* **ORM**: Entity Framework Core

## Project Team
* Aseem Neupane
* Dipesh Sedhai
* Dipesh Wagle
* Nafisa Mustari
* Nitesh Raj Chaudhary

## What Works Today
* **Accounts:** register, log in, stay logged in (refresh tokens), log out, account lockout after repeated wrong passwords, and forgot/reset password with an emailed 6-digit code.
* **Farms and blocks:** create, view, edit and delete your own farms, and the blocks inside each farm. You can never see another user's data.
* **Plants and observations:** list and add plants and dated observations in your blocks. There is no update or delete for them yet.
* **Mobile app:** the Flutter app in `mobile/pitaya_pro` has screens for all of the above. Its plant delete button and add-plant form don't match the API yet (see [`docs/api/api-check.md`](docs/api/api-check.md)).
* **Rows, pests and tests (Sprint 6):** numbered rows and posts (single posts or trellis), pest and disease sightings (Present / Concern / Infestation, with treatment), and soil/leaf tests including row-by-row pH. See [`docs/api/field-records-contract.md`](docs/api/field-records-contract.md).
* **Web app:** a React version of the mobile app in `web/` that runs against the hosted API (see [`web/README.md`](web/README.md)).
* **Database:** tables for farms, blocks, varieties, plants, plant observations and later features. Varieties have no API or screens yet.

## Repository Layout
```
backend/                 ASP.NET Core API (solution: backend/PitayaPro.slnx)
  PitayaPro.Api/           Controllers, request/response contracts, Program.cs (startup and config)
  PitayaPro.Core/          Entity classes (farms, blocks, plants, observations, users)
  PitayaPro.Infrastructure/  EF Core DbContext, mappings and migrations, email, JWT and reset-code services
  PitayaPro.Tests/         xUnit integration tests
  sql/                     Hand-written SQL scripts
mobile/pitaya_pro/       Flutter app (see its own README)
web/                     React web app (Vite + TypeScript, see web/README.md)
docs/                    API, database and other project docs (see docs/README.md)
docker-compose.yml       Runs the API locally
.github/workflows/ci.yml CI for the backend, the mobile app and the Docker image
```

## Getting Started

```bash
git clone https://github.com/ANeupane30/Pitaya-Pro.git
cd Pitaya-Pro
git checkout dev        # the latest code is on dev
```

Then start the backend with Docker (below). To run the mobile app, follow [`mobile/pitaya_pro/README.md`](mobile/pitaya_pro/README.md).

## Local Development

To eliminate environment setup issues, this project uses Docker to run the ASP.NET Core backend. Docker Compose starts **only the API**; there is no database container.

Where the data goes depends on whether you give the API a database connection string:
* **No connection string (the default):** the API uses an in-memory database. Everything is wiped whenever the container restarts.
* **`DATABASE_CONNECTION_STRING` set in `.env`:** the API uses that PostgreSQL database and creates or updates its tables on startup (see [`docs/database/schema.md`](docs/database/schema.md)).

### Prerequisites
* Install [Docker Desktop](https://www.docker.com/products/docker-desktop/) and ensure the Docker engine is running.

### Running the Backend
1. Open your terminal and navigate to the root folder of the repository.
2. Run the following command to build and start the API:
   `docker compose up -d --build`
3. The API will be available at `http://localhost:8080`. Open `http://localhost:8080/swagger` to try the endpoints, and `http://localhost:8080/health` to check it's up.
4. To stop the containers when you are done working, run:
   `docker compose down`

### Running the Backend without Docker
You need the [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0) (the same version the Docker image and CI use).

```bash
cd backend
dotnet run --project PitayaPro.Api
```

The API starts on `http://localhost:5066` (Swagger at `/swagger`). It runs in the `Development` environment. No JWT key is committed, so set your own once with user-secrets (run these inside `backend/PitayaPro.Api`):

```bash
dotnet user-secrets set "Jwt:Key" "<any random string, 32+ characters>"
# optional, otherwise the in-memory database is used:
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Host=...;Port=5432;Database=pitaya_pro;Username=...;Password=..."
```

### Using a Real PostgreSQL Database
1. Copy `.env.example` to `.env` (same folder as `docker-compose.yml`). `.env` is gitignored.
2. Set `JWT_KEY` (required, 32+ characters) and `DATABASE_CONNECTION_STRING` to your database, e.g. `Host=...;Port=5432;Database=pitaya_pro;Username=...;Password=...`. Ask a teammate for the shared database details, or point it at your own Postgres.
3. Run `docker compose up -d --build` again. On startup the API applies any pending migrations to that database.

Migrations run when `Database__MigrateOnStartup` is `true` (`DATABASE_MIGRATE_ON_STARTUP` in `.env`). If it is not set, it defaults to `true` in `Development` and `false` elsewhere. Set it to `false` when the database's migrations were applied by another tool, as with the shared Neon database. See [`docs/database/schema.md`](docs/database/schema.md) for the tables and how to run migrations by hand.

### Email (forgot password)
The forgot-password endpoint sends a real email when SMTP is configured. If you skip this,
nothing breaks - the reset code is just printed in the API logs (`docker compose logs api`).

1. Copy `.env.example` to `.env` (same folder as `docker-compose.yml`). `.env` is gitignored, so your password stays on your machine.
2. Fill in your SMTP details. For Gmail, turn on 2-step verification and create an App password at https://myaccount.google.com/apppasswords - use that, not your normal password.
3. Run `docker compose up -d --build` again.

The API can also send email through [Resend](https://resend.com)'s HTTPS API instead of SMTP, which helps on hosts that block outbound SMTP ports. Set `Resend:ApiKey` (environment variable `Resend__ApiKey`). When it's set, Resend is used instead of SMTP. `docker-compose.yml` passes `RESEND_API_KEY` and `RESEND_FROM_ADDRESS` from `.env`. The sandbox sender `onboarding@resend.dev` only delivers to the email address your Resend account was created with; verify a domain to email other users.

Never commit real email credentials.

### Configuration Reference
All settings can be set in `appsettings*.json` or as environment variables (use `__` for `:`, e.g. `Jwt__Key`).

| Setting | Default | What it does |
|---|---|---|
| `ConnectionStrings:DefaultConnection` | empty (in-memory database) | PostgreSQL connection string. Docker Compose fills it from `DATABASE_CONNECTION_STRING`. |
| `Jwt:Key` | none (**required**, at least 32 characters) | Signs access tokens. The API refuses to start without it. No key is committed: set `JWT_KEY` in `.env` (Docker), user-secrets (`dotnet run`) or `Jwt__Key` on Render. |
| `Jwt:Issuer` / `Jwt:Audience` | `PitayaPro` / `PitayaPro.Client` | Token issuer and audience |
| `Jwt:AccessTokenExpiryMinutes` / `Jwt:RefreshTokenExpiryDays` | `15` / `7` | Token lifetimes |
| `Identity:Lockout:MaxFailedAccessAttempts` / `Identity:Lockout:LockoutMinutes` | `5` / `5` | Account lockout after wrong passwords |
| `PasswordReset:CodeLifetimeMinutes` / `MaxAttempts` / `ResendCooldownSeconds` | `10` / `5` / `60` | Forgot-password code rules |
| `Resend:ApiKey`, `Resend:FromAddress`, `Resend:FromName` | empty, `onboarding@resend.dev`, `Pitaya Pro` | Email via Resend (used first when the key is set) |
| `Email:Host`, `Port`, `Security`, `Username`, `Password`, `FromAddress`, `FromName` | empty, `587`, `StartTls`, ... | Email via SMTP (used when Resend isn't set and `Email:Host` is) |
| `Cors:AllowedOrigins` | empty (any origin allowed) | Origins allowed to call the API from a browser, e.g. `Cors__AllowedOrigins__0` |

If neither Resend nor SMTP is set, emails are written to the API logs instead of being sent.

## Running the Tests

```bash
cd backend
dotnet test PitayaPro.slnx
```

These are integration tests: they start the whole API in memory (with the in-memory database and a fake email sender), so no Docker or Postgres is needed. They cover the health check, every auth flow (including lockout, logout and every forgot/reset-password case) and farm/block CRUD including ownership checks.

For the mobile app, run `flutter analyze` and `flutter test` in `mobile/pitaya_pro` (see its README).

## Continuous Integration
`.github/workflows/ci.yml` runs on every push and pull request to `main` and `dev`, with three jobs:
* **Backend:** restore, build and `dotnet test`. The test results are uploaded as an artifact.
* **Mobile:** `flutter pub get` and `flutter analyze` (any issue, even info-level, fails the build), then `flutter test` if a `test/` folder exists.
* **Docker:** builds the backend image to check the `Dockerfile` still works. Nothing is pushed.

## Documentation
See [`docs/README.md`](docs/README.md) for the full list. The main ones:
* [`docs/api/auth-contract.md`](docs/api/auth-contract.md) - auth endpoints
* [`docs/api/farms-contract.md`](docs/api/farms-contract.md) - farms and blocks endpoints
* [`docs/api/plants-contract.md`](docs/api/plants-contract.md) - plants and observations endpoints
* [`docs/api/field-records-contract.md`](docs/api/field-records-contract.md) - rows, pest observations and soil/leaf tests
* [`docs/database/schema.md`](docs/database/schema.md) - tables, rules and migrations
* [`docs/architecture/overview.md`](docs/architecture/overview.md) - how the app, API and database fit together
* [`docs/adr/`](docs/adr/) - architecture decision records
