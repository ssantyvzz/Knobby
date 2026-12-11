using System;
using System.Windows.Interop;

namespace VolumeControl.Services;

/// <summary>
/// Atajo global con RegisterHotKey: Windows solo avisa de la combinación registrada;
/// no hay ganchos de teclado ni se ven otras pulsaciones.
/// </summary>
public sealed class GlobalHotkey : IDisposable
{
    private const int WM_HOTKEY = 0x0312;
    private const int HotkeyId = 0x5643;
    private const uint MOD_NOREPEAT = 0x4000;
    private static readonly IntPtr HWND_MESSAGE = new(-3);

    private readonly string _combo;
    private readonly Action _callback;
    private HwndSource? _source;

    public bool Active { get; private set; }

    public GlobalHotkey(string combo, Action callback)
    {
        _combo = combo;
        _callback = callback;
    }

    public static (uint Modifiers, uint Key)? Parse(string combo)
    {
        uint modifiers = 0;
        uint? key = null;
        foreach (var raw in combo.Split('+'))
        {
            var part = raw.Trim().ToLowerInvariant();
            if (part.Length == 0) return null;
            switch (part)
            {
                case "alt": modifiers |= 0x0001; continue;
                case "ctrl" or "control": modifiers |= 0x0002; continue;
                case "shift": modifiers |= 0x0004; continue;
                case "win" or "windows" or "super": modifiers |= 0x0008; continue;
            }
            if (key is not null) return null; // solo una tecla
            if (part.Length == 1 && char.IsAsciiLetterOrDigit(part[0])) key = char.ToUpperInvariant(part[0]);
            else if (NamedKey(part) is uint named) key = named;
            else if (part[0] == 'f' && int.TryParse(part[1..], out int f) && f is >= 1 and <= 24) key = (uint)(0x70 + f - 1);
            else return null;
        }
        // Exige al menos un modificador (si no, se "robaría" una tecla normal a todo el sistema)
        return key is null || modifiers == 0 ? null : (modifiers, key.Value);
    }

    private static uint? NamedKey(string name) => name switch
    {
        "space" => 0x20, "enter" or "return" => 0x0D, "tab" => 0x09, "esc" or "escape" => 0x1B,
        "backspace" => 0x08, "insert" => 0x2D, "delete" => 0x2E, "home" => 0x24, "end" => 0x23,
        "pageup" => 0x21, "pagedown" => 0x22, "left" => 0x25, "up" => 0x26, "right" => 0x27, "down" => 0x28,
        _ => null,
    };

    public void Start()
    {
        if (string.IsNullOrWhiteSpace(_combo)) return;
        var parsed = Parse(_combo);
        if (parsed is null)
        {
            Log.Warn($"Atajo no válido en la configuración: {_combo}");
            return;
        }
        try
        {
            // Ventana de solo mensajes: recibe WM_HOTKEY en el hilo de la UI
            _source = new HwndSource(new HwndSourceParameters("ControlVolumenHotkey") { ParentWindow = HWND_MESSAGE });
            _source.AddHook(WndProc);
            Active = Native.RegisterHotKey(_source.Handle, HotkeyId, parsed.Value.Modifiers | MOD_NOREPEAT, parsed.Value.Key);
            if (!Active)
                Log.Warn($"No se pudo registrar el atajo {_combo}: probablemente lo usa otra aplicación");
        }
        catch (Exception ex)
        {
            Log.Error("No se pudo iniciar el atajo global", ex);
            Active = false;
        }
    }

    private IntPtr WndProc(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        if (msg == WM_HOTKEY && wParam.ToInt32() == HotkeyId)
        {
            handled = true;
            try { _callback(); } catch (Exception ex) { Log.Error("Error en el atajo global", ex); }
        }
        return IntPtr.Zero;
    }

    public void Dispose()
    {
        if (_source is not null)
        {
            if (Active) Native.UnregisterHotKey(_source.Handle, HotkeyId);
            _source.RemoveHook(WndProc);
            _source.Dispose();
            _source = null;
        }
        Active = false;
    }
}
