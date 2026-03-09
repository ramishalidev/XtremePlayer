# XtremePlayer

A modern WPF-based IPTV player application built with .NET for streaming live TV, movies, and series from Xtream API-compatible sources.

## Features

- **Live TV Streaming** - Browse and watch live television channels
- **Movies & Series** - Stream on-demand content including movies and TV series
- **EPG Information** - Electronic Program Guide with show information and schedules
- **Multi-Account Support** - Manage multiple Xtream API credentials
- **User-Friendly Dashboard** - Organized interface for easy navigation
- **Dark Theme** - Modern dark theme for comfortable viewing
- **Settings Management** - Configure application preferences and credentials

## Requirements

- Windows 7 or later
- .NET Framework 4.7.2 or higher
- Internet connection for streaming
- Valid Xtream API compatible IPTV server credentials

## Building the Project

1. Clone or download the project
2. Open `XtremePlayer.sln` in Visual Studio
3. Restore NuGet packages
4. Build the solution (Ctrl+Shift+B)
5. Run the application (F5)

## Project Structure

```
XtremePlayer/
├── Views/           - XAML view files and code-behind
├── ViewModels/      - MVVM view model classes
├── Models/          - Data models
├── Services/        - Business logic and API services
├── Converters/      - Value converters for data binding
├── Themes/          - XAML theme definitions
└── Assets/          - Application resources
```

## Usage

1. Launch the application
2. Enter your Xtream API server credentials on the Login page
3. Browse Live TV, Movies, or Series
4. Click on any channel or title to play
5. Manage settings and credentials from the Settings page

## Dependencies

- Xtream API-compatible IPTV server
- WPF (.NET Framework)

## License

This project is provided as-is for personal use.

## Support

For issues or questions, please refer to the Xtream API documentation for server setup and configuration.
