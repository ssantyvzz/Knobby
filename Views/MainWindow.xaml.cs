using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media.Animation;
using Knobby.Services;
using Knobby.ViewModels;

namespace Knobby;

/// <summary>
/// EN: Window behavior only: position, fade, focus, tray and hotkeys. Logic and state live in MainViewModel.
/// ES: Solo comportamiento de la ventana: posición, fundido, foco, bandeja y atajos. La lógica y el estado viven en MainViewModel.
/// </summary>
public partial class MainWindow : Window
{
    private readonly MainViewModel _vm;
    private readonly SettingsStore _settings;
    private readonly TrayService _tray;
    private readonly HotkeyManager _hotkeys = new();
    private readonly OsdWindow _osd = new();

    private bool _quitting, _focusCheckPending;

    /// <summary>EN: >0 while a dialog is open: the window must not hide. ES: >0 mientras hay un diálogo abierto: la ventana no debe ocultarse.</summary>
    private int _suspendHide;

    private long _shownAt = Environment.TickCount64;
    private long _hiddenAt;

    private UserPreferences Prefs => _settings.Data.Preferences;

    internal MainWindow(MainViewModel vm, SettingsStore settings, SingleInstance? instance)
    {
        InitializeComponent();
        _vm = vm;
        _settings = settings;
        DataContext = vm;

        Title = Config.AppTitle;
        Height = InitialHeight();
        Icon = IconFactory.MakeWindowIcon();
        SliderHelpers.Attach(MasterSlider);
        ApplyTheme(Prefs.Theme);

        _tray = new TrayService(() => vm.PresetNames);
        ConnectTray(vm);
        RegisterHotkeys();
        vm.OsdRequested += (volume, muted) =>
        {
            if (Prefs.ShowOsd) _osd.ShowLevel(volume, muted);
        };
        ConnectViewModel(vm, instance);
        ConnectWindowEvents();
        PlaceNearTray();
    }

