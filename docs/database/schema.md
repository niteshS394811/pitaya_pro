# Database schema (as built on `dev`)

This describes the tables the code creates today. It was written from the EF Core
mappings in [`backend/PitayaPro.Infrastructure/Data/Configurations/`](../../backend/PitayaPro.Infrastructure/Data/Configurations/)
and the only migration, `20260929140618_InitialCreate`. If they change, this file needs
updating too.

The database is PostgreSQL, accessed through EF Core (Npgsql). Everything lives in one
`DbContext`, `PitayaProIdentityDbContext`, which also holds the ASP.NET Identity tables.

## Overview

```
AspNetUsers (uuid id)
 ├── RefreshTokens          (cascade on user delete)
 ├── PasswordResetCodes     (cascade, at most one per user)
 └── farms                  (cascade)
      └── farm_blocks       (cascade)
           ├── plants                (cascade)  ── varieties (restrict)
           └── plant_observations    (cascade)  ── varieties (restrict)
                                                ── plants    (set null)
varieties   shared list, not owned by any user or farm
```

Deleting a user deletes their farms, and from there their blocks, plants and
observations. Varieties are never deleted by a cascade.

## Tables

### Identity and login

| Table | What it holds | Notes |
|---|---|---|
| `AspNetUsers` | One row per account | Standard ASP.NET Identity columns, plus `FirstName` and `LastName` (required, up to 100 characters) and `CreatedAtUtc`. The key `Id` is a `uuid`. |
| `AspNetRoles`, `AspNetUserRoles`, `AspNetUserClaims`, `AspNetRoleClaims`, `AspNetUserLogins`, `AspNetUserTokens` | Standard ASP.NET Identity tables | Created by Identity. No roles are created or assigned by the app yet. |
| `RefreshTokens` | Every refresh token issued | Only a SHA-256 hash of the token is stored (`TokenHash`, unique). `RevokedAtUtc` is set on logout, on refresh (rotation) and on password reset. `ReplacedByTokenHash` points at the token that replaced it. |
| `PasswordResetCodes` | The current forgot-password code | Unique on `UserId`, so at most one code per user. The 6-digit code is stored hashed with Identity's password hasher. Tracks `ExpiresAtUtc` and `FailedAttempts`. |

### Farm data

Farm tables use snake_case names.

#### `farms`

| Column | Type | Rules |
|---|---|---|
| `farm_id` | `bigint`, generated | Primary key |
| `user_id` | `uuid` | Required. FK to `AspNetUsers.Id`, cascade delete |
| `farm_name` | `varchar(200)` | Required |
| `address` | `text` | |
| `latitude`, `longitude` | `numeric(9,6)` | CHECK: -90..90 and -180..180 when set |
| `region`, `climate_zone` | `varchar(100)` | |
| `created_at` | `timestamptz` | Defaults to `now()` |

Unique index `ux_farms_user_id_farm_name` on (`user_id`, `farm_name`): one user can't have
two farms with the same name. Each farm has exactly one owner (`user_id`); there is no
table for sharing a farm between users.

#### `farm_blocks`

| Column | Type | Rules |
|---|---|---|
| `block_id` | `bigint`, generated | Primary key |
| `farm_id` | `bigint` | Required. FK to `farms`, cascade delete |
| `block_name` | `varchar(100)` | Required |
| `area` | `numeric(10,2)` | CHECK: `>= 0` when set |
| `latitude`, `longitude` | `numeric(9,6)` | Same range checks as `farms` |
| `growing_system`, `trellis_system`, `irrigation_system`, `soil_type`, `mulching_type` | `varchar(100)` | Free text, no fixed list in the database |
| `notes` | `text` | |

Unique index `ux_farm_blocks_farm_id_block_name` on (`farm_id`, `block_name`). A block
stores a single point (latitude/longitude), not an outline.

#### `varieties`

| Column | Type | Rules |
|---|---|---|
| `variety_id` | `bigint`, generated | Primary key |
| `variety_name` | `varchar(150)` | Required, unique (`ux_varieties_variety_name`) |
| `description` | `text` | |

Shared reference data: not tied to a user or farm. A variety that is still used by a
plant or an observation can't be deleted.

#### `plants`

| Column | Type | Rules |
|---|---|---|
| `plant_id` | `bigint`, generated | Primary key |
| `block_id` | `bigint` | Required. FK to `farm_blocks`, cascade delete |
| `variety_id` | `bigint` | Optional. FK to `varieties`, restrict delete |
| `planting_date` | `date` | |
| `status` | `varchar(50)` | Required, defaults to `'Active'` |
| `notes` | `text` | |

#### `plant_observations`

One row is one dated observation for a block, optionally for one variety and optionally
for one plant. The code comments describe it as one row of the client's dragon fruit
tracker spreadsheet (date, location, variety, stage, growth and counts).

