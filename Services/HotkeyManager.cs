using System;
using System.Collections.Generic;
using System.Windows.Interop;

namespace Knobby.Services;

/// <summary>
/// EN: Parses hotkey strings such as "ctrl+alt+v" into Win32 modifiers and a virtual-key code.
/// ES: Convierte textos de atajo como "ctrl+alt+v" en modificadores Win32 y código de tecla virtual.
/// </summary>
public static class HotkeyParser
{
    // Win32 modifier flags / Indicadores de modificador de Win32
    private const uint ModAlt = 0x0001;
    private const uint ModControl = 0x0002;
    private const uint ModShift = 0x0004;
    private const uint ModWin = 0x0008;

    private const uint VkF1 = 0x70;

    /// <summary>
    /// EN: 'ctrl+alt+v' → (modifiers, virtual-key code); null if invalid. At least one modifier and exactly one key are required.
    /// ES: 'ctrl+alt+v' → (modificadores, código de tecla virtual); null si no es válida. Exige al menos un modificador y una sola tecla.
    /// </summary>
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
                case "alt": modifiers |= ModAlt; continue;
                case "ctrl" or "control": modifiers |= ModControl; continue;
                case "shift": modifiers |= ModShift; continue;
                case "win" or "windows" or "super": modifiers |= ModWin; continue;
            }
            if (key is not null) return null; // EN: only one key. ES: solo una tecla.
            if (ParseKey(part) is not uint parsedKey) return null;
            key = parsedKey;
        }
        // EN: A modifier is mandatory, otherwise a plain key would be "stolen" system-wide.
        // ES: Exige al menos un modificador (si no, se "robaría" una tecla normal a todo el sistema).
        return key is null || modifiers == 0 ? null : (modifiers, key.Value);
    }

    /// <summary>EN: Letter/digit, named key or F1–F24. ES: Letra/dígito, tecla con nombre o F1–F24.</summary>
    private static uint? ParseKey(string part)
    {
        if (part.Length == 1 && char.IsAsciiLetterOrDigit(part[0])) return char.ToUpperInvariant(part[0]);
        if (NamedKey(part) is uint named) return named;
        if (part[0] == 'f' && int.TryParse(part[1..], out int number) && number is >= 1 and <= 24)
            return VkF1 + (uint)(number - 1);
        return null;
    }

    private static uint? NamedKey(string name) => name switch
    {
        "space" => 0x20, "enter" or "return" => 0x0D, "tab" => 0x09, "esc" or "escape" => 0x1B,
        "backspace" => 0x08, "insert" => 0x2D, "delete" => 0x2E, "home" => 0x24, "end" => 0x23,
        "pageup" => 0x21, "pagedown" => 0x22, "left" => 0x25, "up" => 0x26, "right" => 0x27, "down" => 0x28,
        _ => null,
    };
}

/// <summary>
/// EN: Several global hotkeys through RegisterHotKey on a single message-only window.
/// Windows only notifies about the registered combinations; there are no keyboard hooks.
/// ES: Varios atajos globales con RegisterHotKey sobre una única ventana de solo mensajes.
/// Windows solo avisa de las combinaciones registradas; no hay ganchos de teclado.
/// </summary>
public sealed class HotkeyManager : IDisposable
{
    private const int WM_HOTKEY = 0x0312;
    private const uint MOD_NOREPEAT = 0x4000;
    private static readonly IntPtr HWND_MESSAGE = new(-3);

    private readonly Dictionary<int, Action> _actions = new();
    private HwndSource? _source;
    private int _nextId = 0x5643;

    /// <summary>
    /// EN: Registers a hotkey. Returns false if it is invalid or already used by another application.
    /// ES: Registra un atajo. False si no es válido o ya lo usa otra aplicación.
    /// </summary>
    /// <param name="allowRepeat">
    /// EN: True so holding the key repeats the action. ES: True para que mantener la tecla pulsada repita la acción.
    /// </param>
    public bool Register(string combo, Action action, bool allowRepeat = false)
    {
        var parsed = HotkeyParser.Parse(combo);
        if (parsed is null)
        {
            Log.Warn($"Atajo no válido en la configuración: {combo}");
            return false;
        }
        try
        {
            var source = EnsureWindow();
            int id = _nextId++;
            uint modifiers = parsed.Value.Modifiers | (allowRepeat ? 0u : MOD_NOREPEAT);
            if (!Native.RegisterHotKey(source.Handle, id, modifiers, parsed.Value.Key))
            {
                Log.Warn($"No se pudo registrar el atajo {combo}: probablemente lo usa otra aplicación");
                return false;
            }
            _actions[id] = action;
            return true;
        }
        catch (Exception ex)
        {
            Log.Error($"No se pudo iniciar el atajo {combo}", ex);
            return false;
        }
    }

    /// <summary>
    /// EN: Creates the message-only window on first use; it receives WM_HOTKEY on the UI thread.
    /// ES: Crea la ventana de solo mensajes la primera vez; recibe WM_HOTKEY en el hilo de la UI.
    /// </summary>
    private HwndSource EnsureWindow()
    {
        if (_source is null)
        {
            _source = new HwndSource(new HwndSourceParameters("KnobbyHotkeys") { ParentWindow = HWND_MESSAGE });
            _source.AddHook(WndProc);
        }
        return _source;
    }

    private IntPtr WndProc(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        if (msg == WM_HOTKEY && _actions.TryGetValue(wParam.ToInt32(), out var action))
        {
            handled = true;
            try { action(); } catch (Exception ex) { Log.Error("Error en un atajo global", ex); }
        }
        return IntPtr.Zero;
    }

    /// <summary>
    /// EN: Removes every registered hotkey but keeps the message window.
    /// ES: Quita todos los atajos registrados, pero mantiene la ventana de mensajes.
    /// </summary>
    public void Clear() => UnregisterAll();

    public void Dispose()
    {
        if (_source is null) return;
        UnregisterAll();
        _source.RemoveHook(WndProc);
        _source.Dispose();
        _source = null;
    }

    private void UnregisterAll()
    {
        if (_source is null) return;
        foreach (var id in _actions.Keys) Native.UnregisterHotKey(_source.Handle, id);
        _actions.Clear();
    }
}