    // ---------- Wiring / Conexiones ----------
    private void ConnectTray(MainViewModel vm)
    {
        _tray.ToggleRequested += ToggleWindow;
        _tray.QuitRequested += QuitApp;
        _tray.PresetRequested += vm.ApplyPresetFromTray;
        vm.Notification += _tray.Notify;
        vm.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(MainViewModel.TrayTooltip)) _tray.SetTooltip(vm.TrayTooltip);
        };
    }

    /// <summary>EN: Hands the view model its window-side delegates (it never references the window). ES: Entrega al view model sus delegados del lado de la ventana (nunca la referencia).</summary>
    private void ConnectViewModel(MainViewModel vm, SingleInstance? instance)
    {
        vm.AskPresetName = AskPresetName;
        vm.ShowSettings = ShowSettings;
        IsVisibleChanged += (_, _) => vm.IsWindowVisible = IsVisible;
        instance?.Listen(() => Dispatcher.BeginInvoke(ShowWindow)); // EN: a second launch asks to show the window. ES: una segunda ejecución pide mostrar la ventana.
    }

    private void ConnectWindowEvents()
    {
        SourceInitialized += (_, _) => RemoveMinMaxButtons();
        StateChanged += (_, _) =>
        {
            // EN: If something minimizes it (Win+D, system menu...), it is restored at once.
            // ES: Si algo la minimiza (Win+D, menú del sistema...), se restaura al instante.
            if (WindowState == WindowState.Minimized)
                Dispatcher.BeginInvoke(() => WindowState = WindowState.Normal);
        };
        Closing += (_, e) =>
        {
            if (_quitting) return;
            e.Cancel = true; // EN: the X sends it to the tray. ES: la X manda a la bandeja.
            HideWindow("botón cerrar");
        };
    }

    // ---------- Settings / Configuración ----------
    private static void ApplyTheme(string theme) =>
        Application.Current.ThemeMode = theme switch
        {
            "light" => ThemeMode.Light,
            "dark" => ThemeMode.Dark,
            _ => ThemeMode.System,
        };

    private void ShowSettings() => SuspendHideWhile(() =>
    {
        _hotkeys.Clear(); // EN: otherwise active combinations would intercept key capture. ES: si no, las combinaciones activas interceptarían la captura de teclas.
        try
        {
            var viewModel = new SettingsViewModel(Prefs.Clone(), Autostart.IsEnabled());
            var dialog = new SettingsWindow(viewModel) { Owner = this };
            if (dialog.ShowDialog() == true && viewModel.Result is { } prefs)
                ApplyPreferences(prefs, viewModel.StartWithWindows);
        }
        catch (Exception ex) { Log.Error("Error en la ventana de configuración", ex); }
        finally
        {
            RegisterHotkeys(); // EN: also rebuilds the help text in the current language. ES: también rehace la ayuda con el idioma actual.
        }
    });

    /// <summary>EN: Saves the new preferences and applies them immediately (no restart). ES: Guarda las nuevas preferencias y las aplica al instante (sin reiniciar).</summary>
    private void ApplyPreferences(UserPreferences prefs, bool startWithWindows)
    {
        _settings.Data.Preferences = prefs;
        _settings.Save();
        Loc.SetLanguage(prefs.Language);
        if (startWithWindows != Autostart.IsEnabled())
            Autostart.SetEnabled(startWithWindows);
        ApplyTheme(prefs.Theme);
        _vm.OnPreferencesChanged();
    }

    private string? AskPresetName() => SuspendHideWhile(() =>
    {
        var dialog = new InputDialog(this, Loc.Get("Preset_SaveTitle"), Loc.Get("Preset_NamePrompt"), Config.PresetNameMax);
        return dialog.ShowDialog() == true ? dialog.Result : null;
    });

    /// <summary>
    /// EN: Runs a dialog without the window hiding on focus loss; afterwards the focus grace period restarts.
    /// ES: Ejecuta un diálogo sin que la ventana se oculte por pérdida de foco; después reinicia el margen de foco.
    /// </summary>
    private T SuspendHideWhile<T>(Func<T> action)
    {
        _suspendHide++;
        try { return action(); }
        finally
        {
            _suspendHide--;
            _shownAt = Environment.TickCount64;
        }
    }

    private void SuspendHideWhile(Action action) =>
        SuspendHideWhile<object?>(() => { action(); return null; });

    // ---------- Global hotkeys / Atajos globales ----------
    private void RegisterHotkeys()
    {
        _hotkeys.Clear(); // EN: registered again with the current preferences. ES: se vuelven a registrar con las preferencias actuales.
        var help = new List<string>();

        var prefs = Prefs;
        AddHotkey(help, prefs.HotkeyToggle, "Hotkey_ToggleDesc", ToggleWindow);
        AddHotkey(help, prefs.HotkeyVolumeUp, "Hotkey_UpDesc", () => _vm.StepFromHotkey(Prefs.HotkeyStep), repeat: true);
        AddHotkey(help, prefs.HotkeyVolumeDown, "Hotkey_DownDesc", () => _vm.StepFromHotkey(-Prefs.HotkeyStep), repeat: true);
        AddHotkey(help, prefs.HotkeyMute, "Hotkey_MuteDesc", _vm.ToggleMuteFromHotkey);

        _vm.HotkeyHelp = help;
    }

    /// <summary>
    /// EN: Registers one hotkey (empty = disabled) and adds its line to the help: description or "not available".
    /// ES: Registra un atajo (vacío = desactivado) y añade su línea a la ayuda: descripción o "no disponible".
    /// </summary>
    private void AddHotkey(List<string> help, string combo, string descriptionKey, Action action, bool repeat = false)
    {
        if (string.IsNullOrWhiteSpace(combo)) return;
        string keys = FormatCombo(combo);
        help.Add(_hotkeys.Register(combo, action, repeat)
            ? $"{keys}: {Loc.Get(descriptionKey)}"
            : $"{keys}: {Loc.Get("Hotkey_Unavailable")}");
    }

    /// <summary>EN: "ctrl+alt+v" → "Ctrl+Alt+V". ES: "ctrl+alt+v" → "Ctrl+Alt+V".</summary>
    private static string FormatCombo(string combo) =>
        string.Join("+", combo.Split('+').Select(k => char.ToUpper(k.Trim()[0]) + k.Trim()[1..]));

    // ---------- Window: buttons, size and position / Ventana: botones, tamaño y posición ----------
    private void RemoveMinMaxButtons()
    {
        try
        {
            var hwnd = new WindowInteropHelper(this).Handle;
            int style = Native.GetWindowLong(hwnd, Native.GWL_STYLE);
            style &= ~(Native.WS_MINIMIZEBOX | Native.WS_MAXIMIZEBOX);
            Native.SetWindowLong(hwnd, Native.GWL_STYLE, style);
        }
        catch (Exception ex) { Log.Error("No se pudieron quitar los botones de minimizar y maximizar", ex); }
    }

    private double InitialHeight()
    {
        if (_settings.Data.WindowHeight is int saved)
            return Math.Max(Config.MinHeight, Math.Min(saved, SystemParameters.WorkArea.Height - 40));
        return Config.WindowHeight;
    }

    private void SaveSize()
    {
        try
        {
            if (!IsVisible) return;
            int height = (int)Math.Round(ActualHeight);
            bool dirty = height != _settings.Data.WindowHeight;
            _settings.Data.WindowHeight = height;
            if (Prefs.RememberPosition)
            {
                _settings.Data.WindowPos = new[] { (int)Left, (int)Top };
                dirty = true;
            }
            if (dirty) _settings.Save();
        }
        catch { /* EN: saving the size is best effort. ES: guardar el tamaño es opcional. */ }
    }

    private void PlaceNearTray()
    {
        var area = SystemParameters.WorkArea; // EN: in DPI-independent units. ES: en unidades independientes de DPI.
        if (Prefs.RememberPosition && _settings.Data.WindowPos is { Length: 2 } p
            && p[0] >= area.Left && p[0] <= area.Right - 100 && p[1] >= area.Top && p[1] <= area.Bottom - 100)
        {
            Left = p[0]; Top = p[1];
            return;
        }
        double w = Width, h = double.IsNaN(Height) ? Config.WindowHeight : Height;
        double x = area.Right - w - Config.MarginX;
        double y = area.Bottom - h - Config.MarginY;
        // EN: The notification area is at the corner of the taskbar.
        // ES: El área de notificación está en la esquina de la barra de tareas.
        if (area.Top > 0) y = area.Top + Config.MarginX;        // EN: taskbar on top. ES: barra arriba.
        else if (area.Left > 0) x = area.Left + Config.MarginX; // EN: taskbar on the left. ES: barra a la izquierda.
        Left = Math.Max(area.Left, x);
        Top = Math.Max(area.Top, y);
    }

    // ---------- Visibility / Visibilidad ----------
    public void ShowWindow()
    {
        bool already = IsVisible;
        Log.Info("Ventana mostrada");
        _shownAt = Environment.TickCount64;
        if (!already)
        {
            PlaceNearTray();
            Opacity = 0;
        }
        if (WindowState == WindowState.Minimized) WindowState = WindowState.Normal;
        Show();
        Activate();
        Topmost = true;  // EN: toggling Topmost brings it above other windows. ES: alternar Topmost la trae por encima de otras ventanas.
        Topmost = false;
        Focus();
        _vm.RefreshOnShow();
        if (!already)
            BeginAnimation(OpacityProperty, new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(100)));
    }

    public void HideWindow(string reason)
    {
        Log.Info($"Ventana oculta ({reason})");
        SaveSize();
        Hide();
        _hiddenAt = Environment.TickCount64;
    }

    private void ToggleWindow()
    {
        if (IsVisible) HideWindow("bandeja o atajo");
        else if (Environment.TickCount64 - _hiddenAt > 400)
            ShowWindow(); // EN: the margin avoids reopening at once if the tray click hid it. ES: el margen evita reabrir al instante si el clic en la bandeja la ocultó.
    }

    private void QuitApp()
    {
        Log.Info("Salida solicitada desde la bandeja");
        _quitting = true;
        SaveSize();
        _hotkeys.Dispose();
        _osd.Close();
        _tray.Dispose();
        _vm.Dispose();
        Application.Current.Shutdown();
    }

    // ---------- Hide on focus loss / Ocultar al perder el foco ----------
    protected override void OnDeactivated(EventArgs e)
    {
        base.OnDeactivated(e);
        if (!Prefs.HideOnFocusLoss || _focusCheckPending || _suspendHide > 0 || !IsVisible) return;
        if (Environment.TickCount64 - _shownAt < Config.FocusGraceMs) return; // EN: focus is still settling. ES: el foco aún se asienta.
        _focusCheckPending = true;
        _ = HideIfUnfocusedAsync();
    }

    private static bool AppHasForeground()
    {
        try
        {
            var hwnd = Native.GetForegroundWindow();
            if (hwnd == IntPtr.Zero) return true; // EN: transition between windows. ES: transición entre ventanas.
            Native.GetWindowThreadProcessId(hwnd, out uint pid);
            return pid == (uint)Environment.ProcessId; // EN: own menus and dialogs included. ES: menús y diálogos propios incluidos.
        }
        catch { return true; } // EN: when in doubt, do not hide. ES: ante la duda, no ocultar.
    }

    /// <summary>
    /// EN: Hides only if the focus is still elsewhere on two consecutive checks.
    /// ES: Oculta solo si el foco sigue fuera en dos comprobaciones seguidas.
    /// </summary>
    private async Task HideIfUnfocusedAsync()
    {
        try
        {
            for (int attempt = 0; attempt < 2; attempt++)
            {
                await Task.Delay(Config.FocusCheckMs);
                if (!IsVisible || _suspendHide > 0 || IsActive || AppHasForeground()) return;
            }
            HideWindow("pérdida de foco");
        }
        catch (Exception ex) { Log.Error("Error al ocultar por pérdida de foco", ex); }
        finally { _focusCheckPending = false; }
    }
}
