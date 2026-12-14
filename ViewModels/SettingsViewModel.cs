using System;
using System.Linq;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Knobby.Services;

namespace Knobby.ViewModels;

/// <summary>Edita una copia de las preferencias; solo se aplican al pulsar Guardar.</summary>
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
    [ObservableProperty] private int _selectedThemeIndex;    // 0 sistema, 1 claro, 2 oscuro
    [ObservableProperty] private int _selectedLanguageIndex; // 0 sistema, 1 inglés, 2 español
    [ObservableProperty] private string _errorText = "";

    /// <summary>Preferencias resultantes (solo tras Guardar).</summary>
    public UserPreferences? Result { get; private set; }

    /// <summary>Se pide cerrar la ventana: true = guardado, false = cancelado.</summary>
    public event Action<bool>? CloseRequested;

    public SettingsViewModel(UserPreferences current, bool startWithWindows)
    {
        Load(current);
        StartWithWindows = startWithWindows;
    }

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

    [RelayCommand]
    private void RestoreDefaults()
    {
        bool autostart = StartWithWindows; // el inicio con Windows no forma parte de los valores por defecto
        Load(new UserPreferences());
        StartWithWindows = autostart;
    }

    [RelayCommand]
    private void Save()
    {
        var combos = new[] { HotkeyToggle, HotkeyVolumeUp, HotkeyVolumeDown, HotkeyMute }
            .Where(c => !string.IsNullOrWhiteSpace(c))
            .ToList();

        var parsed = combos.Select(HotkeyParser.Parse).ToList();
        if (parsed.Any(p => p is null))
        {
            ErrorText = Loc.Get("Settings_ErrInvalid");
            return;
        }
        if (parsed.Distinct().Count() != parsed.Count)
        {
            ErrorText = Loc.Get("Settings_ErrDuplicate");
            return;
        }

        Result = ToPreferences();
        CloseRequested?.Invoke(true);
    }

    [RelayCommand]
    private void Cancel() => CloseRequested?.Invoke(false);
}
