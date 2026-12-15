using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media.Imaging;
using DrawingColor = System.Drawing.Color;
using ImageSource = System.Windows.Media.ImageSource;
using WpfColor = System.Windows.Media.Color;

namespace Knobby.Services;

/// <summary>
/// EN: App icons (speaker over the Windows accent color) and helpers to load the packaged .ico.
/// ES: Iconos de la app (altavoz sobre el color de acento de Windows) y utilidades para cargar el .ico incluido.
/// </summary>
internal static class IconFactory
{
    /// <summary>EN: Supersampling factor for smooth edges. ES: Factor de supermuestreo para bordes suaves.</summary>
    private const int Supersample = 4;

    private static readonly Uri AppIconUri = new("pack://application:,,,/Assets/Knobby.ico");

    public static WpfColor Accent => SystemParameters.WindowGlassColor;

    // ---------- Drawn icon (fallback) / Icono dibujado (respaldo) ----------
    private static Bitmap Draw(WpfColor accent, int size)
    {
        int s = size * Supersample;
        using var big = new Bitmap(s, s, PixelFormat.Format32bppArgb);
        using (var g = Graphics.FromImage(big))
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(DrawingColor.Transparent);
            DrawBackground(g, accent, s);
            DrawSpeaker(g, ForegroundFor(accent), s);
        }

        // EN: Downscale the supersampled image. ES: Se reduce la imagen supermuestreada.
        var result = new Bitmap(size, size, PixelFormat.Format32bppArgb);
        using (var g = Graphics.FromImage(result))
        {
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            g.DrawImage(big, 0, 0, size, size);
        }
        return result;
    }

    private static void DrawBackground(Graphics g, WpfColor accent, int s)
    {
        using var brush = new SolidBrush(DrawingColor.FromArgb(accent.R, accent.G, accent.B));
        g.FillEllipse(brush, 0, 0, s - 1, s - 1);
    }

    /// <summary>EN: Dark glyph on light accents, white otherwise. ES: Glifo oscuro sobre acentos claros y blanco en el resto.</summary>
    private static DrawingColor ForegroundFor(WpfColor accent)
    {
        double luminance = (0.2126 * accent.R + 0.7152 * accent.G + 0.0722 * accent.B) / 255;
        return luminance > 0.6 ? DrawingColor.FromArgb(32, 32, 32) : DrawingColor.White;
    }

    /// <summary>EN: Speaker body plus one sound wave. ES: Cuerpo del altavoz y una onda de sonido.</summary>
    private static void DrawSpeaker(Graphics g, DrawingColor color, int s)
    {
        PointF P(double x, double y) => new((float)(x * s), (float)(y * s));

        using (var brush = new SolidBrush(color))
            g.FillPolygon(brush, new[] { P(.28, .42), P(.38, .42), P(.52, .30), P(.52, .70), P(.38, .58), P(.28, .58) });

        using var pen = new Pen(color, s * 0.045f);
        g.DrawArc(pen, 0.40f * s, 0.34f * s, 0.30f * s, 0.32f * s, -50, 100);
    }

    /// <summary>
    /// EN: Draws the icon, converts its HICON and always releases the native handle.
    /// ES: Dibuja el icono, convierte su HICON y siempre libera el identificador nativo.
    /// </summary>
    private static T FromDrawnIcon<T>(WpfColor accent, int size, Func<IntPtr, T> convert)
    {
        using var bitmap = Draw(accent, size);
        IntPtr handle = bitmap.GetHicon();
        try { return convert(handle); }
        finally { Native.DestroyIcon(handle); }
    }

    public static Icon MakeIcon(WpfColor accent, int size = 32) =>
        FromDrawnIcon(accent, size, handle => (Icon)Icon.FromHandle(handle).Clone());

    public static ImageSource MakeImageSource(WpfColor accent, int size = 64) =>
        FromDrawnIcon(accent, size, handle =>
        {
            var source = Imaging.CreateBitmapSourceFromHIcon(handle, Int32Rect.Empty, BitmapSizeOptions.FromEmptyOptions());
            source.Freeze();
            return source;
        });

    // ---------- Packaged icon / Icono incluido ----------
    /// <summary>
    /// EN: Icon from Assets/Knobby.ico (closest size inside the .ico); null if it cannot be loaded.
    /// ES: Icono de Assets/Knobby.ico (tamaño más cercano dentro del .ico); null si no se pudo cargar.
    /// </summary>
    private static Icon? LoadAppIcon(System.Drawing.Size size)
    {
        try
        {
            var info = System.Windows.Application.GetResourceStream(AppIconUri);
            if (info is null) return null;
            using var stream = info.Stream;
            return new Icon(stream, size);
        }
        catch (Exception ex) { Log.Warn($"No se pudo cargar Assets/Knobby.ico: {ex.Message}"); return null; }
    }

    /// <summary>EN: Tray icon: the packaged asset, or the drawn one if missing. ES: Icono de la bandeja: el del asset, o el dibujado si falta.</summary>
    public static Icon MakeTrayIcon() =>
        LoadAppIcon(System.Windows.Forms.SystemInformation.SmallIconSize)
        ?? MakeIcon(Accent);

    /// <summary>EN: Window icon: the packaged asset (multi-size .ico), or the drawn one if missing. ES: Icono de la ventana: el del asset (.ico multitamaño), o el dibujado si falta.</summary>
    public static ImageSource MakeWindowIcon()
    {
        try
        {
            var frame = BitmapFrame.Create(AppIconUri);
            frame.Freeze();
            return frame;
        }
        catch (Exception ex)
        {
            Log.Warn($"No se pudo cargar el icono de la ventana: {ex.Message}");
            return MakeImageSource(Accent, 256);
        }
    }
}

/// <summary>
/// EN: Per-application icon extracted from its .exe (cached). Null when it cannot be extracted.
/// ES: Icono de cada aplicación, extraído de su .exe (con caché). Null si no se puede.
/// </summary>
internal sealed class IconProvider
{
    private readonly System.Collections.Generic.Dictionary<string, ImageSource?> _cache = new();

    public ImageSource? Get(AppGroup group)
    {
        string key = group.Exe ?? group.Name;
        if (_cache.TryGetValue(key, out var cached)) return cached;

        var image = group.Exe is null ? null : Extract(group.Exe);
        _cache[key] = image; // EN: failures are cached too, to avoid retrying every poll. ES: los fallos también se guardan para no reintentar en cada sondeo.
        return image;
    }

    private static ImageSource? Extract(string exe)
    {
        try
        {
            using var icon = Icon.ExtractAssociatedIcon(exe);
            if (icon is null) return null;
            var source = Imaging.CreateBitmapSourceFromHIcon(icon.Handle, Int32Rect.Empty, BitmapSizeOptions.FromEmptyOptions());
            source.Freeze();
            return source;
        }
        catch { return null; /* EN: Store apps or elevated processes. ES: apps de la Store o procesos elevados. */ }
    }
}
