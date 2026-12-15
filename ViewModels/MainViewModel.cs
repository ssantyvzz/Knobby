using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading;
using System.Windows.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Knobby.Services;

namespace Knobby.ViewModels;

/// <summary>
/// EN: Main window state: master volume, output device, per-app mixer rows, presets and help.
/// It never references the window: the window hands it delegates and events.
/// ES: Estado de la ventana principal: volumen maestro, dispositivo de salida, filas del mezclador,
/// presets y ayuda. Nunca referencia la ventana: la ventana le entrega delegados y eventos.
/// </summary>
public sealed partial class MainViewModel : InteractiveViewModel, IDisposable
{
    private readonly AudioController _audio;
    private readonly SettingsStore _settings;
    private readonly PresetService _presets;
    private readonly IconProvider _icons;
    private readonly Dispatcher _dispatcher = Dispatcher.CurrentDispatcher;
    private readonly HashSet<string> _pinned;
    private readonly Dictionary<string, AppRowViewModel> _rowMap = new();

    private readonly DispatcherTimer _masterTimer = new();
    private readonly DispatcherTimer _sessionsTimer = new();
    private readonly DispatcherTimer _metersTimer = new();
    private readonly DispatcherTimer _flashTimer = new();

    private Dictionary<string, string> _deviceMap = new(); // EN: label → device id. ES: etiqueta → id del dispositivo.
    private string? _selectedId;
    private string? _currentPreset;
    private bool _syncing, _refreshingDevices;
    private int _ticks, _masterPending, _devicesPending;

