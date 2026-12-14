using System;
using System.Windows.Media;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Knobby.Services;

namespace Knobby.ViewModels;

/// <summary>Una fila del mezclador (una aplicación con sesiones de audio).</summary>
public sealed partial class AppRowViewModel : InteractiveViewModel
{
    private bool _syncing; // true mientras se copia el estado de Windows (no debe reescribirse)

    public AppGroup Group { get; set; }
    public string Name { get; }
    public ImageSource? Icon { get; }
    public bool HasIcon => Icon is not null;
    public bool IsSystemSounds { get; }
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

    /// <summary>Texto visible: "Sonidos del sistema" se traduce; el resto usa el nombre del proceso.</summary>
    public string DisplayName => Name == Config.SystemSoundsName ? Loc.Get("App_SystemSounds") : Name;
    public string MuteGlyph => VolumeIcons.Symbol(Volume, IsMuted);
    public string MuteTooltip => Loc.Get(IsMuted ? "Audio_Unmute" : "Audio_Mute");
    public string PinGlyph => IsPinned ? "\uE735" : "\uE734";
    public string PinTooltip => Loc.Get(IsPinned ? "App_Unpin" : "App_Pin");

    public event Action? StateChanged;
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

    // El slider escribe aquí (binding TwoWay): cambio hecho por el usuario
    partial void OnVolumeChanged(int value)
    {
        if (_syncing) return;
        Touch();
        try
        {
            Group.SetVolume(value);
            if (value > 0 && Group.IsMuted())
            {
                Group.SetMuted(false); // al subir el volumen se quita el silencio
                IsMuted = false;
            }
            StateChanged?.Invoke();
        }
        catch { }
    }

    /// <summary>Refleja en la UI cambios hechos fuera de la app.</summary>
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

    public void UpdateMeter()
    {
        float peak;
        try { peak = Group.GetPeak(); } catch { peak = 0; }
        MeterLevel = MeterMath.Next(MeterLevel, peak);
    }

    /// <summary>Aplica un volumen y estado de silencio (usado por los presets).</summary>
    public void Apply(int volume, bool muted)
    {
        Group.SetVolume(volume);
        Group.SetMuted(muted);
        _syncing = true;
        try { Volume = volume; IsMuted = muted; }
        finally { _syncing = false; }
    }

    /// <summary>El idioma cambió: se refrescan los textos de la fila.</summary>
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
        catch { }
    }

    [RelayCommand]
    private void TogglePin()
    {
        IsPinned = !IsPinned;
        PinToggled?.Invoke(this);
    }
}
