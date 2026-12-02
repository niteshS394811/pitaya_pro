# Architecture overview

How Pitaya Pro fits together on the `dev` branch. The main decision behind it is
[ADR 0001](../adr/0001-ef-core-instead-of-fastapi.md): one ASP.NET Core API on EF Core, no FastAPI.

## Request path

```
Flutter app  ──HTTPS/JSON──▶  ASP.NET Core API  ──EF Core (Npgsql)──▶  PostgreSQL
(mobile/pitaya_pro)           (backend/PitayaPro.Api)
                                      │
                                      └──▶ Email: Resend (HTTPS) or SMTP, or just the logs
```

The app only ever talks to the API. The API is the only thing that touches the database.

## Stack

| Part | What's used |
|---|---|
| Mobile app | Flutter, Riverpod (state), go_router (navigation), `http` (API calls), flutter_secure_storage (tokens) |
| API | ASP.NET Core on **.NET 10**, controllers, Swagger (Development only), JSON console logging |
| Auth | ASP.NET Core Identity (users and password hashing), JWT bearer access tokens, opaque refresh tokens |
| Data access | EF Core with the Npgsql provider. The in-memory provider is used for tests and when no connection string is set. |
| Database | PostgreSQL |
| Email | Resend HTTPS API, MailKit SMTP, or a logging fallback |
| Build and CI | Docker (multi-stage .NET 10 image), GitHub Actions |

The Docker images and CI pin .NET 10, so every developer builds against the same version.

## Backend projects

`backend/PitayaPro.slnx` has four projects:

```
PitayaPro.Api  ──▶  PitayaPro.Infrastructure  ──▶  PitayaPro.Core
      ▲
PitayaPro.Tests
```

| Project | Contains |
|---|---|
| `PitayaPro.Core` | Entity classes: `AppUser`, `RefreshToken`, `PasswordResetCode`, `Farm`, `FarmBlock`, `Variety`, `Plant`, `PlantObservation`. Its only package is `Microsoft.Extensions.Identity.Stores`. |
| `PitayaPro.Infrastructure` | `PitayaProIdentityDbContext`, the table mappings (`Data/Configurations`), migrations, the JWT token service, the reset-code service and the email senders |
| `PitayaPro.Api` | Controllers (`Auth`, `Farms`, `FarmBlocks`, `Index`), request/response contracts, and `Program.cs`, which wires up config, auth, CORS, error handling and health checks |
| `PitayaPro.Tests` | xUnit integration tests that run the whole API in memory through `WebApplicationFactory` |

## How login works

1. `POST /api/auth/login` checks the password with ASP.NET Identity. Repeated failures lock the account.
2. On success the API returns:
   - a **JWT access token** (15 minutes) carrying the user id, email and roles;
   - a random **refresh token** (7 days).

   Only a SHA-256 hash of the refresh token is stored, in `RefreshTokens`.
3. The app stores both tokens in secure storage and sends `Authorization: Bearer <access token>` on every request.
4. When a request gets `401`, the app's `ApiClient` calls `POST /api/auth/refresh` once and retries the request.
   - Every refresh issues a new pair and revokes the old refresh token (rotation).
   - If the refresh fails, the app goes back to the login screen.
5. `POST /api/auth/logout` revokes the refresh token. A password reset revokes all of the user's refresh tokens.

Details: [`../api/auth-contract.md`](../api/auth-contract.md).

## Where data lives and who can see it

- Everything is in one PostgreSQL database, managed only by EF Core migrations. See [`../database/schema.md`](../database/schema.md).
- Each farm has one owner (`farms.user_id`).
- Every farm and block query in the controllers filters by the logged-in user's id from the token. Another user's farm or block returns `404`, never `403`.

## Errors

- Validation errors return `400` with an `errors` object listing each field.
- Business errors (duplicate name, not found, wrong reset code and so on) return ProblemDetails. The auth endpoints also return an `errorCode` the app can switch on.
- Unhandled errors return `500`, and a database connection failure returns `503`. A global handler builds both responses, and neither ever includes a stack trace.

## Environments

| Where | API | Database |
|---|---|---|
| Tests (`dotnet test`, CI) | In-process (`WebApplicationFactory`) | EF Core in-memory |
| Local Docker (`docker compose up`) | Container on `localhost:8080`, `Development` environment | In-memory, or the Postgres in `DATABASE_CONNECTION_STRING` |
| Render (`https://pitaya-pro.onrender.com`) | Hosted API used by the mobile app | **Temporary.** Used for testing and the demo only, and to be removed after the demo |

The mobile app's base URL is hardcoded to the Render URL in `lib/core/network/api_config.dart`. That is part of the same temporary test setup.

## Not decided yet

These are open in [`../DISCREPANCIES_TO_CONFIRM.md`](../DISCREPANCIES_TO_CONFIRM.md):
- the long-term hosting once Render is removed;
- whether Postgres comes back into Docker Compose or the team keeps using a shared database;
- how migrations are applied outside the `Development` environment.
