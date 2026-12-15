using System;
using System.Linq;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Knobby.Services;

namespace Knobby.ViewModels;

/// <summary>
/// EN: Edits a copy of the preferences; they are only applied when Save is pressed.
/// ES: Edita una copia de las preferencias; solo se aplican al pulsar Guardar.
/// </summary>
public sealed partial class SettingsViewModel : ObservableObject
{
    [ObservableProperty] private string _hotkeyToggle = "";
    [ObservableProperty] private string _hotkeyVolumeUp = "";
    [ObservableProperty] private string _hotkeyVolumeDown = "";
    [ObservableProperty] private string _hotkeyMute = "";
    [ObservableProperty] private int _hotkeyStep;
    [ObservableProperty] private int _buttonStep;
    [ObservableProperty] private bool _hideOnFocusLoss;
    [ObservableProperty] private bool _rememberPosition;
    [ObservableProperty] private bool _showOsd;
    [ObservableProperty] private bool _startWithWindows;
    [ObservableProperty] private int _selectedThemeIndex;    // 0 system/sistema, 1 light/claro, 2 dark/oscuro
    [ObservableProperty] private int _selectedLanguageIndex; // 0 system/sistema, 1 English, 2 Español
    [ObservableProperty] private string _errorText = "";

    /// <summary>EN: Resulting preferences (only after Save). ES: Preferencias resultantes (solo tras Guardar).</summary>
    public UserPreferences? Result { get; private set; }

    /// <summary>EN: Asks the window to close: true = saved, false = cancelled. ES: Pide cerrar la ventana: true = guardado, false = cancelado.</summary>
    public event Action<bool>? CloseRequested;

    public SettingsViewModel(UserPreferences current, bool startWithWindows)
    {
        Load(current);
        StartWithWindows = startWithWindows;
    }

    /// <summary>EN: Copies preferences into the editable fields. ES: Copia las preferencias a los campos editables.</summary>
    private void Load(UserPreferences p)
    {
        HotkeyToggle = p.HotkeyToggle;
        HotkeyVolumeUp = p.HotkeyVolumeUp;
        HotkeyVolumeDown = p.HotkeyVolumeDown;
        HotkeyMute = p.HotkeyMute;
        HotkeyStep = p.HotkeyStep;
        ButtonStep = p.ButtonStep;
        HideOnFocusLoss = p.HideOnFocusLoss;
        RememberPosition = p.RememberPosition;
        ShowOsd = p.ShowOsd;
        SelectedThemeIndex = p.Theme switch { "light" => 1, "dark" => 2, _ => 0 };
        SelectedLanguageIndex = p.Language switch { "en" => 1, "es" => 2, _ => 0 };
        ErrorText = "";
    }

    /// <summary>EN: Builds a normalized preferences object from the editable fields. ES: Construye unas preferencias normalizadas a partir de los campos editables.</summary>
    private UserPreferences ToPreferences()
    {
        var p = new UserPreferences
        {
            HotkeyToggle = HotkeyToggle.Trim(),
            HotkeyVolumeUp = HotkeyVolumeUp.Trim(),
            HotkeyVolumeDown = HotkeyVolumeDown.Trim(),
            HotkeyMute = HotkeyMute.Trim(),
            HotkeyStep = HotkeyStep,
            ButtonStep = ButtonStep,
            HideOnFocusLoss = HideOnFocusLoss,
            RememberPosition = RememberPosition,
            ShowOsd = ShowOsd,
            Theme = SelectedThemeIndex switch { 1 => "light", 2 => "dark", _ => "system" },
            Language = SelectedLanguageIndex switch { 1 => "en", 2 => "es", _ => "system" },
        };
        p.Normalize();
        return p;
    }

    /// <summary>
    /// EN: Checks the hotkeys. Returns the resource key of the error, or null if they are valid.
    /// Empty ones are skipped (they disable that hotkey).
    /// ES: Valida los atajos. Devuelve la clave de texto del error, o null si son válidos.
    /// Los vacíos se omiten (desactivan ese atajo).
    /// </summary>
    private string? ValidateHotkeys()
    {
        var parsed = new[] { HotkeyToggle, HotkeyVolumeUp, HotkeyVolumeDown, HotkeyMute }
            .Where(c => !string.IsNullOrWhiteSpace(c))
            .Select(HotkeyParser.Parse)
            .ToList();

        if (parsed.Any(p => p is null)) return "Settings_ErrInvalid";
        if (parsed.Distinct().Count() != parsed.Count) return "Settings_ErrDuplicate";
        return null;
    }

    [RelayCommand]
    private void RestoreDefaults()
    {
        bool autostart = StartWithWindows; // EN: start with Windows is not part of the defaults. ES: el inicio con Windows no forma parte de los valores por defecto.
        Load(new UserPreferences());
        StartWithWindows = autostart;
    }

    [RelayCommand]
    private void Save()
    {
        if (ValidateHotkeys() is { } error)
        {
            ErrorText = Loc.Get(error);
            return;
        }

        Result = ToPreferences();
        CloseRequested?.Invoke(true);
    }

    [RelayCommand]
    private void Cancel() => CloseRequested?.Invoke(false);
}
