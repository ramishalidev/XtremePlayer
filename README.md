# XtremePlayer

A modern dark-themed IPTV player for Windows built with **.NET 10 LTS (WPF)** and **LibVLCSharp**, supporting **Xtream Codes API** servers and **M3U / M3U8** playlists (URL or local file) for Live TV, Movies (VOD), and TV Series.

## Download & Installation

1. Visit the [**Releases**](https://github.com/ramishalidev/XtremeIP-TV-Player/releases) page.
2. Download the latest installer (`XtremePlayer-Setup-v<version>.exe`) — self-contained, no separate .NET Runtime required, and supports automatic in-place updates over previous versions.
3. Alternatively, download `XtremePlayer-Portable-win-x64-v<version>.zip`, extract it, and run `XtremePlayer.exe`.

## Features

- **Xtream API & M3U/M3U8 Support** — Connect via Xtream Codes credentials or any M3U/M3U8 URL / local `.m3u` playlist file, with optional self-signed SSL certificate support
- **Content-First Dashboard & Watch History** — Resume directly from **Continue Watching**, **Recently Watched Channels**, and pinned **Favorite Channels**, alongside live account expiry countdown & trial badges
- **Live TV Streaming & EPG** — Compact virtualized channel rows with numbers, category counts, instant search, double-click/`Enter` playback, Base64 UTF-8 EPG decoding, live program progress bar, timeshift offset (`-12` to `+12` hours), and an auto-collapsing/toggleable EPG drawer
- **Movies & TV Series** — Edge-to-edge virtualized poster grids (`VirtualizingWrapPanel`) with async downscaled image caching, sorting (**Recently Added**, **Name A–Z**, **Rating**, **Year**), hover preview actions, detail overlays, season/episode browsing, and auto-play next episode
- **Unified Favorites** — Dedicated tabbed Favorites view (**Channels · Movies · TV Series**) with real-time search and sync across sections
- **Built-in LibVLC Player** — Hardware-accelerated playback, true borderless fullscreen, audio & subtitle track picker, aspect ratio switcher, seek bar, Live TV channel zapping + slide-in channel drawer, and an interactive **Up Next** countdown card before episodes finish
- **Obsidian Slate UI & Collapsible Navigation** — Custom dark `WindowChrome` title bar, collapsible icon sidebar, interactive account switcher menu, and auto-saving Settings
- **Multi-Account DPAPI Security** — Save and switch between playlists with Windows DPAPI-encrypted password storage

## Keyboard Shortcuts

### Navigation & Browsing
| Shortcut | Action |
|---|---|
| `1` – `5` | Switch sections (Dashboard, Live TV, Movies, TV Series, Favorites) |
| `Ctrl+F` | Focus search box on the active library page |
| `Enter` / `Double-Click` | Play selected Live TV channel |
| `Esc` | Close Movie / Series detail overlay |

### Video Player
| Shortcut | Action |
|---|---|
| `Space` | Play / Pause |
| `Left` / `Right` | Seek ±10 seconds (VOD / Series) |
| `Up` / `Down` | Volume ±5% |
| `M` | Mute / Unmute |
| `F` / `F11` | Toggle Fullscreen |
| `L` | Toggle Live TV mini channel list drawer |
| `Page Up` / `Page Down` | Zap to previous / next Live TV channel |
| `Esc` | Exit Fullscreen or close Player |

## Requirements

- Windows 10 or Windows 11 (x64)
- [.NET 10.0 Desktop Runtime](https://dotnet.microsoft.com/download/dotnet/10.0) *(not required when installing via `XtremePlayer-Setup-v<version>.exe`)*
- [.NET 10.0 SDK](https://dotnet.microsoft.com/download/dotnet/10.0) *(for building from source)*
- Valid Xtream Codes API credentials or an M3U / M3U8 playlist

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
XtremePlayer/
├── .github/workflows/       - CI build, test, and auto-release installer workflows
├── installer/               - Inno Setup 6 script (XtremePlayer.iss)
├── XtremePlayer/
│   ├── Assets/              - Application icon and image assets
│   ├── Controls/            - Custom WPF panels (VirtualizingWrapPanel)
│   ├── Converters/          - Value converters, TextBoxHelper, RoundedClipConverter, ImageHelper
│   ├── Models/              - Xtream API, M3U, Watch History, and AppSettings models
│   ├── Services/            - XtreamApiService, M3uParser, SettingsService, DpapiHelper, MediaSortHelper
│   ├── Themes/              - DarkTheme.xaml resource dictionary
│   ├── ViewModels/          - MVVM ViewModels (CommunityToolkit.Mvvm)
│   └── Views/               - WPF XAML views and code-behind
└── XtremePlayer.Tests/      - xUnit unit tests
```

## Disclaimer

XtremePlayer is a media player client only. It does not host, provide, or distribute any IPTV streams, channels, playlists, or copyrighted media content. Users are responsible for supplying their own legal streams or subscriptions.

## License

Licensed under the [MIT License](LICENSE).
