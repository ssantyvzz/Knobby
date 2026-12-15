using System.Collections.Generic;
using System.Windows.Controls;
using System.Windows.Input;

namespace Knobby;

/// <summary>
/// EN: Turns a TextBox into a field that records the key combination pressed.
/// ES: Convierte un TextBox en un campo que graba la combinación de teclas pulsada.
/// </summary>
internal static class HotkeyCapture
{
    public static void Attach(TextBox box)
    {
        box.IsReadOnly = true;
        box.IsUndoEnabled = false;
        box.PreviewKeyDown += (_, e) => OnKeyDown(box, e);
    }

    private static void OnKeyDown(TextBox box, KeyEventArgs e)
    {
        var key = e.Key == Key.System ? e.SystemKey : e.Key; // EN: with Alt held the key arrives as "System". ES: con Alt pulsado la tecla llega como "System".
        var mods = Keyboard.Modifiers;

        // EN: Plain Tab and Escape keep working to navigate and close.
        // ES: Tab y Escape sin modificadores siguen funcionando para navegar y cerrar.
        if (mods == ModifierKeys.None && key is (Key.Tab or Key.Escape)) return;

        e.Handled = true;

        if (mods == ModifierKeys.None && key is (Key.Back or Key.Delete))
        {
            box.Text = ""; // EN: clears the hotkey. ES: vacía el atajo.
            return;
        }
        if (IsModifierOrIgnorable(key)) return; // EN: only a modifier so far: wait for the key. ES: solo un modificador: se espera la tecla.

        var name = KeyName(key);
        if (name is null || mods == ModifierKeys.None) return; // EN: needs a valid key and a modifier. ES: exige tecla válida y un modificador.

        box.Text = BuildCombo(mods, name);
    }

    private static bool IsModifierOrIgnorable(Key key) =>
        key is Key.LeftCtrl or Key.RightCtrl or Key.LeftAlt or Key.RightAlt
            or Key.LeftShift or Key.RightShift or Key.LWin or Key.RWin
            or Key.None or Key.DeadCharProcessed or Key.ImeProcessed;

    /// <summary>EN: "ctrl+alt+shift+win+key" order, as HotkeyParser expects. ES: Orden "ctrl+alt+shift+win+tecla", como lo espera HotkeyParser.</summary>
    private static string BuildCombo(ModifierKeys mods, string keyName)
    {
        var parts = new List<string>();
        if (mods.HasFlag(ModifierKeys.Control)) parts.Add("ctrl");
        if (mods.HasFlag(ModifierKeys.Alt)) parts.Add("alt");
        if (mods.HasFlag(ModifierKeys.Shift)) parts.Add("shift");
        if (mods.HasFlag(ModifierKeys.Windows)) parts.Add("win");
        parts.Add(keyName);
        return string.Join("+", parts);
    }

    /// <summary>EN: Key name in the format HotkeyParser understands; null if unsupported. ES: Nombre de la tecla en el formato que entiende HotkeyParser; null si no se admite.</summary>
    private static string? KeyName(Key key)
    {
        if (key >= Key.A && key <= Key.Z) return ((char)('a' + (key - Key.A))).ToString();
        if (key >= Key.D0 && key <= Key.D9) return ((char)('0' + (key - Key.D0))).ToString();
        if (key >= Key.F1 && key <= Key.F24) return "f" + (key - Key.F1 + 1);
        return key switch
        {
            Key.Space => "space",
            Key.Enter => "enter",
            Key.Tab => "tab",
            Key.Escape => "esc",
            Key.Insert => "insert",
            Key.Delete => "delete",
            Key.Home => "home",
            Key.End => "end",
            Key.Prior => "pageup",
            Key.Next => "pagedown",
            Key.Left => "left",
            Key.Up => "up",
            Key.Right => "right",
            Key.Down => "down",
            _ => null,
        };
    }
}
