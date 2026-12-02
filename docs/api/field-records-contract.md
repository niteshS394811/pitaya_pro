# Rows, Pests and Lab Tests API - how it works now

Added in Sprint 6 from the client's answers (Yana, Nov 2026):

- **Rows and posts.** She numbers both the row and the post. Most rows are single posts;
  short trellis rows are planned. Row 1 (the longest, per the irrigation map) is just a
  row with `sortOrder` 1 and its `lengthM`.
- **Pests and disease.** She suggested tracking each one as *Present*, *Concern* or
  *Infestation*, plus the treatment used.
- **Tests.** There's no soil lab report yet, but she'll do basic pH tests in different
  rows to check for variance. She sent a leaf test report, and said **all** results
  matter (calcium and micronutrients too), so the API keeps every result sent.

Login, `401` and `503` work the same way as in [`farms-contract.md`](farms-contract.md).
Errors come back as ProblemDetails (`title`, `detail`, `status`). Text is trimmed, and
blank optional text is saved as `null`.

Ownership works as for plants ([`plants-contract.md`](plants-contract.md)): a farm that
isn't yours is `404` "Farm not found", and a block that isn't in that farm is `404`
"Block not found".

## Rows

A row belongs to a block. The post number is the plant's `positionInRow`; list one
row's plants, post by post, with `GET .../plants?rowId=`.

| Method + URL | Success | Errors |
|---|---|---|
| `GET /api/farms/{farmId}/blocks/{blockId}/rows` | `200` list, sorted by `sortOrder`, then `rowLabel` | `401`, `404` |
| `GET .../rows/{rowId}` | `200` row | `401`, `404` |
| `POST .../rows` | `201 Created` row | `400`, `401`, `404`, `409` |
| `PUT .../rows/{rowId}` | `200` row | `400`, `401`, `404`, `409` |
| `DELETE .../rows/{rowId}` | `204` | `401`, `404` |

Deleting a row keeps its plants, pest observations and tests; their `rowId` becomes `null`.

```json
{
  "rowId": 3,
  "blockId": 40,
  "rowLabel": "Row 1",
  "sortOrder": 1,
  "supportType": "SinglePost",
  "orientationDegrees": null,
  "lengthM": 84.5,
  "postSpacingM": 2.5,
  "rowSpacingM": null,
  "notes": "Longest row"
}
```

| Field | Rules |
|---|---|
| `rowLabel` | **Required**, up to 100 characters, unique in the block (`409` "Row label already in use") |
| `sortOrder` | 0 or more. Missing is saved as 0 |
| `supportType` | `SinglePost` or `Trellis`. Missing is saved as `SinglePost` |
| `orientationDegrees` | 0 to 359.99 (0 = north) |
| `lengthM` | 0 to 999,999.99 |
| `postSpacingM`, `rowSpacingM` | 0 to 9,999.99 |
| `notes` | No length limit |
| `startLatitude`, `startLongitude`, `endLatitude`, `endLongitude` | The row's line on the map, from post 1 to the far end. All four or none (`400` otherwise). When set and `lengthM` or `orientationDegrees` is left out, the API works it out from the line |

