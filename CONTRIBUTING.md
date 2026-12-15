# Contributing to Knobby

Thanks for your interest in Knobby, a lightweight volume mixer for the Windows system tray.
Bug reports, ideas, translations and pull requests are all welcome.

This guide is also available as a quick map of the project: if something here does not match the repository, please open an issue or fix it in a PR.

## Table of contents

- [Reporting issues](#reporting-issues)
- [Development environment](#development-environment)
- [Project structure](#project-structure)
- [Architecture rules](#architecture-rules)
- [Code style](#code-style)
- [Translations](#translations)
- [Branching and commits](#branching-and-commits)
- [Pull requests](#pull-requests)
- [Releases (maintainers)](#releases-maintainers)
- [License](#license)

## Reporting issues

Before opening an issue, search the existing ones to avoid duplicates.

**Bug reports** are most useful when they include:

- Windows version (10 1809 or later, or 11) and display scaling if the problem is visual.
- Knobby version (right-click `Knobby.exe` → Properties → Details) and which build you use
  (`win-x64` or `win-x64-self-contained`), or the commit if you built from source.
- Steps to reproduce, what you expected and what happened.
- The audio setup involved: output device, and the apps playing sound if it is about the mixer.
- Relevant lines from `%APPDATA%\Knobby\error.log`. Review them before posting.

**Feature requests**: describe the problem you want to solve first, then the behavior you propose.

## Development environment

### Requirements

- Windows 10 (1809) or Windows 11. The project is WPF and uses Windows Core Audio, so it cannot run on other systems.
- [.NET 10 SDK](https://dotnet.microsoft.com/download).
- Any editor that supports .NET 10: Visual Studio (the repository includes `Knobby.slnx`), VS Code or the `dotnet` CLI.

### Get the code and run it

```powershell
git clone https://github.com/ssantyvzz/Knobby.git
cd Knobby
dotnet run
dotnet run -- --hidden   # start directly in the tray
```

Dependencies are restored automatically from NuGet (`CommunityToolkit.Mvvm`, `NAudio.Wasapi`).

### Build like CI does

```powershell
dotnet build -c Release
```

To produce the single-file executable:

```powershell
dotnet publish -c Release -r win-x64 --self-contained false -p:PublishSingleFile=true -o publish
```

### Practical tips

- **Single instance.** Knobby allows only one running instance. If you launch it while another one is running,
  the second one exits and asks the first to show its window. Quit the running instance from the tray menu before debugging.
- **The window hides when it loses focus** (default behavior). While debugging the UI, turn off
  "Hide when clicking outside the window" in Settings.
- **Data files.** Settings, presets and favorites live in `%APPDATA%\Knobby\settings.json`; logs in
  `%APPDATA%\Knobby\error.log` (the log is cleared when it exceeds about 500 KB). Back up `settings.json` if you care about your presets.
- **Assets.** The app icon is `Assets/Knobby.ico`. Other `*.png` and `*.svg` files under `Assets/` are ignored by Git.
- **Tests.** There is no test project yet (the `dotnet test` steps in the workflows are commented out).
  Contributions that add one, especially for pure logic such as `HotkeyParser`, `MeterMath` or `PresetService`, are welcome.

## Project structure

```text
Knobby/
├── App.xaml(.cs)              Entry point and composition root (wires services, view models and window)
├── Config.cs                  Default constants: sizes, polling intervals, default hotkeys, etc.
├── Services/                  UI-free logic and Windows integration
│   ├── AudioController.cs       Core Audio access via NAudio (master, sessions, devices, events)
│   ├── PolicyConfig.cs          Changes the default output device (undocumented IPolicyConfig COM interface)
│   ├── HotkeyManager.cs         Global hotkeys (RegisterHotKey) and HotkeyParser
│   ├── PresetService.cs         Preset storage and matching logic
│   ├── SettingsStore.cs         settings.json model and persistence
│   ├── Loc.cs                   Localization (reads the embedded JSON files)
│   ├── TrayService.cs           Tray icon and menu
│   ├── IconFactory.cs           App icons and per-app icon extraction (IconProvider)
│   ├── Autostart.cs             Start with Windows (current-user Run key)
│   ├── SingleInstance.cs        Single-instance mutex and "show window" signal
│   ├── AppPaths.cs, Log.cs, Native.cs
│   └── GlobalHotkey.cs          Earlier single-hotkey implementation (see HotkeyManager)
├── ViewModels/                MVVM view models (MainViewModel, AppRowViewModel, SettingsViewModel, InteractiveViewModel)
├── Views/                     XAML windows and controls plus view-only helpers
│   ├── MainWindow, SettingsWindow, OsdWindow, AppRowView, InputDialog
│   └── Helpers.cs, HotkeyCapture.cs, LocExtension.cs
├── Resources/Strings/         UI texts: en.json (reference) and es.json
├── Assets/                    Knobby.ico
└── .github/workflows/         build.yml and release.yml
```

## Architecture rules

These conventions are already followed throughout the code. Please keep them.

- **MVVM with CommunityToolkit.Mvvm.** View models use `[ObservableProperty]`, `[NotifyPropertyChangedFor]`
  and `[RelayCommand]`. View models do not reference windows: the window hands them delegates and events
  (`AskPresetName`, `ShowSettings`, `OsdRequested`, `Notification`).
- **Views contain behavior only.** Code-behind handles window position, fade, focus, tray and hotkeys.
  Logic and state belong in view models or `Services/`.
- **`Services/` has no UI.** The exceptions are `TrayService` (WinForms `NotifyIcon`, the only use of WinForms)
  and the icon helpers.
- **Threading.** `AudioController` must be used only from the UI thread. Windows notifications arrive on COM threads:
  just queue work to the dispatcher, as `MainViewModel` does with `OnMasterChangedExternally` and
  `OnDevicesChangedExternally`, coalescing repeated notifications.
- **Do not fight the user while they interact.** Sliders use `InteractiveViewModel` (`IsDragging` / `Touch()`)
  so polling does not move a slider that is being dragged or scrolled.
- **Windows events first, polling as a safety net.** Prefer subscribing to events over adding timers.
  Polling is skipped while the window is hidden.
- **Defensive audio code.** Audio sessions and devices can disappear at any time. Wrap COM access in
  `try/catch` and log unexpected errors with `Log.Error`.
- **Preferences go through `UserPreferences`.** A new setting needs: the property with a `[JsonPropertyName]` and a default
  in `SettingsStore.cs` (and range handling in `Normalize()` if needed), the field in `SettingsViewModel`
  (`Load`, `ToPreferences`), the control in `Views/SettingsWindow.xaml`, and the texts in every language file.
- **Do not translate internal identifiers.** `Config.SystemSoundsName` is stored in presets and favorites;
  only the visible text comes from `Loc`.
- **Keep `settings.json` backward compatible.** Existing keys and their meaning must keep working.
- **`PolicyConfig` relies on an undocumented Windows COM interface.** Changes there need testing on both Windows 10 and Windows 11
  where possible, since the interface can change between Windows updates.

## Code style

The repository has no `.editorconfig`, so follow the style of the surrounding code:

- C# with `Nullable` enabled and `ImplicitUsings` disabled: add the `using` directives you need.
- File-scoped namespaces (`namespace Knobby.Services;`), 4-space indentation, `sealed` classes by default.
- `///` XML summaries on types and non-obvious members, focused on the **why**.
  Existing comments are mostly in Spanish; English is fine too. Match the file you are editing and keep one language per comment.
- No hard-coded user-facing text: use `Loc.Get` / `Loc.Format` in code and `{local:Loc Key}` in XAML.
- XAML colors and brushes should come from theme resources (`DynamicResource ...Brush`) so light and dark themes work.
  Check both themes when changing the UI.
- Keep `style:` changes (formatting, `using` order) in their own commits, separate from behavior changes.

## Translations

UI texts live in `Resources/Strings/<lang>.json` and are embedded in the executable. `en.json` is the reference.

To add a language:

1. Copy `Resources/Strings/en.json` to `Resources/Strings/<code>.json` and translate the values.
   Keep the keys and the `{0}` placeholders.
2. Add the code to `Loc.Supported` in `Services/Loc.cs`.
3. Add an entry to the language selector in `Views/SettingsWindow.xaml` and update the index mapping in
   `SettingsViewModel.cs` (`SelectedLanguageIndex`, `ToPreferences`) and the allowed values in `UserPreferences.Normalize()`.
4. Update the README language list if relevant.

CI (`build.yml`) fails if a language file has missing or extra keys compared with `en.json`, or different placeholders.

When you add or change a text, update **every** language file in the same PR.

## Branching and commits

- `main` is the integration branch; CI runs on pushes to `main` and on every pull request.
- Work on a topic branch created from `main`, for example `feat/osd-position`, `fix/tray-duplicate-window` or `docs/contributing`.
- Commit messages follow Conventional Commits. The full rules are in
  [`gu_a_de_reglas_para_commits.md`](gu_a_de_reglas_para_commits.md). Summary:

```text
<type>[optional scope]: <short description>

[optional body: what and why]

[optional footer: BREAKING CHANGE or issue references]
```

- **Types:** `feat`, `fix`, `refactor`, `docs`, `style`, `perf`, `ci`, `build`, `chore`, `test`.
- **Language:** English, imperative mood ("add", not "added"), lowercase after the colon, no trailing period,
  50 characters or fewer for the title (72 at most).
- **Scopes:** `audio`, `ui`, `tray`, `services`, `viewmodels`, `i18n`, `assets`.
- **Atomic commits:** one logical change per commit; do not mix code with unrelated docs.
- **Breaking changes:** add `!` before the colon (`feat(settings)!: ...`) and explain the impact in the body.

Examples:

```text
feat(i18n): add English and Spanish language selector
fix(tray): prevent duplicate window instances on double click
ci: configure GitHub Actions release workflow with changelog
```

## Pull requests

1. Fork the repository and create your branch from `main`.
2. Keep the PR focused on one change. Open an issue first for large features or architectural changes.
3. Make sure `dotnet build -c Release` succeeds without new warnings.
4. Test manually what you touched. Depending on the change, check:
   - Master volume, mute and the − / + buttons, and the level meter.
   - The per-app mixer: sliders, mute, favorites, apps opening and closing.
   - Switching the output device and plugging or unplugging a device.
   - Presets: save, apply, delete, apply from the tray, "(modified)" indicator.
   - Global hotkeys, the OSD and the Settings window (including invalid and duplicate hotkeys).
   - Light and dark themes, and both English and Spanish.
   - Start with Windows (`--hidden`) and single-instance behavior.
5. Update the documentation when behavior changes: `README.md` **and** `README.es.md`.
6. Add an entry under `## [Unreleased]` in [`CHANGELOG.md`](CHANGELOG.md) for any user-visible change.
7. Open the PR with a Conventional Commits style title and describe what changed, why, and how you tested it.
   Include screenshots for UI changes (both themes if possible).

Maintainers may ask for changes; please keep discussions respectful and constructive.

## Releases (maintainers)

Releases are built by `.github/workflows/release.yml` when a tag starting with `v` is pushed.
The version comes from the tag (the `Version` in `Knobby.csproj` is only the local default).

1. In `CHANGELOG.md`, rename `## [Unreleased]` to `## [X.Y.Z] - YYYY-MM-DD`, add a new empty `## [Unreleased]`
   above it and update the link references.
2. Commit the change (for example, `chore: prepare release vX.Y.Z`).
3. Create and push the tag:

   ```powershell
   git tag vX.Y.Z
   git push origin vX.Y.Z
   ```

4. The workflow publishes both `win-x64` variants plus `SHA256SUMS.txt`. The release notes start with the matching
   `CHANGELOG.md` section, followed by GitHub's auto-generated notes. A tag with a suffix (`vX.Y.Z-beta.1`)
   is marked as a pre-release.

Versioning follows [Semantic Versioning](https://semver.org/): `feat` → minor, `fix` and `perf` → patch,
and a breaking change → major.

## License

By contributing, you agree that your contributions will be licensed under the [MIT License](LICENSE).
