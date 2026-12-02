# Pitaya Pro docs

| Doc | What's in it |
|---|---|
| [`api/auth-contract.md`](api/auth-contract.md) | Register, login, refresh, logout, lockout, forgot/reset password, `GET /api/index` |
| [`api/farms-contract.md`](api/farms-contract.md) | Farms and blocks endpoints, fields, validation and errors |
| [`api/plants-contract.md`](api/plants-contract.md) | Plants and plant observations endpoints, fields, validation and errors |
| [`api/field-records-contract.md`](api/field-records-contract.md) | Rows (posts, trellis), pest and disease observations, soil/leaf tests |
| [`api/api-check.md`](api/api-check.md) | PP-091: every endpoint's inputs and outputs, and the mismatches between layers |
| [`decisions/`](decisions/) | Decision notes |
| [`database/schema.md`](database/schema.md) | Every table, its columns and rules, delete behaviour, and how migrations run |
| [`architecture/overview.md`](architecture/overview.md) | How the app, API and database fit together: stack, projects, login flow, environments |
| [`adr/`](adr/) | Architecture decision records. [0001](adr/0001-ef-core-instead-of-fastapi.md): one ASP.NET Core API on EF Core, no FastAPI |
| [`progress.md`](progress.md) | What has been built and merged into `dev`, by date and PR, and what isn't built yet |
| [`DISCREPANCIES_TO_CONFIRM.md`](DISCREPANCIES_TO_CONFIRM.md) | Places where the code, the sprint plans and the older docs disagree. Waiting on the team to confirm which is right. |

Also see the root [`README.md`](../README.md) (setup, configuration, tests, CI) and
[`mobile/pitaya_pro/README.md`](../mobile/pitaya_pro/README.md) (running the Flutter app).

These docs describe the code on the `dev` branch. When the code changes, update the doc
in the same PR.
