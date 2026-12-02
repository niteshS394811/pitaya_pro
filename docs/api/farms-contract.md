# Farms & Blocks API - how it works now

These are the endpoints for a user's farms and the blocks inside each farm. They're
the same style as the auth endpoints in [`auth-contract.md`](auth-contract.md): JSON in,
JSON out, and errors come back as ProblemDetails (`title`, `detail`, `status`).

Base URL when running locally with Docker: `http://localhost:8080/api`

## Login is required for everything here

Send the access token from login on every request:

```
Authorization: Bearer <accessToken>
```

- No token, or a bad or expired one -> `401`. Refresh the token and try again
  (see the refresh section in `auth-contract.md`).
- You only ever see **your own** farms. A farm that belongs to someone else gives `404`,
  exactly like a farm that doesn't exist, so nobody can find out which farm ids are in use.
  The same goes for blocks: a block on someone else's farm is a `404`.

## Farms

### The farm object

```json
{
  "farmId": 12,
  "farmName": "Home farm",
  "address": "12 Example Rd, Darwin NT",
  "latitude": -12.4634,
  "longitude": 130.8456,
  "region": "Darwin",
  "climateZone": "Tropical",
  "createdAt": "2026-10-01T09:30:00Z"
}
```

`farmId` is a number. Everything except `farmId`, `farmName` and `createdAt` can be `null`.

### What you send when creating or updating a farm

```json
{
  "farmName": "Home farm",
  "address": "optional",
  "latitude": -12.4634,
  "longitude": 130.8456,
  "region": "optional",
  "climateZone": "optional"
}
```

| Field | Rules |
|---|---|
| `farmName` | Required, up to 200 characters. Must be unique among **your** farms. |
| `address` | Optional, up to 500 characters |
| `latitude` | Optional, between -90 and 90 |
| `longitude` | Optional, between -180 and 180 |
| `region` | Optional, up to 100 characters |
| `climateZone` | Optional, up to 100 characters |

Text is trimmed before it's saved, and a field that's only spaces is saved as `null`.
The duplicate-name check runs on the trimmed name, so `" Home farm "` clashes with
`"Home farm"`. The check is case-sensitive (`"home farm"` is allowed next to `"Home farm"`).
The API accepts latitude without longitude (and the other way round); the mobile app
asks for both together.

### Endpoints

| Method + URL | Success | Errors |
|---|---|---|
| `GET /api/farms` | `200` with a list of your farms, sorted by name (empty list if you have none) | `401` |
| `GET /api/farms/{farmId}` | `200` with the farm | `401`, `404` |
| `POST /api/farms` | `201 Created` with the new farm (and a `Location` header) | `400`, `401`, `409` |
| `PUT /api/farms/{farmId}` | `200` with the updated farm | `400`, `401`, `404`, `409` |
| `DELETE /api/farms/{farmId}` | `204 No Content` | `401`, `404` |

- `400` -> a field breaks the rules above. The `errors` object says which field.
- `404` -> "No farm exists with this id." (also what you get for someone else's farm)
- `409` -> "You already have a farm with this name."

**`PUT` replaces the whole farm.** Send every field you want to keep. An optional field
you leave out is cleared to `null`.

**`DELETE` removes the farm and everything under it**: its blocks, and the plants and
plant observations recorded in those blocks.

## Blocks

A block is one part of a farm (a patch, a row, a greenhouse). Blocks live under a farm,
so every URL has the farm id in it.

### The block object

```json
{
  "blockId": 40,
  "farmId": 12,
  "blockName": "Block A",
  "area": 0.25,
  "latitude": -12.4634,
  "longitude": 130.8456,
  "growingSystem": "Open field",
  "trellisSystem": "Concrete posts",
  "irrigationSystem": "Drip",
  "soilType": "Loam",
  "mulchingType": "Organic",
  "notes": "Planted Jan 2025"
}
```

Everything except `blockId`, `farmId` and `blockName` can be `null`.

### What you send when creating or updating a block

| Field | Rules |
|---|---|
| `blockName` | Required, up to 100 characters. Must be unique **within this farm** (two different farms can both have a "Block A"). |
| `area` | Optional, from 0 up to 99,999,999.99 (stored with 2 decimal places) |
| `latitude` | Optional, between -90 and 90 |
| `longitude` | Optional, between -180 and 180 |
| `growingSystem`, `trellisSystem`, `irrigationSystem`, `soilType`, `mulchingType` | Optional, up to 100 characters each. **Free text**: the API doesn't limit these to a fixed list. |
| `notes` | Optional, no length limit |

Trimming, blank-to-`null` and the duplicate-name check work the same way as for farms.

### Endpoints

| Method + URL | Success | Errors |
|---|---|---|
| `GET /api/farms/{farmId}/blocks` | `200` with the farm's blocks, sorted by name | `401`, `404` |
| `GET /api/farms/{farmId}/blocks/{blockId}` | `200` with the block | `401`, `404` |
| `POST /api/farms/{farmId}/blocks` | `201 Created` with the new block | `400`, `401`, `404`, `409` |
| `PUT /api/farms/{farmId}/blocks/{blockId}` | `200` with the updated block | `400`, `401`, `404`, `409` |
| `DELETE /api/farms/{farmId}/blocks/{blockId}` | `204 No Content` | `401`, `404` |

- `404` has two versions, and the `title` tells you which:
  - "Farm not found" -> the farm doesn't exist or isn't yours;
  - "Block not found" -> the farm is yours, but that block isn't in it.
- `409` -> "This farm already has a block with this name."

`PUT` replaces the whole block, like it does for farms. `DELETE` also removes the plants
and plant observations recorded in that block.

## Good to know

- If the database can't be reached, you get `503` with "The data service is temporarily
  unavailable. Please try again shortly." No stack traces are ever returned.
- Full field definitions are in
  [`FarmContracts.cs`](../../backend/PitayaPro.Api/Contracts/Farms/FarmContracts.cs) and
  [`FarmBlockContracts.cs`](../../backend/PitayaPro.Api/Contracts/Farms/FarmBlockContracts.cs).
  Swagger at `/swagger` (Development only) shows the same thing.
- Plants and plant observations are covered in [`plants-contract.md`](plants-contract.md).
- There are no API endpoints yet for varieties.

## Outlines (`boundary`)

Farm and block requests and responses also have an optional `boundary`: the outline drawn on
the web map, as a GeoJSON Polygon. Rules are in
[`field-records-contract.md`](field-records-contract.md#outlines-on-the-map-farms-and-blocks).
`PUT` replaces every field, so send the saved `boundary` back to keep it.
