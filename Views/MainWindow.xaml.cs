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

/// <summary>Solo comportamiento de la ventana: posición, fundido, foco, bandeja y atajo.</summary>
public partial class MainWindow : Window
{
    private readonly MainViewModel _vm;
    private readonly SettingsStore _settings;
    private readonly TrayService _tray;
    private readonly HotkeyManager _hotkeys = new();
    private readonly OsdWindow _osd = new();

    private bool _quitting, _focusCheckPending;
    private int _suspendHide;
    private long _shownAt = Environment.TickCount64;
    private long _hiddenAt;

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

        // --- Bandeja y atajo ---
        _tray = new TrayService(() => vm.PresetNames);
        _tray.ToggleRequested += ToggleWindow;
        _tray.QuitRequested += QuitApp;
        _tray.PresetRequested += vm.ApplyPresetFromTray;
        vm.Notification += _tray.Notify;
        vm.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(MainViewModel.TrayTooltip)) _tray.SetTooltip(vm.TrayTooltip);
        };

        RegisterHotkeys();
        vm.OsdRequested += (volume, muted) =>
        {
            if (Prefs.ShowOsd) _osd.ShowLevel(volume, muted);
        };

        vm.AskPresetName = AskPresetName;
        vm.ShowSettings = ShowSettings;
        IsVisibleChanged += (_, _) => vm.IsWindowVisible = IsVisible;
        instance?.Listen(() => Dispatcher.BeginInvoke(ShowWindow));

        SourceInitialized += (_, _) => RemoveMinMaxButtons();
        StateChanged += (_, _) =>
        {
            // Si algo la minimiza (Win+D, menú del sistema...), se restaura al instante
            if (WindowState == WindowState.Minimized)
                Dispatcher.BeginInvoke(() => WindowState = WindowState.Normal);
        };
        Closing += (_, e) =>
        {
            if (_quitting) return;
            e.Cancel = true; // la X manda a la bandeja
            HideWindow("botón cerrar");
        };

        PlaceNearTray();
    }

    // ---------- Configuración ----------
    private UserPreferences Prefs => _settings.Data.Preferences;

    private static void ApplyTheme(string theme) =>
        Application.Current.ThemeMode = theme switch
        {
            "light" => ThemeMode.Light,
            "dark" => ThemeMode.Dark,
            _ => ThemeMode.System,
        };

    private void ShowSettings()
    {
        _suspendHide++; // el diálogo no debe provocar que la ventana se oculte
        _hotkeys.Clear(); // si no, las combinaciones activas interceptarían la captura de teclas
        try
        {
            var viewModel = new SettingsViewModel(Prefs.Clone(), Autostart.IsEnabled());
            var dialog = new SettingsWindow(viewModel) { Owner = this };
            if (dialog.ShowDialog() == true && viewModel.Result is { } prefs)
            {
                _settings.Data.Preferences = prefs;
                _settings.Save();
                Loc.SetLanguage(prefs.Language); // se aplica al instante, sin reiniciar
                if (viewModel.StartWithWindows != Autostart.IsEnabled())
                    Autostart.SetEnabled(viewModel.StartWithWindows);
                ApplyTheme(prefs.Theme);
                _vm.OnPreferencesChanged();
            }
        }
        catch (Exception ex) { Log.Error("Error en la ventana de configuración", ex); }
        finally
        {
            RegisterHotkeys(); // también rehace la ayuda con el idioma actual
            _suspendHide--;
            _shownAt = Environment.TickCount64;
        }
    }

    // ---------- Atajos globales ----------
    private void RegisterHotkeys()
    {
        _hotkeys.Clear(); // se vuelven a registrar con las preferencias actuales
        var help = new List<string>();

        void Add(string combo, string descriptionKey, Action action, bool repeat = false)
        {
            if (string.IsNullOrWhiteSpace(combo)) return;
            string keys = string.Join("+", combo.Split('+').Select(k => char.ToUpper(k.Trim()[0]) + k.Trim()[1..]));
            help.Add(_hotkeys.Register(combo, action, repeat)
                ? $"{keys}: {Loc.Get(descriptionKey)}"
                : $"{keys}: {Loc.Get("Hotkey_Unavailable")}");
        }

        var prefs = Prefs;
        Add(prefs.HotkeyToggle, "Hotkey_ToggleDesc", ToggleWindow);
        Add(prefs.HotkeyVolumeUp, "Hotkey_UpDesc", () => _vm.StepFromHotkey(Prefs.HotkeyStep), repeat: true);
        Add(prefs.HotkeyVolumeDown, "Hotkey_DownDesc", () => _vm.StepFromHotkey(-Prefs.HotkeyStep), repeat: true);
        Add(prefs.HotkeyMute, "Hotkey_MuteDesc", _vm.ToggleMuteFromHotkey);

        _vm.HotkeyHelp = help;
    }

    // ---------- Ventana: botones, tamaño y posición ----------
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
        catch { }
    }

    private void PlaceNearTray()
    {
        var area = SystemParameters.WorkArea; // en unidades independientes de DPI
        if (Prefs.RememberPosition && _settings.Data.WindowPos is { Length: 2 } p
            && p[0] >= area.Left && p[0] <= area.Right - 100 && p[1] >= area.Top && p[1] <= area.Bottom - 100)
        {
            Left = p[0]; Top = p[1];
            return;
        }
        double w = Width, h = double.IsNaN(Height) ? Config.WindowHeight : Height;
        double x = area.Right - w - Config.MarginX;
        double y = area.Bottom - h - Config.MarginY;
        // El área de notificación está en la esquina de la barra de tareas
        if (area.Top > 0) y = area.Top + Config.MarginX;        // barra arriba
        else if (area.Left > 0) x = area.Left + Config.MarginX; // barra a la izquierda
        Left = Math.Max(area.Left, x);
        Top = Math.Max(area.Top, y);
    }

    // ---------- Visibilidad ----------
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
        Topmost = true;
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
            ShowWindow(); // el margen evita reabrir al instante si el clic en la bandeja la ocultó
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

    private string? AskPresetName()
    {
        _suspendHide++; // el diálogo no debe provocar que la ventana se oculte
        try
        {
            var dialog = new InputDialog(this, Loc.Get("Preset_SaveTitle"), Loc.Get("Preset_NamePrompt"), Config.PresetNameMax);
            return dialog.ShowDialog() == true ? dialog.Result : null;
        }
        finally
        {
            _suspendHide--;
            _shownAt = Environment.TickCount64;
        }
    }

    // ---------- Ocultar al perder el foco ----------
    protected override void OnDeactivated(EventArgs e)
    {
        base.OnDeactivated(e);
        if (!Prefs.HideOnFocusLoss || _focusCheckPending || _suspendHide > 0 || !IsVisible) return;
        if (Environment.TickCount64 - _shownAt < Config.FocusGraceMs) return; // el foco aún se asienta
        _focusCheckPending = true;
        _ = HideIfUnfocusedAsync();
    }

    private static bool AppHasForeground()
    {
        try
        {
            var hwnd = Native.GetForegroundWindow();
            if (hwnd == IntPtr.Zero) return true; // transición entre ventanas
            Native.GetWindowThreadProcessId(hwnd, out uint pid);
            return pid == (uint)Environment.ProcessId; // menús y diálogos propios incluidos
        }
        catch { return true; } // ante la duda, no ocultar
    }

    /// <summary>Oculta solo si el foco sigue fuera en dos comprobaciones seguidas.</summary>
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
