using System;
using System.IO;

namespace VolumeControl.Services;

/// <summary>Registro sencillo en %APPDATA%\ControlVolumen\error.log.</summary>
public static class Log
{
    private static readonly object Gate = new();
    private static string? _path;

    public static void Init()
    {
        _path = Path.Combine(AppPaths.DataDir, "error.log");
        try
        {
            var fi = new FileInfo(_path);
            if (fi.Exists && fi.Length > 500_000) File.WriteAllText(_path, "");
        }
        catch { }
    }

    public static void Info(string msg) => Write("INFO", msg, null);
    public static void Warn(string msg) => Write("WARNING", msg, null);
    public static void Error(string msg, Exception? ex = null) => Write("ERROR", msg, ex);

    private static void Write(string level, string msg, Exception? ex)
    {
        if (_path is null) return;
        try
        {
            lock (Gate)
                File.AppendAllText(_path,
                    $"{DateTime.Now:yyyy-MM-dd HH:mm:ss} {level} {msg}{(ex is null ? "" : Environment.NewLine + ex)}{Environment.NewLine}");
        }
        catch { }
    }
}