`PUT` replaces every field, so send the whole row (including the line, or it's removed).

## Outlines on the map (farms and blocks)

Farms and blocks take an optional `boundary`: the outline drawn on the web map, as a
GeoJSON Polygon. It's in the farm and block objects of
[`farms-contract.md`](farms-contract.md) (request and response).

```json
"boundary": {
  "type": "Polygon",
  "coordinates": [[[130.84, -12.46], [130.841, -12.46], [130.841, -12.459], [130.84, -12.46]]]
}
```

| Rule | |
|---|---|
| `type` | Must be `Polygon` |
| `coordinates` | Exactly one ring (no holes) of 4 to 2,000 `[longitude, latitude]` positions, closed (last = first) |
| Ranges | Longitude -180..180, latitude -90..90 |
| `null` or missing | No outline. `PUT` without it removes the outline |

Stored as `jsonb` in `farms.boundary_geojson` and `farm_blocks.boundary_geojson`.

## Pest and disease observations

| Method + URL | Success | Errors |
|---|---|---|
| `GET /api/farms/{farmId}/blocks/{blockId}/pest-observations` | `200` list, newest first. Optional filters: `?rowId=`, `?plantId=`, `?severity=` | `401`, `404` |
| `GET .../pest-observations/{pestObservationId}` | `200` observation | `401`, `404` |
| `POST .../pest-observations` | `201 Created` observation | `400`, `401`, `404` |
| `PUT .../pest-observations/{pestObservationId}` | `200` observation (e.g. to add the treatment later) | `400`, `401`, `404` |
| `DELETE .../pest-observations/{pestObservationId}` | `204` | `401`, `404` |

```json
{
  "pestObservationId": 12,
  "blockId": 40,
  "rowId": 3,
  "plantId": 7,
  "observationDate": "2026-11-27",
  "pestName": "Stink bug",
  "severity": "Concern",
  "treatment": "Neem oil spray",
  "treatmentDate": "2026-11-28",
  "notes": null,
  "createdAt": "2026-11-27T07:10:00Z"
}
```

| Field | Rules |
|---|---|
| `observationDate` | **Required**, `yyyy-MM-dd` |
| `pestName` | **Required**, up to 100 characters. Any text; the client's usual ones are *Stink bug*, *Mango flower beetle*, *Sugar cane grub*, *Birds and bats*, *Cochineal* (`KnownPests` in `PitayaPro.Core/PestsDisease/PestObservation.cs`) |
| `severity` | **Required**: `Present`, `Concern` or `Infestation` (text, not a number) |
| `rowId` | Optional, must be a row in this block |
| `plantId` | Optional, must be a plant in this block. If `rowId` is left out, the plant's row is saved. If both are sent and the plant is in another row: `400` |
| `treatment` | Optional, no length limit |
| `treatmentDate` | Optional, `yyyy-MM-dd` |
| `notes` | Optional, no length limit |

`PUT` takes the same body and replaces every field.

## Soil and leaf tests

Tests belong to the farm, and can point at a block, a row, a variety or a plant. A test is
the header (lab, dates, sample) plus a list of results, one per analyte.

| Method + URL | Success | Errors |
|---|---|---|
| `GET /api/farms/{farmId}/tests` | `200` list with results, newest sample first. Optional filters: `?testType=` (`SOIL`/`LEAF`, any case), `?blockId=`, `?rowId=` | `401`, `404` |
| `GET .../tests/{testId}` | `200` test with results | `401`, `404` |
| `POST .../tests` | `201 Created` test with results | `400`, `401`, `404` |
| `DELETE .../tests/{testId}` | `204` | `401`, `404` |

There's no update: to fix a test, delete it and enter it again.

A row-by-row pH check needs only this:

```json
{
  "testType": "SOIL",
  "rowId": 3,
  "sampleDate": "2026-11-27",
  "results": [ { "analyteCode": "pH_water", "value": 6.2, "unit": "pH" } ]
}
```

A leaf report sends the lab details and every result on the report:

```json
{
  "testType": "LEAF",
  "blockId": 40,
  "sampleLabel": "Jungle Jim",
  "plantPart": "Leaves",
  "labName": "Eurofins APAL",
  "labFileNo": "12345",
  "analysisPackage": "Full (PT-1)",
  "sampleDate": "2026-10-01",
  "resultDate": "2026-10-09",
  "cropStage": "Vegetative",
  "results": [
    { "analyteCode": "N",  "value": 1.2, "unit": "%",     "rangeMin": 1.5, "rangeMax": 2.5 },
    { "analyteCode": "Ca", "value": 2.0, "unit": "%",     "rangeMin": 1.0, "rangeMax": 3.0 },
    { "analyteCode": "Zn", "value": 80,  "unit": "mg/kg", "rangeMin": 20,  "rangeMax": 60 }
  ]
}
```

| Header field | Rules |
|---|---|
| `testType` | **Required**: `SOIL` or `LEAF` |
| `blockId` | Optional, must be a block on this farm |
| `rowId` | Optional, must be a row on this farm, and in `blockId` if that's sent. When `blockId` is left out, it's filled in from the row |
| `plantId` | Optional, must be a plant on this farm, and in the block if one is known. Fills in `blockId` the same way |
| `varietyId` | Optional, must be an existing variety |
| `sampleLabel`, `labName` | Up to 200 characters |
| `plantPart`, `labFileNo`, `analysisPackage`, `cropStage` | Up to 50 characters |
| `sampleDate`, `dateReceived`, `resultDate` | `yyyy-MM-dd` |
| `latitude`, `longitude` | -90..90, -180..180 |
| `reportUrl`, `notes` | No length limit |
| `results` | **Required**, at least one |

| Result field | Rules |
|---|---|
| `analyteCode` | **Required**, up to 20 characters, once per test (case-insensitive). Any code; the usual ones are N, P, K, S, Ca, Mg, Na, Fe, Mn, Zn, Cu, Co, B, Mo, Cl, Se, pH_water, pH_CaCl2, EC, OrganicMatter, CEC |
| `value` | **Required** |
| `unit` | **Required**, up to 15 characters (`%`, `ppm`, `mg/kg`, `dS/m`, `pH`) |
| `rangeMin`, `rangeMax` | Optional: the lab's desirable range. `rangeMin` can't be above `rangeMax` |

Each result in the response also has `resultId` and `status`:

| `status` | When |
|---|---|
| `Low` | `value` is below `rangeMin` |
| `High` | `value` is above `rangeMax` |
| `OK` | inside the range (an open end counts as no limit) |
| `null` | no range was sent |

`status` is calculated each time and not stored. Results come back in the order they were sent.

## Errors

- `400` for a field that breaks a rule above: the `errors` object says which field.
- `400` "Invalid request" for a row, plant, block or variety that isn't where it should be,
  a repeated analyte, or `rangeMin` above `rangeMax`. `detail` says which one.
