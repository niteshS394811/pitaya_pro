# API check (PP-091)

Draft by code reading, 26 Nov 2026. Compares the API on the branch
`dipesh/sprint6-api-fixes` with [`schema.md`](../database/schema.md), the EF Core mappings
and the app's models, repositories and screens. Not yet confirmed with Nitesh or Dipesh
Sedhai.

## Endpoints

Field rules are in the contract files and [`openapi.json`](openapi.json).

| Endpoint | Takes in | Sends back |
|---|---|---|
| `POST /api/auth/register` | email, password, confirmPassword, firstName, lastName, phoneNumber? | userId, email, firstName, lastName |
| `POST /api/auth/login` | email, password | accessToken, accessTokenExpiresAtUtc, refreshToken, refreshTokenExpiresAtUtc |
| `POST /api/auth/refresh` | refreshToken | same as login |
| `POST /api/auth/logout` | refreshToken | message |
| `POST /api/auth/forgot-password` | email | message |
| `POST /api/auth/reset-password` | email, code, newPassword, confirmNewPassword | message |
| `GET /api/index` | token only | the signed-in user's id, email, roles |
| `GET /api/farms` | token only | list of farms |
| `GET /api/farms/{id}` | id | farm |
| `POST /api/farms`, `PUT /api/farms/{id}` | farmName, address?, latitude?, longitude?, region?, climateZone? | farm (these fields plus farmId, createdAt) |
| `DELETE /api/farms/{id}` | id | nothing (204) |
| `GET .../blocks`, `GET .../blocks/{blockId}` | ids | block or list of blocks |
| `POST .../blocks`, `PUT .../blocks/{blockId}` | blockName, area?, latitude?, longitude?, growingSystem?, trellisSystem?, irrigationSystem?, soilType?, mulchingType?, notes? | block (these fields plus blockId, farmId) |
| `DELETE .../blocks/{blockId}` | ids | nothing (204) |
| `GET .../plants` | ids, rowId? | list of plants |
| `POST .../plants` | varietyId?, plantingDate?, status?, notes?, rowId?, positionInRow?, source? | plant (these fields plus plantId, blockId) |
| `GET .../observations` | ids, plantId?, varietyId? | list of observations |
| `POST .../observations` | observationDate, varietyId?, plantId?, stage?, growth?, budCount?, flowerCount?, fruitCount?, notes? | observation (these fields plus observationId, blockId, createdAt) |
| `GET`, `POST`, `PUT`, `DELETE .../rows` | rowLabel, sortOrder?, supportType?, orientationDegrees?, lengthM?, postSpacingM?, rowSpacingM?, notes? | row (these fields plus rowId, blockId) |
| `GET`, `POST`, `PUT`, `DELETE .../pest-observations` | observationDate, pestName, severity, rowId?, plantId?, treatment?, treatmentDate?, notes? (filters: rowId?, plantId?, severity?) | pest observation (these fields plus pestObservationId, blockId, createdAt) |
| `GET`, `POST`, `DELETE /api/farms/{farmId}/tests` | testType, results[], blockId?, rowId?, varietyId?, plantId?, lab details? (filters: testType?, blockId?, rowId?) | test with results, each with a calculated status |
| `GET /health` | nothing | health status (does not check the database) |

`...` means `/api/farms/{farmId}`, and for plants, observations, rows and pest observations
`/api/farms/{farmId}/blocks/{blockId}`. Rows, pest observations and tests are in
[`field-records-contract.md`](field-records-contract.md).

## Fixed in the API (PP-092, to be agreed and reviewed)

| Problem | Fix |
|---|---|
| Listing plants or observations didn't check that the block was in your farm | Both `GET`s now return `404` |
| Long `status` or `source`, position below 1, negative counts, unknown stage or growth weren't validated | `400` |
| A missing `observationDate` wasn't rejected | Required |
| Plants and observations returned plain-text errors | ProblemDetails, like farms and blocks |
| Blank or padded text was saved as sent | Trimmed; blank saved as `null` (`Active` for status) |

## (a) API against the database

Where `schema.md` is out of date, the comparison uses the EF Core mappings.

| Table | Result |
|---|---|
| Users | Register takes email, password, names and phone number. No endpoint sends the phone number back |
| `farms` | All columns are covered. `user_id` comes from the token. The API limits `address` to 500 characters; the column has no limit |
| `farm_blocks` | `orientation_degrees` isn't taken in or sent back (mismatch 4) |
| `plants` | All 9 columns match by name and type |
| `plant_observations` | All 12 columns match by name. `stage` and `growth` differ in type (mismatch 3) |
| `varieties` | No endpoint (mismatch 2) |
| `block_rows` | All columns covered, including the new `support_type` |
| `test_records`, `test_results` | All columns covered. Results' Low/OK/High `status` is calculated, not stored |
| `pest_observations` | All columns covered (new table) |

`schema.md` lacks `plants.row_id`, `position_in_row` and `source`,
`varieties.canonical_variety_id` and `is_unidentified`, `farm_blocks.orientation_degrees`
and the tables added by `AddDataModelV2`. It also still says there is one migration and no
plant or observation API (mismatch 7).

## (b) API against the app

| Area | Result |
|---|---|
| Auth, farms, blocks | Field names and types match. The app doesn't read the register response or call `GET /api/index` |
| Plants | Model field names and types match. The add screen sends `source`, `positionInRow`, `plantingDate`, `status` (always `Active`) and `varietyId` (always 1); it never sends `rowId` or `notes`. It also calls a missing `DELETE` (mismatch 1) |
| Observations | Model field names and types match. The add screen never sends `plantId` or `varietyId` |
| Errors | The app reads `title`, `detail` and `errors`, which is what the API sends |

## Open mismatches to agree

| # | Mismatch | Options | Who | Agreed |
|---|---|---|---|---|
| 1 | The app calls `DELETE .../plants/{plantId}`; the API has no such endpoint | Add it, or remove the button (check D-26) | Wagle, Sedhai | |
| 2 | The app always sends `varietyId: 1`; migrations add no varieties, so adding a plant gets `400` unless variety 1 was added by hand | App stops sending it, or variety data is seeded | Sedhai, Nitesh | |
| 3 | `stage` and `growth` are numbers in the API, text in the database | Keep numbers, or change API and app to text together | Wagle, Sedhai | |
| 4 | `farm_blocks.orientation_degrees` isn't in the API | Record for Sprint 7 | Wagle, Nitesh | |
| 5 | Plants can have a `rowId`, but there is no API to list rows | Rows API added in Sprint 6 after the client confirmed she numbers rows and posts | Wagle, Nitesh | Done (to review) |
| 6 | `/health` is green even if the database is unreachable | Add a database check, or test with a real request | Wagle, Nitesh | |
| 7 | `schema.md` is behind the database | Update it (PP-088) | Nitesh | |
