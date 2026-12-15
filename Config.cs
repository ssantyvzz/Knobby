namespace Knobby;

/// <summary>
/// EN: Default values and tuning constants for the whole app. Settings the user can edit
/// (hotkeys, steps, hide on focus loss...) start from these and are overridden by UserPreferences.
/// ES: Valores por defecto y constantes de ajuste de toda la app. Lo que el usuario puede editar
/// (atajos, pasos, ocultar al perder el foco...) parte de aquí y lo sobrescribe UserPreferences.
/// </summary>
public static class Config
{
    public const string AppTitle = "Knobby";

    // ---------- Window / Ventana ----------
    /// <summary>EN: Initial height; the last one used is remembered afterwards. ES: Altura inicial; luego se recuerda la que dejes.</summary>
    public const double WindowHeight = 600;

    /// <summary>EN: Minimum height. Keep in sync with MainWindow.xaml. ES: Altura mínima. Mantener igual que en MainWindow.xaml.</summary>
    public const double MinHeight = 420;

    /// <summary>EN: Distance to the edge of the work area, horizontal. ES: Distancia al borde del área de trabajo, en horizontal.</summary>
    public const double MarginX = 12;

    /// <summary>EN: Distance to the edge of the work area, vertical. ES: Distancia al borde del área de trabajo, en vertical.</summary>
    public const double MarginY = 48;

    public const bool RememberPosition = false;

    // ---------- Volume controls / Controles de volumen ----------
    /// <summary>EN: Default step of the − / + buttons, in %. ES: Paso por defecto de los botones − / +, en %.</summary>
    public const int Step = 10;

    /// <summary>EN: Mouse wheel step, in %. ES: Paso de la rueda del mouse, en %.</summary>
    public const int WheelStep = 2;

    /// <summary>EN: Mouse wheel step with Shift held, in %. ES: Paso de la rueda con Shift pulsado, en %.</summary>
    public const int WheelStepFine = 1;

    /// <summary>EN: Value a slider returns to on double-click, in %. ES: Valor al que vuelve un slider con doble clic, en %.</summary>
    public const int ResetValue = 100;

    // ---------- Polling / Sondeos (ms) ----------
    /// <summary>EN: Safety net for the master volume; real changes arrive through events. ES: Red de seguridad del volumen maestro; lo normal llega por eventos.</summary>
    public const int MasterSafetyPollMs = 3000;

    public const int SessionsPollMs = 1000;
    public const int MeterPollMs = 60;

    /// <summary>EN: The device list is refreshed every N session polls. ES: La lista de dispositivos se refresca cada N sondeos de sesiones.</summary>
    public const int DevicePollEvery = 5;

    /// <summary>EN: Level meter fall-off per tick (0–1). ES: Caída del medidor de nivel por ciclo (0–1).</summary>
    public const double MeterDecay = 0.85;

    // ---------- Focus and interaction / Foco e interacción (ms) ----------
    public const bool HideOnFocusLoss = true;

    /// <summary>EN: After showing the window, focus loss is ignored for this long. ES: Tras mostrar la ventana, se ignora la pérdida de foco durante este tiempo.</summary>
    public const int FocusGraceMs = 800;

    /// <summary>EN: Delay between the two focus checks before hiding. ES: Espera entre las dos comprobaciones de foco antes de ocultar.</summary>
    public const int FocusCheckMs = 150;

    /// <summary>EN: After a slider interaction, polling does not move it for this long. ES: Tras tocar un slider, el sondeo no lo mueve durante este tiempo.</summary>
    public const int InteractionGraceMs = 400;

    // ---------- Texts / Textos ----------
    /// <summary>
    /// EN: Internal identifier (stored in presets and favorites): do NOT translate. The visible text comes from Loc.
    /// ES: Identificador interno (se guarda en presets y favoritas): NO traducir. El texto visible sale de Loc.
    /// </summary>
    public const string SystemSoundsName = "Sonidos del sistema";

    public const int PresetNameMax = 30;

    /// <summary>EN: How long the status line message stays visible. ES: Tiempo que permanece visible el mensaje de la línea de estado.</summary>
    public const int FlashMs = 4000;

    // ---------- Global hotkeys / Atajos globales ----------
    // EN: Modifiers: ctrl, alt, shift, win. An empty string disables the hotkey.
    // ES: Modificadores: ctrl, alt, shift, win. Una cadena vacía desactiva el atajo.
    public const string HotkeyToggle = "ctrl+alt+v";        // EN: show or hide the window. ES: mostrar u ocultar la ventana.
    public const string HotkeyVolumeUp = "ctrl+alt+pageup";
    public const string HotkeyVolumeDown = "ctrl+alt+pagedown";
    public const string HotkeyMute = "ctrl+alt+m";

    /// <summary>EN: % per key press (holding the key repeats). ES: % por pulsación (mantener pulsado repite).</summary>
    public const int HotkeyStep = 2;
}
