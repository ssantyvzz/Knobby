using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Windows;
using System.Windows.Interop;
using ImageSource = System.Windows.Media.ImageSource;
using System.Windows.Media.Imaging;

namespace Knobby.Services;

/// <summary>Iconos de la app (altavoz sobre el color de acento de Windows) e iconos de otras apps.</summary>
internal static class IconFactory
{
    public static System.Windows.Media.Color Accent => SystemParameters.WindowGlassColor;

    private static Bitmap Draw(System.Windows.Media.Color accent, int size)
    {
        int s = size * 4;
        using var big = new Bitmap(s, s, PixelFormat.Format32bppArgb);
        using (var g = Graphics.FromImage(big))
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(System.Drawing.Color.Transparent);
            using (var bg = new SolidBrush(System.Drawing.Color.FromArgb(accent.R, accent.G, accent.B)))
                g.FillEllipse(bg, 0, 0, s - 1, s - 1);

            double lum = (0.2126 * accent.R + 0.7152 * accent.G + 0.0722 * accent.B) / 255;
            var fg = lum > 0.6 ? System.Drawing.Color.FromArgb(32, 32, 32) : System.Drawing.Color.White;

            PointF P(double x, double y) => new((float)(x * s), (float)(y * s));
            using (var brush = new SolidBrush(fg))
                g.FillPolygon(brush, new[] { P(.28, .42), P(.38, .42), P(.52, .30), P(.52, .70), P(.38, .58), P(.28, .58) });
            using var pen = new Pen(fg, s * 0.045f);
            g.DrawArc(pen, 0.40f * s, 0.34f * s, 0.30f * s, 0.32f * s, -50, 100);
        }
        var result = new Bitmap(size, size, PixelFormat.Format32bppArgb);
        using (var g = Graphics.FromImage(result))
        {
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            g.DrawImage(big, 0, 0, size, size);
        }
        return result;
    }

    private static readonly Uri AppIconUri = new("pack://application:,,,/Assets/Knobby.ico");

    /// <summary>Icono del archivo Assets/Knobby.ico; null si no se pudo cargar.</summary>
    private static Icon? LoadAppIcon(System.Drawing.Size size)
    {
        try
        {
            var info = System.Windows.Application.GetResourceStream(AppIconUri);
            if (info is null) return null;
            using var stream = info.Stream;
            return new Icon(stream, size); // elige el tamaño más cercano dentro del .ico
        }
        catch (Exception ex) { Log.Warn($"No se pudo cargar Assets/Knobby.ico: {ex.Message}"); return null; }
    }

    /// <summary>Icono de la bandeja: el del asset, o el dibujado si falta.</summary>
    public static Icon MakeTrayIcon() =>
        LoadAppIcon(System.Windows.Forms.SystemInformation.SmallIconSize)
        ?? MakeIcon(Accent);

    /// <summary>Icono de la ventana: el del asset, o el dibujado si falta.</summary>
    public static ImageSource MakeWindowIcon()
    {
        try
        {
            var frame = BitmapFrame.Create(AppIconUri); // un .ico trae varios tamaños
            frame.Freeze();
            return frame;
        }
        catch (Exception ex)
        {
            Log.Warn($"No se pudo cargar el icono de la ventana: {ex.Message}");
            return MakeImageSource(Accent, 256);
        }
    }

    public static Icon MakeIcon(System.Windows.Media.Color accent, int size = 32)
    {
        using var bmp = Draw(accent, size);
        IntPtr h = bmp.GetHicon();
        try { return (Icon)Icon.FromHandle(h).Clone(); }
        finally { Native.DestroyIcon(h); }
    }

    public static ImageSource MakeImageSource(System.Windows.Media.Color accent, int size = 64)
    {
        using var bmp = Draw(accent, size);
        IntPtr h = bmp.GetHicon();
        try
        {
            var src = Imaging.CreateBitmapSourceFromHIcon(h, Int32Rect.Empty, BitmapSizeOptions.FromEmptyOptions());
            src.Freeze();
            return src;
        }
        finally { Native.DestroyIcon(h); }
    }
}

/// <summary>Icono de cada aplicación, extraído de su .exe (con caché). Null si no se puede.</summary>
internal sealed class IconProvider
{
    private readonly System.Collections.Generic.Dictionary<string, ImageSource?> _cache = new();

    public ImageSource? Get(AppGroup group)
    {
        string key = group.Exe ?? group.Name;
        if (_cache.TryGetValue(key, out var cached)) return cached;

        ImageSource? image = null;
        if (group.Exe is not null)
        {
            try
            {
                using var icon = Icon.ExtractAssociatedIcon(group.Exe);
                if (icon is not null)
                {
                    var src = Imaging.CreateBitmapSourceFromHIcon(icon.Handle, Int32Rect.Empty, BitmapSizeOptions.FromEmptyOptions());
                    src.Freeze();
                    image = src;
                }
            }
            catch { /* apps de la Store o procesos elevados */ }
        }
        _cache[key] = image;
        return image;
    }
}
