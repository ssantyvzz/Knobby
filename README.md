# Knobby

**English** · [Español](README.es.md)

A lightweight volume mixer that lives in the Windows system tray.
Control the master volume and the volume of every app from one small window.

Built with C# on .NET 10 (WPF, MVVM) and NAudio.

## Features

- Master volume slider with mute, ±10 % buttons and a live level meter
- Per-app mixer with real app icons, mute, level meters and favorites
- Switch the default output device without opening Windows settings
- Presets: save the current volumes and apply them with one click (also from the tray menu)
- Global hotkeys with an on-screen indicator (works while the window is hidden)
- Follows the Windows light/dark theme and accent color
- English and Spanish UI: follows the Windows language by default, or pick one in Settings
- Single instance, optional start with Windows (starts hidden in the tray)

## Hotkeys

| Keys | Action |
|---|---|
| `Ctrl+Alt+V` | Show / hide the window |
| `Ctrl+Alt+PageUp` | Volume up (hold to repeat) |
| `Ctrl+Alt+PageDown` | Volume down (hold to repeat) |
| `Ctrl+Alt+M` | Mute / unmute |

Other shortcuts: double-click a slider to reset it to 100 %, mouse wheel on a slider for ±2 (hold `Shift` for ±1).

## Install

1. Download the latest zip from [Releases](https://github.com/ssantyvzz/Knobby/releases).
   - `Knobby-<version>-win-x64.zip` is small but needs the [.NET 10 Desktop Runtime](https://dotnet.microsoft.com/download).
   - `Knobby-<version>-win-x64-self-contained.zip` needs nothing else.
2. Extract `Knobby.exe` anywhere and run it. It appears in the system tray.

The executable is not code-signed, so Windows SmartScreen may warn on first launch.
You can verify the download with `SHA256SUMS.txt` from the release.

**Requirements:** Windows 10 (1809) or Windows 11.

## Build from source

```powershell
git clone https://github.com/ssantyvzz/Knobby.git
cd Knobby
dotnet run
dotnet run -- --hidden   # start directly in the tray
```

Requires the .NET 10 SDK. To publish a single-file executable:

```powershell
dotnet publish -c Release -r win-x64 --self-contained false -p:PublishSingleFile=true -o publish
```

## Data and troubleshooting

Settings (presets, favorites, window size) are stored in `%APPDATA%\Knobby\settings.json`.
Errors and lifecycle events are logged to `%APPDATA%\Knobby\error.log`.

## Releases

Pushing a tag like `v1.0.0` builds the app on GitHub Actions and publishes a release
with both variants and their checksums. Tags with a suffix (`v1.0.0-beta.1`) are marked as pre-releases.

## Translations

UI texts live in `Resources/Strings/<lang>.json` and are embedded in the executable.
`en` is the reference: any missing key falls back to it. To add a language:

1. Copy `Resources/Strings/en.json` to `Resources/Strings/<code>.json` and translate the values
   (keep the keys and the `{0}` placeholders).
2. Add the code to `Loc.Supported` in `Services/Loc.cs` and an entry to the language selector in `Views/SettingsWindow.xaml`.

CI checks that every language file has the same keys and placeholders as the English one.

## License

[MIT](LICENSE)
