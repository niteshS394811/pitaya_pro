# Discrepancies to confirm

**Date:** 13 Oct 2026
**Compared:** the code on `dev` (`3f8b78b`) against the sprint workbooks
(`Pitaya_Pro_Sprint_0.xlsx`, `_1.xlsx`, `_2+3.xlsx`), the notes in `RINA/Sprint/*.md`,
`RINA/Pitaya Docs/Setup Documentation.md`, and the docs in this repo.

**Why this file exists:** none of the points below were written into the docs, because the
code and the plans disagree and it isn't clear which is right. Each item ends with a
question. Once you answer, the agreed version goes into the docs (and an ADR where it's
a decision). Items marked ✅ have been answered and are now in the docs.

---

## A. Architecture and stack

### A1. FastAPI data service ✅ Resolved
- **Plans say:** Sprint 1's goal is "Flutter → ASP.NET Core → FastAPI → PostgreSQL". It's in PP-015 to PP-019 and PP-021. Sprint 2+3 still assumes it: the Overview ("FastAPI data service" done), PP-034, PP-037, PP-039 (architecture slide), PP-040 (README covers FastAPI), PP-041, PP-042, PP-043 ("which tool owns each table"), and the FastAPI rows on Presentation Stats.
- **Code says:** there is no FastAPI and no Python anywhere. ASP.NET Core reads and writes every table directly through EF Core. The Sprint 1 remark on PP-015 says "We are using EF Core not Fast API. Confirmed by Backend Team Member."
- **✅ Resolved (13 Oct):** FastAPI is officially dropped; the backend is ASP.NET Core on EF Core. Recorded in [ADR 0001](adr/0001-ef-core-instead-of-fastapi.md) and [`architecture/overview.md`](architecture/overview.md). The team will update the sprint workbooks later.

### A2. .NET version ✅ Resolved
- **Plans say:** PP-002 lists the **.NET 8** SDK as a prerequisite.
- **Code says:** every `.csproj` targets `net10.0`, CI installs `10.0.x`, and the Dockerfile uses the `10.0` images. `Setup Documentation.md` also says ASP.NET Core 10.
- **✅ Resolved (13 Oct):** what the code uses is the real version: .NET 10, the same for everyone through the Docker image. The README now says .NET 10. (Sprint 0 Risk 8 and PP-002 still need updating in the workbook.)

### A3. Backend project and solution names ✅ Resolved
- **Plans say:** PP-006 and PP-008 name the projects `PitayaPro.Domain` and `PitayaPro.Api.Tests`. `Setup Documentation.md` names the solution `PitayaPro.sln`.
- **Code says:** `PitayaPro.Core`, `PitayaPro.Tests`, and `PitayaPro.slnx`.
- **✅ Resolved (13 Oct):** the names in the code (`PitayaPro.Core`, `PitayaPro.Tests`, `PitayaPro.slnx`) are the real ones. Only the ticket text needs updating.

### A4. Mobile app stack and folder structure ✅ Mostly resolved
- **Plans say:** PP-010 calls for Riverpod, **Dio, Drift, go_router and flutter_dotenv**, with folders `core/{config,network,storage,theme,router}`, `features/{auth,farm,flowering,fertilising,tests_lab}/{data,domain,presentation}` and `shared/widgets`. PP-011 asks for a Drift database shell. PP-024 asks for a Dio interceptor. `Setup Documentation.md` describes `farms`, `activities` and `crop_lifecycle` features split into `screens/widgets/models/services`. `Frontend_Merge_Plan.md` says to add `dio`.
- **Code says:** Riverpod, go_router, **`http`** (not Dio) and flutter_secure_storage. No Drift, no flutter_dotenv. Features are `auth` and `farms`, each with `data/` and `presentation/` (no `domain/`). Token refresh is done inside `ApiClient`, not an interceptor.
- **✅ Resolved (13 Oct):** the stack in the code is the real one. **Still open:** is offline storage (Drift) in scope for later, or dropped?