    // ---------- Bound state / Estado enlazado a la vista ----------
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(MuteGlyph))]
    private int _volume;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(MuteGlyph))]
    [NotifyPropertyChangedFor(nameof(MuteTooltip))]
    private bool _isMuted;

    [ObservableProperty] private double _meterLevel;
    [ObservableProperty] private string? _selectedDevice;
    [ObservableProperty] private string? _selectedPreset;
    [ObservableProperty] private string _presetText = Loc.Get("Preset_Empty");
    [ObservableProperty] private string _statusText = "";
    [ObservableProperty] private string _trayTooltip = Config.AppTitle;
    [ObservableProperty] private bool _isHelpVisible;
    [ObservableProperty] private string _helpText = "";

    public ObservableCollection<string> Devices { get; } = new();
    public ObservableCollection<string> PresetNames { get; } = new();
    public ObservableCollection<AppRowViewModel> Rows { get; } = new();

    public string MuteGlyph => VolumeIcons.Symbol(Volume, IsMuted);
    public string MuteTooltip => Loc.Get(IsMuted ? "Audio_Unmute" : "Audio_Mute");

    private UserPreferences Prefs => _settings.Data.Preferences;
    public string StepDownTooltip => Loc.Format("Main_StepDown", Prefs.ButtonStep);
    public string StepUpTooltip => Loc.Format("Main_StepUp", Prefs.ButtonStep);

    // ---------- Window touch points (no window reference) / Puntos de contacto con la ventana ----------
    /// <summary>EN: Kept up to date by the window; hidden means no polling. ES: La ventana lo mantiene al día; oculta significa sin sondeo.</summary>
    public bool IsWindowVisible { get; set; }

    private IReadOnlyList<string> _hotkeyHelp = Array.Empty<string>();

    /// <summary>EN: Hotkey lines shown in the help card; rebuilds the text if the card is open. ES: Líneas de atajos de la ayuda; rehace el texto si la ayuda está abierta.</summary>
    public IReadOnlyList<string> HotkeyHelp
    {
        get => _hotkeyHelp;
        set
        {
            _hotkeyHelp = value;
            if (IsHelpVisible) HelpText = BuildHelpText();
        }
    }

    /// <summary>EN: Asks the user for a preset name (null = cancelled). ES: Pide al usuario el nombre del preset (null = cancelado).</summary>
    public Func<string?> AskPresetName { get; set; } = () => null;

    /// <summary>EN: Tray balloon text (presets applied while the window is hidden). ES: Texto de la notificación de bandeja (presets aplicados con la ventana oculta).</summary>
    public event Action<string>? Notification;

    /// <summary>EN: Volume and mute state after a hotkey, to show the OSD. ES: Volumen y silencio tras un atajo, para mostrar el OSD.</summary>
    public event Action<int, bool>? OsdRequested;

    /// <summary>EN: The window opens the settings dialog. ES: La ventana abre el diálogo de configuración.</summary>
    public Action? ShowSettings { get; set; }

    [RelayCommand]
    private void OpenSettings() => ShowSettings?.Invoke();

    /// <summary>EN: Preferences changed: refreshes the texts that depend on them. ES: Las preferencias cambiaron: se refrescan los textos que dependen de ellas.</summary>
    public void OnPreferencesChanged() => RaiseStepTooltipsChanged();

    private void RaiseStepTooltipsChanged()
    {
        OnPropertyChanged(nameof(StepDownTooltip));
        OnPropertyChanged(nameof(StepUpTooltip));
    }

    // ---------- Lifecycle / Ciclo de vida ----------
    internal MainViewModel(AudioController audio, SettingsStore settings, PresetService presets, IconProvider icons)
    {
        _audio = audio;
        _settings = settings;
        _presets = presets;
        _icons = icons;
        _pinned = new HashSet<string>(settings.Data.Pinned);

        _audio.MasterChanged += OnMasterChangedExternally;
        _audio.DevicesChanged += OnDevicesChangedExternally;
        Loc.LanguageChanged += OnLanguageChanged;

        _masterTimer.Interval = TimeSpan.FromMilliseconds(Config.MasterSafetyPollMs);
        _masterTimer.Tick += (_, _) => SyncMasterSafe(); // EN: safety net; events do the real work. ES: red de seguridad; lo normal llega por eventos.
        _sessionsTimer.Interval = TimeSpan.FromMilliseconds(Config.SessionsPollMs);
        _sessionsTimer.Tick += (_, _) => PollSessions();
        _metersTimer.Interval = TimeSpan.FromMilliseconds(Config.MeterPollMs);
        _metersTimer.Tick += (_, _) => PollMeters();
        _flashTimer.Interval = TimeSpan.FromMilliseconds(Config.FlashMs);
        _flashTimer.Tick += (_, _) => { _flashTimer.Stop(); StatusText = ""; };
    }

    public void Start()
    {
        RefreshDevices();
        RefreshPresets();
        RefreshSessions();
        SyncMasterSafe();
        UpdateTrayTooltip();
        _masterTimer.Start();
        _sessionsTimer.Start();
        _metersTimer.Start();
    }

    public void Dispose()
    {
        _masterTimer.Stop();
        _sessionsTimer.Stop();
        _metersTimer.Stop();
        _flashTimer.Stop();
        _audio.MasterChanged -= OnMasterChangedExternally;
        _audio.DevicesChanged -= OnDevicesChangedExternally;
        Loc.LanguageChanged -= OnLanguageChanged;
        _audio.Dispose();
    }

    /// <summary>
    /// EN: The window was just shown: updates what is not polled while hidden.
    /// ES: La ventana se acaba de mostrar: se actualiza lo que no se sondea estando oculta.
    /// </summary>
    public void RefreshOnShow()
    {
        RefreshDevicesSafe();
        RefreshSessions();
    }

    // ---------- Language / Idioma ----------
    private void OnLanguageChanged()
    {
        OnPropertyChanged(nameof(MuteTooltip));
        RaiseStepTooltipsChanged();
        UpdateTrayTooltip();
        RefreshPresetText();
        RefreshDevicesSafe();
        if (IsHelpVisible) HelpText = BuildHelpText();
        _flashTimer.Stop();
        StatusText = ""; // EN: the temporary notice was in the old language. ES: el aviso temporal estaba en el idioma anterior.
        foreach (var row in Rows) row.RefreshLanguage();
    }

    // ---------- Master volume / Volumen maestro ----------
    /// <summary>
    /// EN: The slider and the buttons write here: a change made by the user (not by Windows).
    /// ES: El slider y los botones escriben aquí: cambio hecho por el usuario (no por Windows).
    /// </summary>
    partial void OnVolumeChanged(int value)
    {
        if (_syncing) return;
        Touch();
        try { ApplyVolume(value); } catch (Exception ex) { Log.Error("Error al cambiar el volumen", ex); }
    }

    private void ApplyVolume(int percent)
    {
        _audio.SetVolume(percent);
        if (percent > 0 && _audio.IsMuted())
        {
            _audio.SetMuted(false); // EN: raising the volume unmutes. ES: al subir el volumen se quita el silencio.
            IsMuted = false;
        }
        UpdatePresetBadge();
        UpdateTrayTooltip();
    }

    [RelayCommand]
    private void StepDown() => Volume = Math.Clamp(Volume - Prefs.ButtonStep, 0, 100);

    [RelayCommand]
    private void StepUp() => Volume = Math.Clamp(Volume + Prefs.ButtonStep, 0, 100);

    [RelayCommand]
    private void ToggleMute()
    {
        try
        {
            bool muted = !_audio.IsMuted();
            _audio.SetMuted(muted);
            IsMuted = muted;
            UpdateTrayTooltip();
        }
        catch (Exception ex) { Log.Error("Error al silenciar", ex); }
    }

    private void UpdateTrayTooltip() =>
        TrayTooltip = IsMuted ? Loc.Get("Tray_Muted") : Loc.Format("Tray_Volume", Volume);

    // ---------- Global hotkeys (work with the window hidden) / Atajos globales (con la ventana oculta) ----------
    public void StepFromHotkey(int delta)
    {
        SyncMasterSafe(); // EN: start from the real Windows value. ES: se parte del valor real de Windows.
        Volume = Math.Clamp(Volume + delta, 0, 100); // EN: the setter applies it and unmutes if it rises. ES: el setter lo aplica y quita el silencio si sube.
        OsdRequested?.Invoke(Volume, IsMuted);
    }

    public void ToggleMuteFromHotkey()
    {
        ToggleMute();
        OsdRequested?.Invoke(Volume, IsMuted);
    }

    // ---------- Windows events (arrive on COM threads) / Eventos de Windows (llegan desde hilos de COM) ----------
    // EN: Only the work is queued to the UI thread; repeated notifications are coalesced into one.
    // ES: Solo se encola el trabajo en el hilo de la UI; los avisos repetidos se agrupan en uno.
    private void OnMasterChangedExternally()
    {
        if (Interlocked.Exchange(ref _masterPending, 1) != 0) return;
        _dispatcher.BeginInvoke(() =>
        {
            Interlocked.Exchange(ref _masterPending, 0);
            SyncMasterSafe();
        });
    }

    private void OnDevicesChangedExternally()
    {
        if (Interlocked.Exchange(ref _devicesPending, 1) != 0) return;
        _dispatcher.BeginInvoke(() =>
        {
            Interlocked.Exchange(ref _devicesPending, 0);
            HandleDeviceChange();
        }, DispatcherPriority.Background);
    }

    private void HandleDeviceChange()
    {
        try
        {
            _audio.Reconnect(); // EN: resubscribes to the new device events. ES: vuelve a suscribirse a los eventos del nuevo dispositivo.
            if (!DefaultDeviceChanged() && IsWindowVisible) RefreshDevices();
            if (IsWindowVisible) RefreshSessions();
        }
        catch (Exception ex) { Log.Error("Error al procesar un cambio de dispositivo", ex); }
    }

    // ---------- Polling: detects changes made outside the app / Sondeos: cambios hechos fuera de la app ----------
    private void SyncMasterSafe()
    {
        try { SyncMaster(); }
        catch { try { _audio.Reconnect(); } catch { } }
    }

    /// <summary>
    /// EN: Copies Windows master volume and mute into the view model without writing them back.
    /// ES: Copia el volumen y el silencio maestro de Windows al view model sin reescribirlos.
    /// </summary>
    private void SyncMaster()
    {
        int volume = _audio.GetVolume();
        bool muted = _audio.IsMuted();
        bool changed = false;
        _syncing = true;
        try
        {
            if (volume != Volume && !Interacting) { Volume = volume; changed = true; }
            if (muted != IsMuted) { IsMuted = muted; changed = true; }
        }
        finally { _syncing = false; }
        if (changed) UpdateTrayTooltip();
    }

    private void PollSessions()
    {
        _ticks++;
        if (!IsWindowVisible) return; // EN: the audio API is not touched while hidden. ES: con la ventana oculta no se toca la API de audio.
        if (_ticks % Config.DevicePollEvery == 0) RefreshDevicesSafe();
        RefreshSessions();
        UpdatePresetBadge();
    }

    private void PollMeters()
    {
        if (!IsWindowVisible) return;
        MeterLevel = MeterMath.Next(MeterLevel, _audio.GetMasterPeak());
        foreach (var row in Rows) row.UpdateMeter();
    }

    // ---------- Devices / Dispositivos ----------
    private void RefreshDevices()
    {
        var map = new Dictionary<string, string>();
        foreach (var (id, name) in _audio.ListDevices())
        {
            string label = name; int n = 2;
            while (map.ContainsKey(label)) label = $"{name} ({n++})"; // EN: disambiguates equal names. ES: distingue nombres repetidos.
            map[label] = id;
        }
        _deviceMap = map;

        var labels = map.Keys.ToList();
        if (labels.Count == 0) labels.Add(Loc.Get("Device_Default"));

        _refreshingDevices = true;
        try
        {
            // EN: The list is only touched if it changed: modifying it closes an open dropdown.
            // ES: Solo se toca la lista si cambió: modificarla cierra el desplegable abierto.
            if (!Devices.SequenceEqual(labels))
            {
                Devices.Clear();
                foreach (var l in labels) Devices.Add(l);
            }
            SelectedDevice = map.FirstOrDefault(kv => kv.Value == _selectedId).Key ?? Loc.Get("Device_Default");
        }
        finally { _refreshingDevices = false; }
    }

    private void RefreshDevicesSafe()
    {
        try { RefreshDevices(); } catch (Exception ex) { Log.Error("Error al actualizar los dispositivos", ex); }
    }

    /// <summary>EN: The user picked another device in the dropdown. ES: El usuario eligió otro dispositivo en el desplegable.</summary>
    partial void OnSelectedDeviceChanged(string? value)
    {
        if (_refreshingDevices || value is null) return;
        if (!_deviceMap.TryGetValue(value, out var id) || id == _selectedId) return;

        if (_audio.SetDefaultDevice(id))
        {
            Flash(Loc.Format("Device_Switched", value));
            RefreshSessions(); // EN: detects the change and reloads master and apps. ES: detecta el cambio y recarga maestro y apps.
        }
        else
        {
            Flash(Loc.Get("Device_SwitchFailed"));
            RefreshDevices();
        }
    }

    /// <summary>
    /// EN: True (after resetting the view) if the Windows default output differs from the one shown.
    /// ES: True (tras reiniciar la vista) si la salida predeterminada de Windows difiere de la mostrada.
    /// </summary>
    private bool DefaultDeviceChanged()
    {
        if (_audio.DeviceId == _selectedId) return false;
        _selectedId = _audio.DeviceId;
        ResetForDeviceChange();
        return true;
    }

    private void ResetForDeviceChange()
    {
        Rows.Clear();
        _rowMap.Clear();
        SyncMasterSafe();
        RefreshDevicesSafe();
    }

    // ---------- Mixer rows / Filas del mezclador ----------
    private void RefreshSessions()
    {
        try
        {
            _audio.Reconnect(); // EN: in case the default device changed. ES: por si cambió el dispositivo predeterminado.
            DefaultDeviceChanged();
            UpdateRows(_audio.GetAppGroups());
        }
        catch { /* EN: devices and sessions can vanish at any time. ES: dispositivos y sesiones pueden desaparecer en cualquier momento. */ }
    }

    /// <summary>EN: Adds, updates and removes rows to match the current app groups. ES: Añade, actualiza y quita filas para igualar los grupos de apps actuales.</summary>
    private void UpdateRows(List<AppGroup> groups)
    {
        var names = groups.Select(g => g.Name).ToHashSet();
        foreach (var name in _rowMap.Keys.Where(n => !names.Contains(n)).ToList())
        {
            Rows.Remove(_rowMap[name]);
            _rowMap.Remove(name);
        }

        foreach (var group in groups)
        {
            if (!_rowMap.TryGetValue(group.Name, out var row))
            {
                row = new AppRowViewModel(group, _icons.Get(group), _pinned.Contains(group.Name));
                row.StateChanged += UpdatePresetBadge;
                row.PinToggled += OnPinToggled;
                _rowMap[group.Name] = row;
                Rows.Add(row);
            }
            else row.Group = group;
            row.Sync();
        }
        ApplyOrder();
    }

    /// <summary>
    /// EN: Favorites first, then "System sounds", then alphabetical. Rows are moved in place (no Clear) so the list does not flicker.
    /// ES: Favoritas primero, luego "Sonidos del sistema" y el resto alfabético. Las filas se mueven sin vaciar la lista para que no parpadee.
    /// </summary>
    private void ApplyOrder()
    {
        var desired = Rows
            .OrderBy(r => !_pinned.Contains(r.Name))
            .ThenBy(r => r.Name != Config.SystemSoundsName)
            .ThenBy(r => r.Name, StringComparer.OrdinalIgnoreCase)
            .ToList();
        for (int i = 0; i < desired.Count; i++)
        {
            int current = Rows.IndexOf(desired[i]);
            if (current != i) Rows.Move(current, i);
        }
    }

    private void OnPinToggled(AppRowViewModel row)
    {
        if (row.IsPinned) _pinned.Add(row.Name); else _pinned.Remove(row.Name);
        _settings.Data.Pinned = _pinned.OrderBy(n => n, StringComparer.OrdinalIgnoreCase).ToList();
        _settings.Save();
        ApplyOrder();
    }

    // ---------- Status line / Línea de estado ----------
    /// <summary>EN: Shows a temporary message under the presets. ES: Muestra un mensaje temporal bajo los presets.</summary>
    private void Flash(string text)
    {
        StatusText = text;
        _flashTimer.Stop();
        _flashTimer.Start();
    }

    // ---------- Presets ----------
    private void RefreshPresets()
    {
        var names = _presets.Names();
        if (_currentPreset is not null && !names.Contains(_currentPreset)) _currentPreset = null;

        PresetNames.Clear();
        foreach (var n in names) PresetNames.Add(n);

        RefreshPresetText();
    }

    private void RefreshPresetText()
    {
        var names = _presets.Names();
        PresetText = _currentPreset ?? (names.Count > 0 ? Loc.Get("Preset_Placeholder") : Loc.Get("Preset_Empty"));
        UpdatePresetBadge();
    }

    /// <summary>
    /// EN: The dropdown shows the active preset and flags it when the current state no longer matches.
    /// ES: El desplegable muestra el preset activo y avisa si ya no coincide.
    /// </summary>
    private void UpdatePresetBadge()
    {
        if (_currentPreset is null) return;
        var preset = _presets.Get(_currentPreset);
        if (preset is null) return;
        PresetText = _presets.Matches(preset, Volume, _rowMap)
            ? _currentPreset
            : Loc.Format("Preset_Modified", _currentPreset);
    }

    /// <summary>EN: The user picked a preset in the dropdown. ES: El usuario eligió un preset en el desplegable.</summary>
    partial void OnSelectedPresetChanged(string? value)
    {
        if (value is null) return;
        _currentPreset = value;
        Flash(ApplyPreset(value));
        SelectedPreset = null; // EN: so choosing the same preset again still works. ES: así volver a elegir el mismo preset sigue funcionando.
        // EN: The ComboBox clears its text when it loses the selection: our text is published again.
        // ES: El ComboBox borra su texto al perder la selección: se vuelve a publicar el nuestro.
        _dispatcher.BeginInvoke(() => OnPropertyChanged(nameof(PresetText)));
    }

    /// <summary>EN: Applies a preset and returns the message to show. ES: Aplica un preset y devuelve el mensaje a mostrar.</summary>
    private string ApplyPreset(string name)
    {
        var preset = _presets.Get(name);
        if (preset is null) return Loc.Format("Preset_ApplyFailed", name);
        _currentPreset = name;

        List<string> missing;
        try { missing = ApplyToMixer(preset); }
        catch (Exception ex)
        {
            Log.Error($"Error al aplicar el preset {name}", ex);
            return Loc.Format("Preset_ApplyFailed", name);
        }

        string text = Loc.Format("Preset_Applied", name);
        if (missing.Count > 0)
            text += " " + Loc.Format("Preset_NotOpen",
                string.Join(", ", missing.Take(3)) + (missing.Count > 3 ? "…" : ""));
        UpdatePresetBadge();
        return text;
    }

    /// <summary>
    /// EN: Writes the preset to the master and to each open app. Returns the apps that are not open.
    /// ES: Escribe el preset en el maestro y en cada app abierta. Devuelve las apps que no están abiertas.
    /// </summary>
    private List<string> ApplyToMixer(AppPreset preset)
    {
        var missing = new List<string>();
        if (preset.Master is int master)
            Volume = Math.Clamp(master, 0, 100); // EN: the setter applies it to Windows. ES: el setter lo aplica a Windows.

        foreach (var (app, cfg) in preset.Apps)
        {
            if (!_rowMap.TryGetValue(app, out var row)) { missing.Add(app); continue; }
            row.Apply(Math.Clamp(cfg.Volume, 0, 100), cfg.Muted);
        }
        return missing;
    }

    /// <summary>EN: From the tray menu, with the window open or hidden. ES: Desde el menú de la bandeja, con la ventana abierta u oculta.</summary>
    public void ApplyPresetFromTray(string name)
    {
        if (!IsWindowVisible) RefreshSessions(); // EN: the list is not updated while hidden. ES: con la ventana oculta la lista no se actualiza.
        string text = ApplyPreset(name);
        if (IsWindowVisible) Flash(text);
        else Notification?.Invoke(text);
    }

    [RelayCommand]
    private void SavePreset()
    {
        string name = (AskPresetName() ?? "").Trim();
        if (name.Length == 0) return;

        AppPreset preset;
        try { preset = _presets.Capture(_audio.GetVolume(), Rows); }
        catch { Flash(Loc.Get("Preset_ReadFailed")); return; }

        _presets.Save(name, preset);
        _currentPreset = name;
        RefreshPresets();
        Flash(Loc.Format("Preset_Saved", name, preset.Apps.Count));
    }

    [RelayCommand]
    private void DeletePreset()
    {
        if (_currentPreset is null) { Flash(Loc.Get("Preset_ChooseToDelete")); return; }
        string name = _currentPreset;
        _presets.Delete(name);
        _currentPreset = null;
        RefreshPresets();
        Flash(Loc.Format("Preset_Deleted", name));
    }

    // ---------- Help / Ayuda ----------
    [RelayCommand]
    private void ToggleHelp()
    {
        if (!IsHelpVisible) HelpText = BuildHelpText(); // EN: the hotkey state may have changed. ES: el estado del atajo pudo cambiar.
        IsHelpVisible = !IsHelpVisible;
    }

    private string BuildHelpText()
    {
        var lines = new List<string>
        {
            Loc.Get("Help_Device"),
            Loc.Get("Help_DoubleClick"),
            Loc.Get("Help_Wheel"),
            Loc.Get("Help_Star"),
            Loc.Get("Help_Presets"),
        };
        lines.AddRange(HotkeyHelp);
        lines.Add(Loc.Get("Help_Tray"));
        return string.Join("\n", lines.Select(l => "•  " + l));
    }
}
