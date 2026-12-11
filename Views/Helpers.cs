using System;
using System.Security.Cryptography;
using System.Text;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using VolumeControl.ViewModels;

namespace VolumeControl;

internal static class VolumeIcons
{
    public static string Symbol(int volume, bool muted)
    {
        if (muted) return "\uE74F";
        if (volume <= 0) return "\uE992";
        if (volume <= 33) return "\uE993";
        if (volume <= 66) return "\uE994";
        return "\uE995";
    }

    public static readonly FontFamily GlyphFont = new("Segoe Fluent Icons, Segoe MDL2 Assets");
}

/// <summary>Medidor de nivel: sube al instante, cae suave.</summary>
internal static class MeterMath
{
    public static double Next(double current, double peak)
    {
        double level = Math.Sqrt(Math.Clamp(peak, 0, 1)); // curva más perceptual que la lineal
        double value = Math.Max(level, current * Config.MeterDecay);
        return value < 0.01 ? 0 : value;
    }
}

internal static class SliderHelpers
{
    /// <summary>
    /// Comportamiento propio de la vista: rueda (±2, Shift ±1), doble clic (100 %) y aviso al
    /// ViewModel de que el usuario está arrastrando. El valor viaja por el Binding.
    /// </summary>
    public static void Attach(Slider slider)
    {
        slider.PreviewMouseWheel += (_, e) =>
        {
            if (slider.DataContext is InteractiveViewModel vm) vm.Touch();
            int step = (Keyboard.Modifiers & ModifierKeys.Shift) != 0 ? Config.WheelStepFine : Config.WheelStep;
            int dir = e.Delta > 0 ? 1 : -1;
            slider.Value = Math.Clamp(Math.Round(slider.Value) + dir * step, 0, 100);
            e.Handled = true; // evita que la rueda también desplace la lista
        };
        slider.PreviewMouseLeftButtonDown += (_, e) =>
        {
            if (e.ClickCount == 2)
            {
                slider.Value = Config.ResetValue;
                e.Handled = true;
                return;
            }
            if (slider.DataContext is InteractiveViewModel vm) vm.IsDragging = true;
        };
        slider.PreviewMouseLeftButtonUp += (_, _) => EndDrag(slider);
        slider.LostMouseCapture += (_, _) => EndDrag(slider);
    }

    private static void EndDrag(Slider slider)
    {
        if (slider.DataContext is InteractiveViewModel vm)
        {
            vm.IsDragging = false;
            vm.Touch(); // un margen corto tras soltar
        }
    }
}

internal static class ColorUtil
{
    /// <summary>Color estable por nombre (círculo con inicial cuando no hay icono).</summary>
    public static Color FromName(string name)
    {
        var d = MD5.HashData(Encoding.UTF8.GetBytes(name.ToLowerInvariant()));
        double h = d[0] / 255.0 * 6, s = 0.55, v = 0.75;
        int i = (int)h; double f = h - i;
        double p = v * (1 - s), q = v * (1 - s * f), t = v * (1 - s * (1 - f));
        (double r, double g, double b) = (i % 6) switch
        {
            0 => (v, t, p), 1 => (q, v, p), 2 => (p, v, t),
            3 => (p, q, v), 4 => (t, p, v), _ => (v, p, q),
        };
        return Color.FromRgb((byte)(r * 255), (byte)(g * 255), (byte)(b * 255));
    }
}
