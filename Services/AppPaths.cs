using System;
using System.IO;

namespace VolumeControl.Services;

public static class AppPaths
{
    /// <summary>%APPDATA%\ControlVolumen (misma carpeta que la versión Python: se reutilizan los presets).</summary>
    public static string DataDir
    {
        get
        {
            var path = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "ControlVolumen");
            try { Directory.CreateDirectory(path); } catch { }
            return path;
        }
    }
}
