using System;
using System.Collections.Generic;
using System.Linq;
using VolumeControl.ViewModels;

namespace VolumeControl.Services;

/// <summary>Almacén y lógica de presets (sin nada de interfaz).</summary>
public sealed class PresetService
{
    private readonly SettingsStore _store;

    public PresetService(SettingsStore store) => _store = store;

    public List<string> Names() =>
        _store.Data.Presets.Keys.OrderBy(n => n, StringComparer.OrdinalIgnoreCase).ToList();

    public AppPreset? Get(string name) =>
        _store.Data.Presets.TryGetValue(name, out var p) ? p : null;

    public void Save(string name, AppPreset preset)
    {
        _store.Data.Presets[name] = preset; // mismo nombre = actualiza
        _store.Save();
    }

    public void Delete(string name)
    {
        if (_store.Data.Presets.Remove(name)) _store.Save();
    }

    public AppPreset Capture(int masterVolume, IEnumerable<AppRowViewModel> rows)
    {
        var preset = new AppPreset { Master = masterVolume };
        foreach (var row in rows)
        {
            try { preset.Apps[row.Name] = new AppState { Volume = row.Group.GetVolume(), Muted = row.Group.IsMuted() }; }
            catch { /* la sesión desapareció */ }
        }
        return preset;
    }

    /// <summary>¿Los volúmenes actuales coinciden con el preset? (solo apps abiertas)</summary>
    public bool Matches(AppPreset preset, int masterVolume, IReadOnlyDictionary<string, AppRowViewModel> rows)
    {
        if (preset.Master is int m && Math.Abs(m - masterVolume) > 1) return false;
        foreach (var (app, cfg) in preset.Apps)
        {
            if (!rows.TryGetValue(app, out var row)) continue;
            if (Math.Abs(cfg.Volume - row.Volume) > 1) return false;
            if (cfg.Muted != row.IsMuted) return false;
        }
        return true;
    }
}
