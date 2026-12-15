using System;
using CommunityToolkit.Mvvm.ComponentModel;

namespace Knobby.ViewModels;

/// <summary>
/// EN: Tracks when the user is using a slider (drag or wheel). While active, polling must not move that
/// slider: this avoids jumps and "resistance".
/// ES: Marca cuándo el usuario está usando un slider (arrastre o rueda). Mientras está activa, el sondeo
/// no debe mover ese slider: evita saltos y "resistencia".
/// </summary>
public abstract class InteractiveViewModel : ObservableObject
{
    /// <summary>EN: Tick count until which the interaction still counts as active. ES: Marca de tiempo hasta la que la interacción sigue contando como activa.</summary>
    private long _until;

    /// <summary>EN: True while the mouse button is held on the slider. ES: True mientras el botón del mouse está pulsado sobre el slider.</summary>
    public bool IsDragging { get; set; }

    /// <summary>EN: True while dragging or within the grace period after the last touch. ES: True al arrastrar o dentro del margen posterior al último toque.</summary>
    public bool Interacting => IsDragging || Environment.TickCount64 < _until;

    /// <summary>EN: Registers a user interaction and extends the grace period. ES: Registra una interacción del usuario y amplía el margen.</summary>
    public void Touch() => _until = Environment.TickCount64 + Config.InteractionGraceMs;
}