### A5. Mobile API base URL ✅ Resolved
- **Plans say:** PP-010 AC 4: "Base URL configurable per environment, not hardcoded". The merge plan says to read it from `--dart-define=API_BASE_URL=...`.
- **Code says:** it's a hardcoded constant, `https://pitaya-pro.onrender.com`, in `lib/core/network/api_config.dart`. The mobile README tells people to edit that file.
- **✅ Resolved (13 Oct):** the hardcoded Render URL is a temporary setup for testing and the demo, and will be removed after the demo. Noted in the mobile README and the architecture doc.

### A6. Hosting ⚠️ Partly resolved
- **Plans say:** Sprint 0 Risk 4 (Azure App Service cost) is Open. PP-004 asks for an Azure hosting ADR "pending cost confirmation". PP-004 also lists Hangfire, OpenWeatherMap and Azure Blob Storage as stack decisions.
- **Code says:** the API is deployed on **Render** (`pitaya-pro.onrender.com`; the Resend email sender exists because "Render blocks SMTP"). There is nothing for Azure, Hangfire, OpenWeatherMap or Blob Storage.
- **⚠️ Partly resolved (13 Oct):** Render is temporary (testing and the demo only) and will be removed afterwards. **Still open:** where does the API run long term (Azure, per Risk 4, or something else)? Are Hangfire, OpenWeatherMap and Azure Blob still planned?

---

## B. Infrastructure and process

### B1. Postgres in Docker Compose
- **Plans say:** PP-002 (marked Done): Compose runs Postgres 16 and pgAdmin with a named volume. `Setup Documentation.md`: Compose runs Postgres 15 and the API. `Frontend_Merge_Plan.md` task B1: put Postgres 16 back.
- **Code says:** Compose runs **only the API**. With no connection string it uses an in-memory database; otherwise it uses whatever `DATABASE_CONNECTION_STRING` points to (`.env.example` says "ask a teammate for the real shared connection details"). The README now describes this.
- **⏳ Pending:** checking with the database team member. Is a shared hosted database the plan, or should Postgres come back into Compose?

### B2. `.env.example` and Compose settings
- **Plans say:** PP-002 wants `.env.example` to have placeholders for the JWT signing key, OpenWeatherMap key and Azure Blob connection.
- **Code says:** `.env.example` has only email (SMTP) and database settings. Compose doesn't pass `Jwt__Key`, `Resend__*` or `Cors__*` through. Local runs work only because `appsettings.Development.json` has a committed dev JWT key. Any non-Development deploy must set `Jwt__Key` itself.
- **Confirm:** should `.env.example` and `docker-compose.yml` get `JWT_KEY` and `RESEND_*` entries? (That's a config change, so I haven't made it.)

### B3. CI
- **Plans say:** PP-003: two workflows (`ci-backend.yml`, `ci-mobile.yml`) that run only on PRs touching their folder, set as required checks. The PP-003 remark says "CI/CD pipeline for main has been deployed". `Frontend_Merge_Issues.md` #18: add `staging` to CI.
- **Code says:** one `ci.yml` with three jobs, no path filters, triggered on `main` and `dev` only. `origin/main` still has only the README and CONTRIBUTING, so CI has never run on `main`. There's no deploy (CD) step.
- **Confirm:** is one workflow fine? Are the checks set as required in GitHub? Now that `staging` is confirmed as the tester's branch (B4), CI should probably run on it too. Adding `staging` to the triggers in `ci.yml` is a one-line change. Shall I make it?

### B4. Branches and merge style ✅ Mostly resolved
- **Plans/docs say:** PP-001: `main` and `develop` branches, branch names `feature/PP-123-short-name`. `CONTRIBUTING.md`: open PRs **against `main`** and use **"Squash and merge"**, with names like `feature/user-authentication`.
- **Code/history says:** work goes into **`dev`**, then `staging`. PRs #7 to #18 all target `dev`, and they were merged with **merge commits**, not squashed. Branch names don't include ticket ids (`feature/merge-guid-keys`, `nitesh/database`, `integration/merge-nitesh-database`).
- **✅ Resolved (13 Oct):** everything goes into `dev` first. When it runs fine it moves to `staging`, the tester tests it, and once it's confirmed working it moves to `main` with someone's approval. `CONTRIBUTING.md` has been rewritten to match. **Still open:** (a) squash or merge commits? I removed the "Squash and merge" line because history uses merge commits. (b) Should branch names include the ticket id (`feature/PP-123-...`)? `CONTRIBUTING.md` keeps the existing prefixes without ids.

