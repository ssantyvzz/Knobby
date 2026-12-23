# Changelog

All notable changes to **Knobby** are documented in this file.

The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.1.0/),
and this project adheres to [Semantic Versioning](https://semver.org/spec/v2.0.0.html).

<!--
How to maintain this file
-------------------------
1. Every user-visible change goes under "## [Unreleased]" in the PR that introduces it,
   inside one of these groups: Added, Changed, Deprecated, Removed, Fixed, Security.
2. To cut a release (e.g. tag v1.0.0):
   - Rename "## [Unreleased]" to "## [1.0.0] - YYYY-MM-DD" and open a new, empty "## [Unreleased]" above it.
   - Update the link references at the bottom of the file.
   - Commit, then push the tag: git tag v1.0.0 && git push origin v1.0.0
3. .github/workflows/release.yml looks for a heading that matches the tag
   exactly ("## [1.0.0]" for the tag v1.0.0, "## [1.0.0-beta.1]" for v1.0.0-beta.1)
   and uses that section as the top of the GitHub release notes.
   If no section matches, the release is published with the auto-generated notes only.
-->

## [Unreleased]

## [1.0.1] - 2026-12-22

### Fixed

- `Knobby.exe` now shows the application icon in File Explorer and Task Manager.

## [1.0.0] - 2026-12-15

### Added

- Master volume slider with mute button, configurable − / + step buttons (10 % by default) and a live level meter.
- Per-app mixer: audio sessions are grouped by application (for example, several Chrome processes
  appear as one row), each with its own volume slider, mute button and level meter.
- Real application icons extracted from each `.exe`, with a colored circle with the initial as fallback.
- "System sounds" row, always listed first after favorites.
- Favorites: pin an app with the star button to keep it at the top of the list.
- Switch the default Windows output device from the window, without opening Windows settings
  (no administrator rights required).
- Presets: save the current master and per-app volumes, apply them with one click, delete them,
  and apply them from the tray menu. The selector shows "(modified)" when the current state no longer matches the preset.
- Global hotkeys that work while the window is hidden, with defaults
  `Ctrl+Alt+V` (show / hide), `Ctrl+Alt+PageUp` (volume up, hold to repeat),
  `Ctrl+Alt+PageDown` (volume down, hold to repeat) and `Ctrl+Alt+M` (mute / unmute).
- On-screen indicator (OSD) shown when using the volume and mute hotkeys.
- Settings window: hotkey capture fields, hotkey step, button step, theme (follow Windows / light / dark),
  language, hide when clicking outside the window, remember window position, show the OSD,
  start with Windows and restore defaults.
- Slider shortcuts: mouse wheel for ±2 (±1 with `Shift`) and double-click to reset to 100 %.
- System tray icon with show / hide, presets, start with Windows and quit.
- Optional start with Windows (current-user `Run` key), starting hidden in the tray (`--hidden`).
- Single instance: launching Knobby again shows the window of the running instance.
- English and Spanish interface. It follows the Windows language by default and can be changed in Settings
  without restarting. UI texts live in `Resources/Strings/<lang>.json`.
- Follows the Windows light/dark theme and accent color.
- Windows events (volume and device notifications) keep the UI in sync, with a low-frequency polling
  as a safety net.
- Settings, presets and favorites are stored in `%APPDATA%\Knobby\settings.json`
  (same JSON format as the earlier Python version, so existing presets are reused).
- Errors and lifecycle events are logged to `%APPDATA%\Knobby\error.log`.
- GitHub Actions: `build.yml` (language file check + Release build on pushes to `main` and pull requests)
  and `release.yml` (tag-triggered release with framework-dependent and self-contained `win-x64` builds
  and `SHA256SUMS.txt`; tags with a suffix such as `v1.0.0-beta.1` are marked as pre-releases).
- Documentation: `README.md`, `README.es.md`, `CONTRIBUTING.md`, this changelog and the
  commit message guide (`gu_a_de_reglas_para_commits.md`). Licensed under MIT.

[Unreleased]: https://github.com/ssantyvzz/Knobby/compare/v1.0.1...HEAD
[1.0.1]: https://github.com/ssantyvzz/Knobby/compare/v1.0.0...v1.0.1
[1.0.0]: https://github.com/ssantyvzz/Knobby/releases/tag/v1.0.0
