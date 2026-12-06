# Flarial Launcher

A private fork of [flarialmc/Flarial.Launcher](https://github.com/flarialmc/Flarial.Launcher).

## Features

- **Customizable Endpoints (`Settings -> Configs`):**
  - Configurable **CDN Server URL**, **API Server URL**, **Game Links Mirror URL**, and **User-Agent**.
  - Built-in **Test Connection** probe with latency readout and **Reset Defaults**.
- **Launcher Tweaks & Utilities (`Settings -> Configs`):**
  - Custom display name & account badge text.
  - Toggleable promotions banner, analytics, auto-close/minimize on launch, and offline mode.
  - One-click update check, DLL cache cleanup, config file opener, and diagnostics copy.
- **Automated Build & Release (`.github/workflows/build.yml`):**
  - Resolves version from `Package.appxmanifest`, builds self-contained `win-x64` portable `.zip` and Windows `.exe` installer, and publishes GitHub Releases.
