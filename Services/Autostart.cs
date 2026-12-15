using System;
using Microsoft.Win32;

namespace Knobby.Services;

/// <summary>
/// EN: Start with Windows through the current-user Run key (no administrator rights needed).
/// ES: Inicio automático con Windows mediante la clave Run del usuario (sin permisos de administrador).
/// </summary>
public static class Autostart
{
    private const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
    private const string ValueName = "Knobby";

    /// <summary>EN: Command stored in the registry; starts hidden in the tray. ES: Comando guardado en el registro; arranca oculto en la bandeja.</summary>
    private static string Command => $"\"{Environment.ProcessPath}\" --hidden";

    public static bool IsEnabled()
    {
        try
        {
            using var key = Registry.CurrentUser.OpenSubKey(RunKey);
            return !string.IsNullOrEmpty(key?.GetValue(ValueName) as string);
        }
        catch { return false; }
    }

    /// <summary>
    /// EN: Adds or removes the Run entry. Returns false if the registry could not be written.
    /// ES: Añade o quita la entrada Run. Devuelve false si no se pudo escribir en el registro.
    /// </summary>
    public static bool SetEnabled(bool enabled)
    {
        try
        {
            using var key = Registry.CurrentUser.OpenSubKey(RunKey, writable: true);
            if (key is null) return false;
            if (enabled) key.SetValue(ValueName, Command, RegistryValueKind.String);
            else key.DeleteValue(ValueName, throwOnMissingValue: false);
            return true;
        }
        catch (Exception ex)
        {
            Log.Error("No se pudo cambiar el inicio automático", ex);
            return false;
        }
    }
}