### B5. Branch protection
- **Docs say:** `Setup Documentation.md`: rulesets on `main` block direct pushes and require reviews. The PP-001 remark says branch rules couldn't be set in the org repo.
- **History says:** the CI workflow (`0f8162f`, 21 Sep) was committed straight to a branch without a PR.
- **Confirm:** is branch protection active on `ANeupane30/Pitaya-Pro`, and on which branches?

### B6. Migrations on the deployed API
- **Code says:** migrations only run on startup in the `Development` environment. Outside Development nothing migrates the database.
- **Not documented anywhere:** how the Render deployment (or the shared database) gets its migrations. Is it running in Development, or is `dotnet ef database update` run by hand?
- **Confirm:** how are migrations applied to the shared/deployed database today?

---

## C. Database

### C1. Table list vs the ERD
- **Plans say:** the ERD has 14 tables (users, farms, farm_blocks, varieties, plants, flowering_events, fruit_results, fertiliser_products, fertiliser_applications, pruning_records, soil_tests, test_records, leaf_tests, weather_records). Sprint 2+3 says "No schema changes".
- **Code says:** `dev` has farms, farm_blocks, varieties, plants and **`plant_observations`, which isn't in the ERD**. The unmerged `origin/nitesh/database` branch (8 Oct) adds weather_records, flowering_events and fruit_results.
- **Confirm:** is `plant_observations` replacing `flowering_events`, or will both exist? Is the 14-table ERD still the target?

### C2. The PP-005 ERD questions
- **Plans say:** PP-005 is Done, but every Risks sheet still lists the three questions as Open, and the answers were never written down (PP-027).
- **Code says:** (1) observations are at **block level** with an optional plant link (`plant_observations.plant_id` is nullable); (2) each farm has **exactly one owner** (`farms.user_id`), with no way to share a farm. Question (3), 13 vs 14 tables, see C1.
- **Confirm:** are these the agreed answers? If so I'll record them in an ADR.

### C3. Seed data
- **Plans say:** PP-007 is Done and includes a seed (the 4 varieties, a demo farm, two blocks), though its remark says the idempotent seed is still to do. PP-029 plans demo data.
- **Code says:** there is no seed in the code. A fresh database is empty.
- **Confirm:** is the seed still planned (PP-007 or PP-029)?

### C4. `backend/sql/sprint2_verify.sql` doesn't work with the current schema
- It inserts a user with `"Id" = 'demo'` and farms with `user_id = 'demo'`. Those columns are `uuid` on `dev`, so the script fails on its first insert.
- Its run command uses a container `pitaya-postgres` and a user `pitaya_admin`. Neither exists in `docker-compose.yml`.
- **Confirm:** should it be fixed (use a real uuid) or deleted? I haven't changed it.

### C5. Unmerged work on `origin/nitesh/database`
- Two commits from 8 Oct: "Change AppUser id from string to Guid; **regenerate baseline migration**" and "Add weather_records, flowering_events and fruit_results schema".
- `dev` already uses `uuid` user ids. Regenerating the baseline migration would clash with `dev`'s `InitialCreate`, which may already be applied to the shared database.
- **Confirm:** is this branch going to be merged? If so, the new tables should come as a new migration on top of `InitialCreate`, not a regenerated one.

---

## D. Sprint status vs the code

### D1. What's done
The sheets disagree with each other: Sprint 2+3 says all of Sprint 0 and Sprint 1 is done (14/14, 13/13, no carry-over), but the Sprint 1 sheet has every ticket as To Do. Here's what the code shows:

