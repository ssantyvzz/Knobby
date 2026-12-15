using System;
using System.Windows.Media;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Knobby.Services;

namespace Knobby.ViewModels;

/// <summary>
/// EN: One mixer row (an application with audio sessions).
/// ES: Una fila del mezclador (una aplicación con sesiones de audio).
/// </summary>
public sealed partial class AppRowViewModel : InteractiveViewModel
{
    /// <summary>
    /// EN: True while Windows state is being copied into the row (it must not be written back).
    /// ES: True mientras se copia el estado de Windows a la fila (no debe reescribirse).
    /// </summary>
    private bool _syncing;

    /// <summary>EN: Audio sessions of the app; replaced on every refresh. ES: Sesiones de audio de la app; se reemplaza en cada refresco.</summary>
    public AppGroup Group { get; set; }

    /// <summary>EN: Internal identifier (stored in presets and favorites). ES: Identificador interno (se guarda en presets y favoritas).</summary>
    public string Name { get; }

    public ImageSource? Icon { get; }
    public bool HasIcon => Icon is not null;
    public bool IsSystemSounds { get; }

    // EN: Fallback avatar when the app has no icon: colored circle with its initial.
    // ES: Avatar de respaldo cuando la app no tiene icono: círculo de color con su inicial.
    public Brush FallbackBrush { get; }
    public string FallbackText { get; }
    public FontFamily FallbackFont { get; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(MuteGlyph))]
    private int _volume;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(MuteGlyph))]
    [NotifyPropertyChangedFor(nameof(MuteTooltip))]
    private bool _isMuted;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(PinGlyph))]
    [NotifyPropertyChangedFor(nameof(PinTooltip))]
    private bool _isPinned;

    [ObservableProperty]
    private double _meterLevel;

    /// <summary>
    /// EN: Visible text: "System sounds" is translated; other apps use the process name.
    /// ES: Texto visible: "Sonidos del sistema" se traduce; el resto usa el nombre del proceso.
    /// </summary>
    public string DisplayName => Name == Config.SystemSoundsName ? Loc.Get("App_SystemSounds") : Name;

    public string MuteGlyph => VolumeIcons.Symbol(Volume, IsMuted);
    public string MuteTooltip => Loc.Get(IsMuted ? "Audio_Unmute" : "Audio_Mute");
    public string PinGlyph => IsPinned ? "\uE735" : "\uE734";
    public string PinTooltip => Loc.Get(IsPinned ? "App_Unpin" : "App_Pin");

    /// <summary>EN: Volume or mute changed by the user (used to refresh the preset badge). ES: El usuario cambió volumen o silencio (sirve para refrescar la insignia del preset).</summary>
    public event Action? StateChanged;

    /// <summary>EN: The favorite star was toggled. ES: Se pulsó la estrella de favoritas.</summary>
    public event Action<AppRowViewModel>? PinToggled;

    public AppRowViewModel(AppGroup group, ImageSource? icon, bool pinned)
    {
        Group = group;
        Name = group.Name;
        Icon = icon;
        _isPinned = pinned;
        IsSystemSounds = group.Name == Config.SystemSoundsName;

        var brush = new SolidColorBrush(ColorUtil.FromName(group.Name));
        brush.Freeze();
        FallbackBrush = brush;
        FallbackText = group.Name[..1].ToUpperInvariant();
        FallbackFont = new FontFamily("Segoe UI");
    }

    /// <summary>
    /// EN: The slider writes here (TwoWay binding): a change made by the user.
    /// ES: El slider escribe aquí (binding TwoWay): cambio hecho por el usuario.
    /// </summary>
    partial void OnVolumeChanged(int value)
    {
        if (_syncing) return;
        Touch();
        try
        {
            Group.SetVolume(value);
            if (value > 0 && Group.IsMuted())
            {
                Group.SetMuted(false); // EN: raising the volume unmutes. ES: al subir el volumen se quita el silencio.
                IsMuted = false;
            }
            StateChanged?.Invoke();
        }
        catch { /* EN: the session vanished. ES: la sesión desapareció. */ }
    }

    /// <summary>
    /// EN: Reflects in the UI changes made outside the app. The volume is left alone while the user interacts.
    /// ES: Refleja en la UI los cambios hechos fuera de la app. El volumen no se toca mientras el usuario interactúa.
    /// </summary>
    public void Sync()
    {
        int volume; bool muted;
        try { volume = Group.GetVolume(); muted = Group.IsMuted(); }
        catch { return; }

        _syncing = true;
        try
        {
            if (!Interacting) Volume = volume;
            IsMuted = muted;
        }
        finally { _syncing = false; }
    }

    /// <summary>EN: Updates the level meter (rises instantly, falls smoothly). ES: Actualiza el medidor de nivel (sube al instante, cae suave).</summary>
    public void UpdateMeter()
    {
        float peak;
        try { peak = Group.GetPeak(); } catch { peak = 0; }
        MeterLevel = MeterMath.Next(MeterLevel, peak);
    }

    /// <summary>EN: Applies a volume and mute state (used by presets). ES: Aplica un volumen y estado de silencio (lo usan los presets).</summary>
    public void Apply(int volume, bool muted)
    {
        Group.SetVolume(volume);
        Group.SetMuted(muted);
        _syncing = true; // EN: Windows already has the values. ES: Windows ya tiene los valores.
        try { Volume = volume; IsMuted = muted; }
        finally { _syncing = false; }
    }

    /// <summary>EN: The language changed: refreshes the row texts. ES: El idioma cambió: se refrescan los textos de la fila.</summary>
    public void RefreshLanguage()
    {
        OnPropertyChanged(nameof(DisplayName));
        OnPropertyChanged(nameof(MuteTooltip));
        OnPropertyChanged(nameof(PinTooltip));
    }

    [RelayCommand]
    private void ToggleMute()
    {
        try
        {
            bool muted = !Group.IsMuted();
            Group.SetMuted(muted);
            IsMuted = muted;
            StateChanged?.Invoke();
        }
        catch { /* EN: the session vanished. ES: la sesión desapareció. */ }
    }

    [RelayCommand]
    private void TogglePin()
    {
        IsPinned = !IsPinned;
        PinToggled?.Invoke(this);
    }
}
