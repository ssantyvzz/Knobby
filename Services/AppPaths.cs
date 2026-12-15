using System;
using System.IO;

namespace Knobby.Services;

/// <summary>
/// EN: Well-known application paths.
/// ES: Rutas conocidas de la aplicación.
/// </summary>
public static class AppPaths
{
    /// <summary>
    /// EN: %APPDATA%\Knobby, created on demand. Same folder as the Python version, so presets are reused.
    /// ES: %APPDATA%\Knobby, se crea si no existe. Misma carpeta que la versión Python: se reutilizan los presets.
    /// </summary>
    public static string DataDir
    {
        get
        {
            var path = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Knobby");
            try { Directory.CreateDirectory(path); } catch { }
            return path;
        }
    }
}
