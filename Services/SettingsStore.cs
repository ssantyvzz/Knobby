using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Knobby.Services;

/// <summary>EN: Volume and mute state of one app inside a preset. ES: Volumen y silencio de una app dentro de un preset.</summary>
public sealed class AppState
{
    [JsonPropertyName("volume")] public int Volume { get; set; } = 100;
    [JsonPropertyName("muted")] public bool Muted { get; set; }
}

/// <summary>EN: A saved mixer state: optional master volume plus per-app states. ES: Un estado guardado del mezclador: volumen maestro opcional y estado por app.</summary>
public sealed class AppPreset
{
    [JsonPropertyName("master")] public int? Master { get; set; }
    [JsonPropertyName("apps")] public Dictionary<string, AppState> Apps { get; set; } = new();
}

/// <summary>
/// EN: Preferences editable from the Settings window.
/// ES: Preferencias editables desde la ventana de configuración.
/// </summary>
public sealed class UserPreferences
{
    [JsonPropertyName("hotkey_toggle")] public string HotkeyToggle { get; set; } = Config.HotkeyToggle;
    [JsonPropertyName("hotkey_volume_up")] public string HotkeyVolumeUp { get; set; } = Config.HotkeyVolumeUp;
    [JsonPropertyName("hotkey_volume_down")] public string HotkeyVolumeDown { get; set; } = Config.HotkeyVolumeDown;
    [JsonPropertyName("hotkey_mute")] public string HotkeyMute { get; set; } = Config.HotkeyMute;
    [JsonPropertyName("hotkey_step")] public int HotkeyStep { get; set; } = Config.HotkeyStep;
    [JsonPropertyName("button_step")] public int ButtonStep { get; set; } = Config.Step;
    [JsonPropertyName("hide_on_focus_loss")] public bool HideOnFocusLoss { get; set; } = Config.HideOnFocusLoss;
    [JsonPropertyName("remember_position")] public bool RememberPosition { get; set; } = Config.RememberPosition;
    [JsonPropertyName("show_osd")] public bool ShowOsd { get; set; } = true;
    [JsonPropertyName("theme")] public string Theme { get; set; } = "system"; // system, light o dark
    [JsonPropertyName("language")] public string Language { get; set; } = "system"; // system, en o es

    public UserPreferences Clone() => (UserPreferences)MemberwiseClone();

    /// <summary>
    /// EN: Fixes missing or out-of-range values (e.g. a hand-edited file).
    /// ES: Corrige valores ausentes o fuera de rango (archivo editado a mano).
    /// </summary>
    public void Normalize()
    {
        HotkeyToggle ??= "";
        HotkeyVolumeUp ??= "";
        HotkeyVolumeDown ??= "";
        HotkeyMute ??= "";
        HotkeyStep = Math.Clamp(HotkeyStep, 1, 20);
        ButtonStep = Math.Clamp(ButtonStep, 1, 50);
        Theme = Theme is "light" or "dark" ? Theme : "system";
        Language = Language is "en" or "es" ? Language : "system";
    }
}

/// <summary>
/// EN: Root of settings.json: same JSON format as the Python version plus the "preferences" section.
/// ES: Raíz de settings.json: mismo formato JSON que la versión Python más la sección "preferences".
/// </summary>
public sealed class SettingsData
{
    [JsonPropertyName("pinned")] public List<string> Pinned { get; set; } = new();
    [JsonPropertyName("presets")] public Dictionary<string, AppPreset> Presets { get; set; } = new();
    [JsonPropertyName("window_height")] public int? WindowHeight { get; set; }
    [JsonPropertyName("window_pos")] public int[]? WindowPos { get; set; }
    [JsonPropertyName("preferences")] public UserPreferences Preferences { get; set; } = new();
}

/// <summary>
/// EN: Loads and saves settings.json. A missing or corrupt file falls back to defaults.
/// ES: Carga y guarda settings.json. Si falta o está dañado se usan los valores por defecto.
/// </summary>
public sealed class SettingsStore
{
    private static readonly JsonSerializerOptions Options = new()
    {
        WriteIndented = true,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
    };

    private readonly string _path;
    public SettingsData Data { get; private set; } = new();

    public SettingsStore(string? path = null)
    {
        _path = path ?? Path.Combine(AppPaths.DataDir, "settings.json");
        Load();
    }

    private void Load()
    {
        try
        {
            var loaded = JsonSerializer.Deserialize<SettingsData>(File.ReadAllText(_path));
            if (loaded is not null) Data = loaded;
        }
        catch { /* EN: no file or corrupt: defaults. ES: sin archivo o dañado: valores por defecto. */ }

        // EN: JSON "null" values would bypass the property initializers.
        // ES: Los valores "null" del JSON se saltan los inicializadores de las propiedades.
        Data.Pinned ??= new();
        Data.Presets ??= new();
        Data.Preferences ??= new();
        Data.Preferences.Normalize();
    }

    /// <summary>
    /// EN: Atomic save: writes a temp file and then replaces the original.
    /// ES: Guardado atómico: escribe un archivo temporal y luego reemplaza el original.
    /// </summary>
    public void Save()
    {
        try
        {
            var tmp = _path + ".tmp";
            File.WriteAllText(tmp, JsonSerializer.Serialize(Data, Options));
            File.Move(tmp, _path, overwrite: true);
        }
        catch (Exception ex) { Log.Error("No se pudieron guardar las preferencias", ex); }
    }
}
