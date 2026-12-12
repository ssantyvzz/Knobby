using System;
using System.Collections.Generic;
using System.Windows.Interop;

namespace Knobby.Services;

public static class HotkeyParser
{
    /// <summary>'ctrl+alt+v' → (modificadores, código de tecla virtual); null si no es válida.</summary>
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
}

/// <summary>
/// Varios atajos globales con RegisterHotKey sobre una única ventana de solo mensajes.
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

    /// <summary>Registra un atajo. False si no es válido o ya lo usa otra aplicación.</summary>
    /// <param name="allowRepeat">True para que mantener la tecla pulsada repita la acción.</param>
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
            if (_source is null)
            {
                // Ventana de solo mensajes: recibe WM_HOTKEY en el hilo de la UI
                _source = new HwndSource(new HwndSourceParameters("KnobbyHotkeys") { ParentWindow = HWND_MESSAGE });
                _source.AddHook(WndProc);
            }
            int id = _nextId++;
            uint modifiers = parsed.Value.Modifiers | (allowRepeat ? 0u : MOD_NOREPEAT);
            if (!Native.RegisterHotKey(_source.Handle, id, modifiers, parsed.Value.Key))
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

    private IntPtr WndProc(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        if (msg == WM_HOTKEY && _actions.TryGetValue(wParam.ToInt32(), out var action))
        {
            handled = true;
            try { action(); } catch (Exception ex) { Log.Error("Error en un atajo global", ex); }
        }
        return IntPtr.Zero;
    }

    /// <summary>Quita todos los atajos registrados, pero mantiene la ventana de mensajes.</summary>
    public void Clear()
    {
        if (_source is null) return;
        foreach (var id in _actions.Keys) Native.UnregisterHotKey(_source.Handle, id);
        _actions.Clear();
    }

    public void Dispose()
    {
        if (_source is null) return;
        foreach (var id in _actions.Keys) Native.UnregisterHotKey(_source.Handle, id);
        _actions.Clear();
        _source.RemoveHook(WndProc);
        _source.Dispose();
        _source = null;
    }
}