| Ticket | In the code? |
|---|---|
| PP-020 real login, refresh, logout, lockout | Yes (PRs #8, #16) |
| PP-021 Farms API | Yes, but straight on EF Core, not through FastAPI (PR #15) |
| PP-022 Blocks API | Yes (PR #15) |
| PP-023 login/register screens | Yes (PR #18). No widget tests (AC 5). Can't check "matches Figma" from code. |
| PP-024 secure token storage + auto-refresh | Yes, with `http` rather than Dio (PR #18) |
| PP-025 farm list + create farm | Yes, plus edit and delete (PR #18) |
| PP-033 (Sprint 2+3) block list + add block | Yes, plus edit and delete (PR #18) |
| Forgot/reset password, backend and app | Yes, but **no ticket** for it |
| PP-016 to PP-019 (FastAPI) | No, see A1 |
| PP-004 ADRs, PP-013 test template, PP-014 PR template/DoD, PP-026 test cases | Nothing in the repo (`docs/adr/`, `docs/testing/`, `.github/pull_request_template.md` don't exist) |
| PP-007 seed | No, see C3 |
| PP-011 Drift shell, screen-to-route map | No |

- **Confirm:** the real status of each ticket, so the sheets can be corrected. I haven't edited the sheets.

### D2. Sprint 2+3 dates
- The header says 2 Oct to 15 Oct with the presentation on **13 Oct**. The Key Dates, Timeline, Risks and Legend sheets say 25 Jan to 8 Feb 2027. `Frontend_Merge_Plan.md` says the client demo is **Wed 14 Oct**.
- **Confirm:** which date is the demo, and is 8 Feb 2027 the final deadline?

### D3. Frontend merge plan vs what was built
- **Plan says (`Frontend_Merge_Plan.md`):** copy the demo slice from `archive/frontend` by hand: home screen, farm dashboard, weather card, bottom nav with "In development" tabs for flowering/inputs/insights, a `/farms/create` route, new tickets PP-047 and PP-048, and a `Co-authored-by: dipeshcdu` trailer to credit the original work.
- **Code says:** PR #18 added a different, smaller app: login, register, forgot/reset password, farm list, farm detail with blocks, and farm/block forms. There's no home screen, dashboard, weather card, bottom nav or "In development" screen. Routes are under `/farms`. None of the commits has a `Co-authored-by` trailer.
- **Confirm:** was the merge plan replaced by this approach? Does any of the archive code still need to come across for the demo? Should Dipesh Sedhai's archived work be credited somewhere (for example in `progress.md`)?

---

## E. Out-of-date comments in the code

The code is right in each case, and only the comment is out of date. I haven't touched code.

| File | Comment | Actually |
|---|---|---|
| `backend/PitayaPro.Api/Program.cs:44-46` | in-memory is "what runs today"; "PP-006 extends this DbContext with the farm schema once PP-005's ERD questions land" | Postgres is used whenever a connection string is set, and the farm schema is already in the DbContext |
| `backend/PitayaPro.Api/Program.cs:255-257` | "PP-007 introduces real EF migrations; until then..." | The `InitialCreate` migration exists and is applied by `Migrate()` |
| `backend/PitayaPro.Core/Farms/Farm.cs:7` | "FK to AspNetUsers.Id (text)" | The column is `uuid` |
| `backend/PitayaPro.Core/Identity/AppUser.cs:6-8` | "expect farm-related fields (e.g. FarmId) to be added" | Farms point at users through `farms.user_id`. Users have no farm field. |
| `backend/PitayaPro.Infrastructure/Data/PitayaProIdentityDbContext.cs:25` | "Sprint 2 (uncomment when you copy in the sprint2 files)" | Those lines are already active |
| `backend/PitayaPro.Infrastructure/Email/LoggingEmailSender.cs:5` | "No SMTP set up yet" | SMTP and Resend senders both exist. This one is only the fallback. |

- **Confirm:** OK to fix these comments in a small cleanup PR?

---

## F. Sprint notes that are out of date (FYI, no decision needed)

These are in the 3 Oct reports in `RINA/Sprint/`. The code has moved on since:
- `Backend_Information.md` says the mobile app is the "Hello World" template. It has been a working app since PR #18 (3 Oct).
- `Backend_Information.md` counts 47 backend tests. There are now 50, all passing (13 Oct).
- `Backend_Information.md` says `backend/TestResults/` should be gitignored. It already is (`backend/.gitignore`, `[Tt]est[Rr]esult*/`).
- `Frontend_Information.md` says no screen calls the ASP.NET backend and the app uses Supabase. The app in `mobile/pitaya_pro` uses only the ASP.NET API, and has no Supabase.
- `Frontend_Merge_Plan.md` says the app has no forgot-password screen. It now has one.
