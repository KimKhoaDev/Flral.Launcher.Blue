# Flarial Launcher (Private Fork)

A private fork of the original [flarialmc/Flarial.Launcher](https://github.com/flarialmc/Flarial.Launcher) with unlocked features, customizable server endpoints, and smart launcher tweaks.

## Fork Additions

- **All Features Unlocked:** Beta (v2), Alpha (v3), and `Flarial+` account badge enabled for all users without requiring login.
- **Customizable Servers (`Settings -> Configs`):**
  - Configurable **CDN Server URL**, **API Server URL**, and **Game Links Mirror URL**.
  - Live **Test Connection** probe with latency readout and **Reset Defaults** button.
- **Smart Features & Privacy (`Settings -> Configs`):**
  - Custom Display Name override.
  - Toggleable Promotions Banner and Launcher Analytics (analytics disabled by default).
  - Optional Auto-Close Launcher on Launch.
- **Automated Build & Release (`.github/workflows/build.yml`):**
  - Resolves version from `Package.appxmanifest`, builds self-contained `win-x64`, and publishes GitHub Releases automatically.
