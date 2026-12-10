# Flarial Launcher

A private fork of [flarialmc/Flarial.Launcher](https://github.com/flarialmc/Flarial.Launcher).

## Features

- **Redesigned layout:** a persistent sidebar (Play, Versions, General, Launch, Appearance, Network, Tools) with a top bar, replacing the old Home/Settings page swap. Same dark red look, fonts and hover spotlight.
- **Play:** launch button, Minecraft version and support status, selected client build, launch counter with last launch time, and a recent-activity feed.
- **Versions:** live search across the version list.
- **General:** display name and badge, client build (Release, Beta, Alpha, Custom DLL) and quick folder shortcuts, including the Minecraft data folder.
- **Launch:** close or minimize after launch, launch delay, automatic launcher updates, offline mode, fall back to Release, beta warning and version-check overrides.
- **Appearance:** effects and animations, background artwork, promotions banner, always on top, window opacity and in-app notifications.
- **Network:** configurable CDN, API, game-links mirror and User-Agent with URL validation (invalid values are not applied), connection test with latency, analytics toggle, client access token and per-channel DLL URL overrides.
- **Tools:** system check (Gaming Services, Minecraft, version support, game process, cached DLLs), update check, DLL cache cleanup, config file opener, diagnostics and activity-log copy, vanilla Minecraft launcher, reset all settings, About.
- **Automated Build & Release (`.github/workflows/build.yml`):**
  - Resolves version from `Package.appxmanifest`, builds self-contained `win-x64` portable `.zip` and Windows `.exe` installer, and publishes GitHub Releases.
