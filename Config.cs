namespace VolumeControl;

public static class Config
{
    public const string AppTitle = "Control de Volumen";
    public const double WindowWidth = 360;
    public const double WindowHeight = 600; // altura inicial; luego se recuerda la que dejes
    public const double MinHeight = 420;

    public const int Step = 10; // botones -10% / +10%

    // Sondeos (ms)
    public const int MasterSafetyPollMs = 3000; // red de seguridad: lo normal llega por eventos
    public const int SessionsPollMs = 1000;
    public const int MeterPollMs = 60;
    public const int DevicePollEvery = 5;

    public const double MeterDecay = 0.85;

    public const int WheelStep = 2;
    public const int WheelStepFine = 1; // con Shift
    public const int ResetValue = 100;  // doble clic

    public const bool HideOnFocusLoss = true;
    public const int FocusGraceMs = 800;
    public const int FocusCheckMs = 150;
    public const int InteractionGraceMs = 400;

    public const double MarginX = 12, MarginY = 48; // respecto al borde del área de trabajo
    public const bool RememberPosition = false;

    public const string SystemSoundsName = "Sonidos del sistema";
    public const string PresetPlaceholder = "Elegir preset…";
    public const string PresetEmpty = "Sin presets guardados";
    public const int PresetNameMax = 30;
    public const int FlashMs = 4000;
    public const string DefaultDeviceLabel = "Dispositivo de salida";

    // Atajos globales ("" para desactivar uno). Modificadores: ctrl, alt, shift, win.
    public const string HotkeyToggle = "ctrl+alt+v";        // mostrar u ocultar la ventana
    public const string HotkeyVolumeUp = "ctrl+alt+pageup";
    public const string HotkeyVolumeDown = "ctrl+alt+pagedown";
    public const string HotkeyMute = "ctrl+alt+m";
    public const int HotkeyStep = 2;                        // % por pulsación (mantener pulsado repite)
}
