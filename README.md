# XtremePlayer

A modern WPF-based IPTV player for Windows built with **.NET 10 LTS** and **LibVLCSharp**, designed for streaming Live TV, Movies (VOD), and TV Series from Xtream Codes API-compatible sources.

## Features

- **Live TV Streaming** — Browse categorized live channels with fast search, virtualized lists, and stream format selection (`.ts` / `.m3u8`)
- **Movies & TV Series** — Virtualized poster grids with async downscaled image caching, metadata overlays, seasons/episodes browser, and optional auto-play next episode
- **Electronic Program Guide (EPG)** — Automatic Base64 UTF-8 decoding, live progress tracking, and configurable EPG timeshift offset
- **Multi-Account Support** — Save and switch between multiple Xtream API playlists with Windows DPAPI-encrypted password storage
- **Built-in LibVLC Player** — Hardware-accelerated playback, aspect ratio switching, seek bar, volume/mute controls, and fullscreen mode
- **Keyboard Shortcuts (Player)** — `Space` (Play/Pause), `Left`/`Right` (Seek ±10s), `Up`/`Down` (Volume ±5%), `M` (Mute), `F` / `F11` (Fullscreen), `Esc` (Exit Fullscreen / Close)
- **Dark Theme** — Modern dark WPF theme with custom controls and responsive modals

## Requirements

- Windows 10 or Windows 11 (x64)
- [.NET 10.0 Desktop Runtime](https://dotnet.microsoft.com/download/dotnet/10.0) (not required when installing via the self-contained Windows Setup installer)
- [.NET 10.0 SDK](https://dotnet.microsoft.com/download/dotnet/10.0) (for building from source)
- Valid Xtream API-compatible IPTV server credentials

## Building & Testing

```powershell
# Restore dependencies
dotnet restore XtremePlayer.sln

# Build solution
dotnet build XtremePlayer.sln --configuration Release --no-restore

# Run unit tests
dotnet test XtremePlayer.sln --configuration Release --no-build

# Publish self-contained Windows x64 build
dotnet publish XtremePlayer/XtremePlayer.csproj -c Release -r win-x64 --self-contained true -o publish/win-x64
```

You can also open `XtremePlayer.sln` in Visual Studio 2022/2026 and press `F5` to run.

## Automated Releases (GitHub Actions)

This repository includes two workflows:
- **Build & Test** (`.github/workflows/build.yml`) — Builds Debug & Release configurations and runs `XtremePlayer.Tests` on pushes and pull requests.
- **Release Installer** (`.github/workflows/release.yml`) — Builds a self-contained `win-x64` Windows installer (`XtremePlayer-Setup-v<version>.exe` via Inno Setup 6) and portable archive (`XtremePlayer-Portable-win-x64-v<version>.zip`), then publishes them automatically to GitHub Releases.

To trigger an automated release:
```bash
git tag v1.0.0
git push origin v1.0.0
```
Or run the **Release Installer** workflow manually from the GitHub **Actions** tab (`workflow_dispatch`).

## Project Structure

```text
XtremeIP-TV-Player/
├── .github/workflows/       - CI build, test, and auto-release installer workflows
├── installer/               - Inno Setup 6 script (XtremePlayer.iss)
├── XtremePlayer/
│   ├── Assets/              - Application icon and image assets
│   ├── Controls/            - Custom WPF panels (VirtualizingWrapPanel)
│   ├── Converters/          - Value converters, TextBoxHelper, and async ImageHelper
│   ├── Models/              - Xtream API & app settings models
│   ├── Services/            - XtreamApiService, SettingsService, DpapiHelper, JSON converters
│   ├── Themes/              - DarkTheme.xaml resource dictionary
│   ├── ViewModels/          - MVVM ViewModels (CommunityToolkit.Mvvm)
│   └── Views/               - WPF XAML views and code-behind
└── XtremePlayer.Tests/      - xUnit unit tests
```

## License

See [LICENSE](LICENSE) for license details.
