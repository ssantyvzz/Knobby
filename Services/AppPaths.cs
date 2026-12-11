using System;
using System.IO;

namespace Knobby.Services;

public static class AppPaths
{
    /// <summary>%APPDATA%\Knobby (misma carpeta que la versión Python: se reutilizan los presets).</summary>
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
