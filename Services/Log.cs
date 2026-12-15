using System;
using System.IO;

namespace Knobby.Services;

/// <summary>
/// EN: Minimal file logger writing to %APPDATA%\Knobby\error.log. Never throws.
/// ES: Registro sencillo en %APPDATA%\Knobby\error.log. Nunca lanza excepciones.
/// </summary>
public static class Log
{
    /// <summary>EN: The log is truncated at startup beyond this size. ES: Al iniciar, el registro se vacía si supera este tamaño.</summary>
    private const long MaxSizeBytes = 500_000;

    private static readonly object Gate = new();
    private static string? _path;

    /// <summary>
    /// EN: Sets the log path and truncates an oversized file. Until called, all writes are ignored.
    /// ES: Fija la ruta del registro y vacía el archivo si es demasiado grande. Hasta entonces se ignoran las escrituras.
    /// </summary>
    public static void Init()
    {
        _path = Path.Combine(AppPaths.DataDir, "error.log");
        try
        {
            var file = new FileInfo(_path);
            if (file.Exists && file.Length > MaxSizeBytes) File.WriteAllText(_path, "");
        }
        catch { }
    }

    public static void Info(string msg) => Write("INFO", msg, null);
    public static void Warn(string msg) => Write("WARNING", msg, null);
    public static void Error(string msg, Exception? ex = null) => Write("ERROR", msg, ex);

    private static void Write(string level, string msg, Exception? ex)
    {
        if (_path is null) return;
        string details = ex is null ? "" : Environment.NewLine + ex;
        try
        {
            lock (Gate)
                File.AppendAllText(_path, $"{DateTime.Now:yyyy-MM-dd HH:mm:ss} {level} {msg}{details}{Environment.NewLine}");
        }
        catch { } // EN: logging must never break the app. ES: el registro nunca debe romper la app.
    }
}