| Column | Type | Rules |
|---|---|---|
| `observation_id` | `bigint`, generated | Primary key |
| `block_id` | `bigint` | Required. FK to `farm_blocks`, cascade delete |
| `variety_id` | `bigint` | Optional. FK to `varieties`, restrict delete |
| `plant_id` | `bigint` | Optional. FK to `plants`, **set null** on delete, so observations survive when a plant is removed |
| `observation_date` | `date` | Required |
| `stage` | `varchar(50)` | CHECK: one of `Bud`, `Flower`, `Fruit`, `Harvested`, `None` (or null) |
| `growth` | `varchar(50)` | CHECK: one of `Min`, `Normal`, `Excessive` (or null) |
| `bud_count`, `flower_count`, `fruit_count` | `integer` | CHECK: `>= 0` when set |
| `notes` | `text` | |
| `created_at` | `timestamptz` | Defaults to `now()` |

Index `ix_plant_observations_block_id_observation_date` on (`block_id`, `observation_date`).

`stage` and `growth` are C# enums (`ObservationStage`, `GrowthLevel` in
`PitayaPro.Core/Farms/PlantObservation.cs`) stored as their names.

## Added by `AddRowsPestsAndRowTests` (Sprint 6)

From the client's answers on rows/posts, pests and tests. The rest of this file predates
`AddDataModelV2` (see mismatch 7 in [`../api/api-check.md`](../api/api-check.md)).

- `block_rows.support_type` `varchar(20)`, required, default `'SinglePost'`.
  CHECK `ck_block_rows_support_type`: `SinglePost` or `Trellis`.
- `test_records.row_id` `bigint`, optional. FK to `block_rows`, **set null** on delete.
  Index `ix_test_records_row_id`. Lets pH be tested row by row.
- New table `pest_observations`:

| Column | Type | Rules |
|---|---|---|
| `pest_observation_id` | `bigint`, generated | Primary key |
| `block_id` | `bigint` | Required. FK to `farm_blocks`, cascade delete |
| `row_id` | `bigint` | Optional. FK to `block_rows`, set null on delete |
| `plant_id` | `bigint` | Optional. FK to `plants`, set null on delete |
| `observation_date` | `date` | Required |
| `pest_name` | `varchar(100)` | Required, free text |
| `severity` | `varchar(20)` | Required. CHECK: `Present`, `Concern` or `Infestation` |
| `treatment` | `text` | |
| `treatment_date` | `date` | |
| `notes` | `text` | |
| `created_at` | `timestamptz` | Defaults to `now()` |

Indexes: (`block_id`, `observation_date`), `row_id`, `plant_id`.

## Added by `AddMapGeometry` (Sprint 6)

For drawing on the web map:

- `farms.boundary_geojson` and `farm_blocks.boundary_geojson`: `jsonb`, optional. The outline
  as a GeoJSON Polygon (validated by the API).
- `block_rows.start_latitude`, `start_longitude`, `end_latitude`, `end_longitude`:
  `numeric(9,6)`, optional. CHECK `ck_block_rows_line`: all four or none, in range.

## What isn't in the database yet

- **No seed data.** A fresh database has no varieties, users or farms.
- **No API for varieties, plants or plant observations.** The tables exist, but only
  farms and blocks have endpoints (see [`../api/farms-contract.md`](../api/farms-contract.md)).
- The `DbContext` has commented-out placeholders for later tables (`WeatherRecords`,
  `FloweringEvents`, `FruitResults`). They are not in the `dev` migration.

## Migrations

There is one migration, `InitialCreate`, in
`backend/PitayaPro.Infrastructure/Data/Migrations/`.

**When it runs on its own.** At startup, if a connection string is set **and** the API is
running in the `Development` environment, the API applies any pending migrations itself
(`Database.Migrate()`). Docker Compose runs in `Development`, so a local Postgres is
migrated automatically. In any other environment nothing is migrated automatically,
so it has to be done by hand (below).

**With no connection string**, the API uses an EF Core in-memory database instead. It
builds the tables directly (no migrations), and everything is lost when the API stops.
The backend tests use this.

**Adding a migration** (needs the `dotnet-ef` tool: `dotnet tool install --global dotnet-ef`).
Run from `backend/`:

```bash
dotnet ef migrations add <Name> --project PitayaPro.Infrastructure --startup-project PitayaPro.Api --output-dir Data/Migrations
```

`migrations add` doesn't connect to a database. `PitayaProDesignTimeFactory` makes sure
it always generates Postgres SQL, even though the API would fall back to in-memory at runtime.

**Applying migrations to a real database** (`database update`, `migrations script`) needs
the connection string in an environment variable first:

```bash
export ConnectionStrings__DefaultConnection="Host=...;Port=5432;Database=...;Username=...;Password=..."
dotnet ef database update --project PitayaPro.Infrastructure --startup-project PitayaPro.Api
```
