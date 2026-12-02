# Pitaya Pro – web app

React version of the Flutter app in [`../mobile/pitaya_pro`](../mobile/pitaya_pro): the same
palette, cards, forms, validation rules and auth flow, plus the Sprint 6 screens for rows
and posts, pests and disease, and soil/leaf tests. Every screen reads and writes the live API;
nothing is hard-coded.

Stack: Vite, React 18, TypeScript, React Router, lucide-react icons, Leaflet maps. No UI
framework; styles are in `src/styles.css`.

## Map

Maps use Leaflet with OpenStreetMap tiles and Esri satellite imagery.

- **Farm list:** every farm's outline (or pin). **Draw a new farm on the map**: trace around
  it with a finger or mouse, name it, and it's created with that outline.
- **Farm map editor** (`/farms/:farmId/map`, or "Open map editor" on the farm page):
  - **Draw farm outline** / **Draw block**: freehand. A drawn block gets its area and centre point.
  - **Draw row**: drag from post 1 to the far end. The block is matched from its outline, and
    the API works out the row's length and bearing.
  - **Posts:** zoom in (level 18+) and every post along each row appears: white = empty,
    green = planted, grey = not active, with a coloured ring when that plant has a pest record.
    Post numbers show from zoom 20. The number of posts comes from the row length and post
    spacing; set it simply as "how many posts in this row" on the row panel or row form.
  - **Tap a post** to see its plant, latest pest and latest observation. From there: add a plant
    here, record a pest, add an observation, or step to the previous/next post down the row.
  - **Quick plant:** tap empty posts one after another to plant a whole row (today's date).
  - Rows are coloured by their latest pest record (blue Present, orange Concern, red
    Infestation); trellis rows are dashed.
  - Click anything to see its details, redraw it, edit it or remove its outline or line.
- **Farm page:** the same map, read-only.
- **Farm and block forms:** click or drag a pin to set the coordinates.

Outlines and row lines need the `AddMapGeometry` API changes. On an API without them the
drawing is accepted but not saved.

## Run it

```bash
cd web
npm install
npm run dev          # http://localhost:5173, talks to https://pitaya-pro.onrender.com
```

To use a local API instead, create `web/.env.local`:

```
VITE_API_BASE_URL=http://localhost:5066
```

The hosted API is on Render's free tier and sleeps when idle. The first request can take up
to a minute, so the app shows "Waking up the server…" while it waits.

## Build

```bash
npm run build        # type-checks, then writes static files to web/dist
npm run preview      # serves dist locally
```

## Deploy to Firebase Hosting

Firebase only hosts the web pages; the app still calls the API on Render.
`firebase.json` is already set up (single-page app rewrites and caching headers).

One time:

```bash
npm install -g firebase-tools
firebase login
cd web
firebase use --add      # pick your Firebase project; this writes .firebaserc
```

Every deploy:

```bash
cd web
npm run deploy          # builds, then: firebase deploy --only hosting
```

The site is then at `https://<project-id>.web.app` (and `.firebaseapp.com`).

- The API address is built in at build time: `VITE_API_BASE_URL`, default `https://pitaya-pro.onrender.com`.
- The API's CORS allows any origin while `Cors:AllowedOrigins` is unset. When you lock it down,
  add both Firebase addresses on Render: `Cors__AllowedOrigins__0=https://<project-id>.web.app`
  and `Cors__AllowedOrigins__1=https://<project-id>.firebaseapp.com`.
- Any other static host works too: publish `dist/` and rewrite every path to `/index.html`.

## On phones

The site works in any phone browser (drawing on the map works with a finger) and can be
installed like an app:

- **Android (Chrome):** menu, then **Install app** / **Add to Home screen**.
- **iPhone (Safari):** Share, then **Add to Home Screen**.

It then opens full screen with the Pitaya Pro icon. `public/sw.js` caches only the app's own
files so it opens fast; API calls and map tiles always go to the network, so data is never
stale. The service worker only runs in production builds. If a deploy ever seems stuck on an
old version, bump `CACHE` in `public/sw.js`.

## Screens

| Route | Screen |
|---|---|
| `/login`, `/register`, `/forgot-password`, `/reset-password` | Auth, same rules as the mobile app |
| `/farms` | My farms |
| `/farms/new`, `/farms/:farmId/edit` | Farm form |
| `/farms/:farmId` | Farm details and its blocks |
| `/farms/:farmId/blocks/new`, `.../blocks/:blockId/edit` | Block form |
| `/farms/:farmId/blocks/:blockId?tab=plants\|rows\|observations\|pests` | Block: plants (filter by row), rows and posts, observations, pests and disease |
| `/farms/:farmId/tests` | Soil and leaf tests, with pH by row |

## Code layout

```
src/api/         fetch client (token refresh, ProblemDetails errors), endpoint functions, types
src/auth/        AuthContext: login, logout, session restore on load
src/components/  Page/AuthShell layout, shared UI (buttons, fields, modal, confirm, toasts)
src/lib/         validators (mirror the mobile ones), useForm, useResource, formatting
src/pages/       one folder per area: auth, farms, blocks, tests
```

## Known gaps

- Rows, pests and tests need the Sprint 6 API (`AddRowsPestsAndRowTests`) deployed. Until
  then those tabs show "This feature is not available on the server yet."
- There's no plant delete, and no variety picker: the API has neither yet
  (mismatches 1 and 2 in [`../docs/api/api-check.md`](../docs/api/api-check.md)).
