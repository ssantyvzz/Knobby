using System;
using System.Collections.Generic;
using System.Linq;
using Knobby.ViewModels;

namespace Knobby.Services;

/// <summary>
/// EN: Preset storage and logic (no UI).
/// ES: Almacén y lógica de presets (sin nada de interfaz).
/// </summary>
public sealed class PresetService
{
    /// <summary>EN: Volume difference (in %) still considered "the same". ES: Diferencia de volumen (en %) que aún se considera "igual".</summary>
    private const int MatchTolerance = 1;

    private readonly SettingsStore _store;

    public PresetService(SettingsStore store) => _store = store;

    /// <summary>EN: Preset names, sorted case-insensitively. ES: Nombres de presets, ordenados sin distinguir mayúsculas.</summary>
    public List<string> Names() =>
        _store.Data.Presets.Keys.OrderBy(n => n, StringComparer.OrdinalIgnoreCase).ToList();

    public AppPreset? Get(string name) =>
        _store.Data.Presets.TryGetValue(name, out var preset) ? preset : null;

    /// <summary>EN: Saves a preset; the same name overwrites it. ES: Guarda un preset; el mismo nombre lo actualiza.</summary>
    public void Save(string name, AppPreset preset)
    {
        _store.Data.Presets[name] = preset;
        _store.Save();
    }

    public void Delete(string name)
    {
        if (_store.Data.Presets.Remove(name)) _store.Save();
    }

    /// <summary>
    /// EN: Snapshot of the master volume and every app row. Rows whose session vanished are skipped.
    /// ES: Instantánea del volumen maestro y de cada fila de app. Se omiten las filas cuya sesión desapareció.
    /// </summary>
    public AppPreset Capture(int masterVolume, IEnumerable<AppRowViewModel> rows)
    {
        var preset = new AppPreset { Master = masterVolume };
        foreach (var row in rows)
        {
            try { preset.Apps[row.Name] = new AppState { Volume = row.Group.GetVolume(), Muted = row.Group.IsMuted() }; }
            catch { /* EN: the session disappeared. ES: la sesión desapareció. */ }
        }
        return preset;
    }

    /// <summary>
    /// EN: Do the current volumes match the preset? Only apps that are currently open are compared.
    /// ES: ¿Los volúmenes actuales coinciden con el preset? Solo se comparan las apps abiertas.
    /// </summary>
    public bool Matches(AppPreset preset, int masterVolume, IReadOnlyDictionary<string, AppRowViewModel> rows)
    {
        if (preset.Master is int master && Math.Abs(master - masterVolume) > MatchTolerance) return false;
        foreach (var (app, saved) in preset.Apps)
        {
            if (!rows.TryGetValue(app, out var row)) continue;
            if (Math.Abs(saved.Volume - row.Volume) > MatchTolerance) return false;
            if (saved.Muted != row.IsMuted) return false;
        }
        return true;
    }
}
