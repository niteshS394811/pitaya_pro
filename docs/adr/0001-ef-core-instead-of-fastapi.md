# ADR 0001: One ASP.NET Core API on EF Core, no FastAPI data service

**Status:** Accepted
**Recorded:** 13 Oct 2026
**Replaces:** the Sprint 1 backend split (PP-015)

## Context

The Sprint 1 plan split the backend in two:
- ASP.NET Core would handle users and login, using EF Core.
- An internal Python FastAPI "data service" would own all the farm tables (farms, farm blocks, varieties, plants and every later table), with its own SQLAlchemy/Alembic migrations.

The app would only talk to ASP.NET Core, which would forward farm requests to FastAPI with a shared service key.

That split meant two backends, two migration tools on one database, ownership checks in two places, and an extra network hop that could fail. Meanwhile, Sprint 0 had already built every table in EF Core, and the backend team carried on that way.

## Decision

There is **one backend: the ASP.NET Core API**. It reads and writes every table, both the ASP.NET Identity tables and the farm tables, through **EF Core** on **PostgreSQL**.

- One `DbContext` (`PitayaProIdentityDbContext`) holds the Identity tables, the refresh-token and reset-code tables, and the farm schema.
- EF Core migrations are the only way the schema changes.
- Ownership checks (a user only sees their own farms and blocks) live in the API controllers.

**FastAPI is officially dropped.**

## Consequences

- The request path is **Flutter → ASP.NET Core API → EF Core → PostgreSQL**. See [`../architecture/overview.md`](../architecture/overview.md).
- There's no internal service key, no second service to deploy or health-check, and no migration run order to manage.
- The database enforces the link from `farms.user_id` to users, because both tables live in the same schema under the same tool.
- Sprint tickets built around FastAPI are no longer needed:
  - PP-016 to PP-019 don't apply.
  - PP-021 is done directly on EF Core.
  - The FastAPI parts of PP-034, PP-037 and PP-039 to PP-043, and the FastAPI rows on Presentation Stats, should be removed.
  - The sprint workbooks still need this update (the team will do it separately).
- Rejected alternative: **FastAPI as a separate data service**, for the reasons in Context.
