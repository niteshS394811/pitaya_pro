# Progress record

**Last checked:** 13 Oct 2026, against the `dev` branch (latest commit `3f8b78b`, 3 Oct 2026).
**Source:** the code and git history only. Sprint ticket status lives in the sprint
workbooks and isn't repeated here.

## Built and merged into `dev`

| Date | What | Where | By |
|---|---|---|---|
| 15-16 Sep | Repo, README, CONTRIBUTING; backend solution (Api, Core, Infrastructure, Tests); Flutter project; Docker Compose and Dockerfile | PRs #1, #3, #5, #6 | Aseem Neupane |
| 20 Sep | Backend scaffold: Swagger (dev only), JSON logging, `/health`, placeholder test; stub auth endpoints and a protected `/api/index` | PR #7 | Dipesh Wagle |
| 21 Sep | CI workflow: backend build and test, Flutter analyze and test, Docker image build | `.github/workflows/ci.yml` | Aseem Neupane |
| 22-29 Sep | Farm data model and schema: farms, farm blocks, varieties, plants, plant observations | `nitesh/database`, merged through PRs #9-#13 | Nitesh Raj Chaudhary |
| 25 Sep | Real register, login and refresh (ASP.NET Identity, hashed rotating refresh tokens); forgot/reset password with a 6-digit emailed code; SMTP email | PR #8 | Dipesh Wagle |
| 29-30 Sep | Merged the schema into `dev` as one `InitialCreate` migration with `uuid` user ids; Postgres connection string from `.env`; Resend email (Render blocks SMTP) | PRs #9-#13 | Dipesh Wagle |
| 1 Oct | Farms API and Blocks API with ownership checks; `503` when the database is down | PR #15 | Dipesh Wagle |
| 1 Oct | Logout endpoint; account lockout after 5 wrong passwords | PR #16 | Dipesh Wagle |
| 3 Oct | Mobile app connected to the API: register, login, forgot/reset password, secure token storage with auto-refresh, farm list/detail/create/edit/delete, block create/edit/delete | PR #18 | Dipesh Wagle |
| 3 Oct | Mobile app README | `mobile/pitaya_pro/README.md` | Dipesh Wagle |

## Current state in numbers

| Item | Count | Detail |
|---|---|---|
| API endpoints | 18 | 6 auth, 5 farms, 5 blocks, `GET /api/index`, `GET /health` |
| Database tables (app) | 5 farm tables + 2 auth tables | `farms`, `farm_blocks`, `varieties`, `plants`, `plant_observations`; `RefreshTokens`, `PasswordResetCodes` (plus the ASP.NET Identity tables) |
| EF Core migrations | 1 | `20260929140618_InitialCreate` |
| Backend tests | 50, all passing (run 13 Oct 2026) | `ApiSmokeTests` 3, `AuthFlowTests` 24, `FarmFlowTests` 23. All use the in-memory database. |
| Mobile screens | 8 | Login, register, forgot password, reset password, farm list, farm detail (with its blocks), farm form, block form |
| Mobile tests | 0 | There is no `test/` folder yet, so CI skips `flutter test` |

## Not built yet

- No API or screens for varieties, plants or plant observations, even though the tables exist.
- No tables, API or screens for flowering events, fruit results, fertiliser, pruning,
  soil/leaf tests or weather.
- No seed or demo data in the code.
- No Flutter tests.
- Docs that the sprint plans ask for but that don't exist yet: test plan and test report
  (`docs/testing/`), demo script (`docs/demo/`), Definition of Done and PR template
  (`.github/pull_request_template.md`). Of the planned ADRs, only 0001 (EF Core, no FastAPI)
  is written so far.

## Work on other branches (not in `dev`)

- `origin/nitesh/database` has two newer commits (8 Oct 2026): "Change AppUser id from
  string to Guid; regenerate baseline migration" and "Add weather_records,
  flowering_events and fruit_results schema (Sprints 3-4)". They haven't been merged,
  so nothing in these docs describes them.
- `origin/archive/frontend` holds the earlier standalone Flutter app (13 commits by
  dipeshcdu, 17-24 Sep). It has unrelated history and is kept only as a source to copy from.
