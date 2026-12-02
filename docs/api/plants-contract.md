# Plants & Observations API - how it works now

Plants and plant observations live under a block, so every URL has the farm id and the
block id in it. Login, `401` and `503` work the same way as in
[`farms-contract.md`](farms-contract.md). Errors come back as ProblemDetails
(`title`, `detail`, `status`).

## Who can see what

Both ids are checked. The farm must be yours **and** the block must be in that farm.

| Case | Result |
|---|---|
| The farm doesn't exist or isn't yours | `404` "Farm not found" |
| The farm is yours, but the block isn't in it | `404` "Block not found" |

## Plants

| Method + URL | Success | Errors |
|---|---|---|
| `GET /api/farms/{farmId}/blocks/{blockId}/plants` | `200` with a list, sorted by `positionInRow` (the post number), then `plantId`. Optional filter: `?rowId=` | `401`, `404` |
| `POST /api/farms/{farmId}/blocks/{blockId}/plants` | `201 Created` with the new plant | `400`, `401`, `404` |

There is no endpoint to get, update or delete one plant.

### The plant object

```json
{
  "plantId": 7,
  "blockId": 40,
  "varietyId": null,
  "plantingDate": "2026-11-26",
  "status": "Active",
  "notes": null,
  "rowId": null,
  "positionInRow": 1,
  "source": "Cutting"
}
```

### What you send when creating a plant

Every field is optional.

| Field | Rules |
|---|---|
| `varietyId` | Must be an existing variety |
| `plantingDate` | `yyyy-MM-dd` |
| `status` | Up to 50 characters. Blank or missing is saved as `Active` |
| `notes` | No length limit |
| `rowId` | Must be a row in this block (rows: [`field-records-contract.md`](field-records-contract.md)) |
| `positionInRow` | 1 or more |
| `source` | Up to 100 characters |

Text is trimmed before it's saved, and blank `notes` or `source` are saved as `null`.

## Plant observations

| Method + URL | Success | Errors |
|---|---|---|
| `GET /api/farms/{farmId}/blocks/{blockId}/observations` | `200` with a list, newest first. Optional filters: `?plantId=` and `?varietyId=` | `401`, `404` |
| `POST /api/farms/{farmId}/blocks/{blockId}/observations` | `201 Created` with the new observation | `400`, `401`, `404` |

There is no endpoint to update or delete an observation.

### What you send when creating an observation

| Field | Rules |
|---|---|
| `observationDate` | **Required**, `yyyy-MM-dd` |
| `varietyId` | Optional, must be an existing variety |
| `plantId` | Optional, must be a plant in this block |
| `stage` | Optional number: 0 Bud, 1 Flower, 2 Fruit, 3 Harvested, 4 None |
| `growth` | Optional number: 0 Min, 1 Normal, 2 Excessive |
| `budCount`, `flowerCount`, `fruitCount` | Optional, 0 or more |
| `notes` | Optional, no length limit. Trimmed; blank is saved as `null` |

The response has the same fields plus `observationId`, `blockId` and `createdAt`.

`stage` and `growth` are numbers in the API and text in the database. Don't reorder the
values in `PlantObservation.cs`: the mobile app relies on their order.

## Errors

- `400` for a field that breaks a rule above: the `errors` object says which field.
- `400` "Invalid request" for a variety, row or plant that doesn't exist where it should.
  `detail` says which one.
