using System;
using CommunityToolkit.Mvvm.ComponentModel;

namespace VolumeControl.ViewModels;

/// <summary>
/// Marca cuándo el usuario está usando un slider (arrastre o rueda).
/// Mientras está activa, el sondeo no debe mover ese slider: evita saltos y "resistencia".
/// </summary>
public abstract class InteractiveViewModel : ObservableObject
{
    private long _until;

    public bool IsDragging { get; set; }

    public bool Interacting => IsDragging || Environment.TickCount64 < _until;

    public void Touch() => _until = Environment.TickCount64 + Config.InteractionGraceMs;
}
