using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace VolumeControl.Services;

public sealed class AppState
{
    [JsonPropertyName("volume")] public int Volume { get; set; } = 100;
    [JsonPropertyName("muted")] public bool Muted { get; set; }
}

public sealed class AppPreset
{
    [JsonPropertyName("master")] public int? Master { get; set; }
    [JsonPropertyName("apps")] public Dictionary<string, AppState> Apps { get; set; } = new();
}

/// <summary>Mismo formato JSON que la versión Python, así se conservan presets y favoritas.</summary>
public sealed class SettingsData
{
    [JsonPropertyName("pinned")] public List<string> Pinned { get; set; } = new();
    [JsonPropertyName("presets")] public Dictionary<string, AppPreset> Presets { get; set; } = new();
    [JsonPropertyName("window_height")] public int? WindowHeight { get; set; }
    [JsonPropertyName("window_pos")] public int[]? WindowPos { get; set; }
}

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
        catch { /* sin archivo o dañado: valores por defecto */ }
        Data.Pinned ??= new();
        Data.Presets ??= new();
    }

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
