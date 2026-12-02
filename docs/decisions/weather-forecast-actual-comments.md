# Decision note: forecast, actual weather and comments (PP-095)

**Status:** Draft, not decided. **Author:** Dipesh Wagle. **Date:** 26 Nov 2026.

## Question

Where do forecast and actual weather come from, how often are they fetched, and how is a
comment attached when they're wrong?

## Already decided

- D-24: forecast and actual are shown, nobody can edit them, and a comment is added when they're wrong.
- D-07: no BOM weather.

## What exists today

- `weather_records`: one row per farm, date and type (`Observed` or `Forecast`), with min and max
  temperature, rainfall, humidity and source.
- `weather_remarks`: a comment with farm, optional block, date, optional weather record, event type,
  severity (`Light`, `Moderate`, `Severe`), author and a soft-delete date.
- Farms have optional latitude and longitude.
- No weather service is connected in the API or the app. Code comments and earlier plans
  mention OpenWeatherMap fetched by a Hangfire job, but neither is in the code.

## Options for the source

| Option | For | Against |
|---|---|---|
| A. Open-Meteo | No API key; works from the farm's coordinates | Free tier is for non-commercial use only, with call limits and attribution (CC BY 4.0); values are modelled, not measured on the farm ([terms](https://open-meteo.com/en/terms)) |
| B. Association's weather station | Measured locally | Not yet known how it shares data (PP-084); may not provide a forecast or cover every farm |
| C. Station for actual, service for forecast | Local measurements plus a forecast | Two integrations |
| D. OpenWeather (OpenWeatherMap), the earlier plan | First 1,000 One Call requests a day are free; its self-service licence allows commercial products ([guide](https://openweathermap.org/guide)) | Needs an API key; One Call needs a bank card and charges above the free limit ([price](https://old.openweathermap.org/price)); attribution required; values are not measured on the farm |

## Recommendation

Start with **A** behind one interface in the API, so a station can be added later (**C**) if
PP-084 shows it's possible. Before deciding, confirm whether Pitaya Pro counts as
non-commercial. If it doesn't, compare a paid Open-Meteo plan with option D.

## How it could work

- **Fetching:** when the app asks for a farm's weather, the API uses saved rows and calls the
  service only if the forecast is more than 6 hours old or a past day has no actual. This needs
  no scheduled job (the earlier plan used Hangfire), which suits a server that can sleep.
  The catch: a day nobody opens the app is filled in later, or not at all if the service
  no longer offers it.
- **Saving:** forecast rows are updated in place. The actual for a day is a separate `Observed`
  row, so both can be shown side by side. To know how old a forecast is, a "last fetched" time
  would need to be added (a small database change).
- **No editing:** the API offers no way to create, change or delete weather records.
- **Comments:** the grower adds a remark linked to the weather record. The farm owner check
  applies, and the author comes from the login token.
- **Missing coordinates:** the app asks the grower to add the farm's location.

## Open questions

- Has the Association replied about its station (PP-084)?
- Should an old forecast be kept after the day passes, to compare it with what happened?
  The current design keeps only the latest forecast for each date.

**Decided by:** (4 Dec review) **Date:**
