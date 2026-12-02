# Pitaya Pro - Mobile

Flutter client for Pitaya Pro. Talks to the live `PitayaPro.Api` backend
(`https://pitaya-pro.onrender.com`) for auth, farms and farm blocks - there's
no local backend or mock data involved.

## Prerequisites

- **Flutter SDK** (stable channel). Verify it's on your PATH:
  ```bash
  flutter doctor
  ```
  This also tells you what's missing for the platform(s) you want to run on
  (see below) - Android needs Android Studio + the Android SDK; Windows
  desktop needs Visual Studio's "Desktop development with C++" workload.
- **Windows only:** Developer Mode must be enabled (`start ms-settings:developers`
  → toggle it on). Flutter uses symlinks for plugin builds and refuses to run
  without it.

## Setup

```bash
cd mobile/pitaya_pro
flutter pub get
```

## Running

Pick whichever target you have the toolchain for - you don't need all of them.

| Platform | Command | Notes |
|---|---|---|
| Web (Chrome/Edge) | `flutter run -d chrome` | Easiest option, no extra SDK needed. Confirmed working end-to-end. |
| Windows desktop | `flutter run -d windows` | Needs the Visual Studio C++ workload mentioned above. |
| Android | `flutter run -d <device-id>` | Needs Android Studio + SDK + an emulator or a USB-connected device. Run `flutter devices` to list what's available. |
| iOS | `flutter run -d <device-id>` | **Requires a Mac with Xcode** - this cannot be built or run from Windows or Linux at all. |

The app is scoped to Auth + Farms + Farm Blocks: register, log in, forgot/reset
password, and full CRUD on farms and their blocks. Logging in redirects to the
farm list; logging out (or a session that silently expires) redirects back to
the login screen automatically.

## Configuration

The API base URL is set in [`lib/core/network/api_config.dart`](lib/core/network/api_config.dart):

```dart
static const baseUrl = 'https://pitaya-pro.onrender.com';
```

Change this if you need to point at a different environment (e.g. a local
backend running via the root [`docker-compose.yml`](../../docker-compose.yml) -
typically `http://localhost:8080` for a Chrome/desktop run, or
`http://10.0.2.2:8080` for an Android emulator).

The Render deployment and this hardcoded URL are a **temporary setup for testing and
the demo**, and will be removed after the demo.

Note: the deployed API is on Render's free tier, which spins down after
inactivity - the first request after a quiet period can take 30-60 seconds
while it wakes back up. That's expected, not a bug.

## Checking your changes before pushing

```bash
flutter analyze
flutter test
```

`flutter analyze` should report no issues (one lint, `prefer_initializing_formals`,
is intentionally disabled in `analysis_options.yaml` - see the comment there
for why). CI runs both of these commands on every push and PR; `flutter analyze`
fails the build on *any* reported issue, including `info`-level ones, so treat
a clean local run as the bar to clear before pushing.

## Project structure

Feature-first, matching the project's established convention:

```
lib/
  app.dart                 # MaterialApp.router + theme
  main.dart                 # Entry point
  core/
    network/                # ApiClient, error parsing, base URL
    storage/                 # Secure token storage
    theme/                    # Colors, ThemeData
    router/                   # go_router routes + auth-aware redirect
    validation/                # Shared field validators and input formatters
    widgets/                    # Shared form widgets
  features/
    auth/
      data/                      # AuthRepository, models
      presentation/
        providers/                 # Riverpod state (auth status)
        screens/                    # Login, register, forgot/reset password
    farms/
      data/                      # FarmsRepository, FarmBlocksRepository, models
      presentation/
        providers/                 # Riverpod state (farms, farm blocks)
        screens/                    # List, detail, create/edit forms
```

Every request/response model mirrors the backend's actual contracts
(`AuthContracts.cs`, `FarmContracts.cs`, `FarmBlockContracts.cs`) and every
client-side validation rule mirrors a real backend constraint - see the
comments in `lib/core/validation/validators.dart` for the handful of places
where a rule is a deliberate UX addition rather than a direct mirror.

## Known gaps

- No automated widget/unit tests yet (the backend has a full xUnit suite;
  the Flutter side doesn't).
- Android and iOS builds are untested on this project so far - the code
  should work on both (nothing platform-specific is in use), but neither has
  actually been built and run.
