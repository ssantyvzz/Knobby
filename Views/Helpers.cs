using System;
using System.Security.Cryptography;
using System.Text;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using Knobby.ViewModels;

namespace Knobby;

/// <summary>
/// EN: Segoe Fluent Icons glyphs for the volume level.
/// ES: Glifos de Segoe Fluent Icons según el nivel de volumen.
/// </summary>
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
}

/// <summary>
/// EN: Level meter: rises instantly, falls smoothly.
/// ES: Medidor de nivel: sube al instante, cae suave.
/// </summary>
internal static class MeterMath
{
    /// <param name="current">EN: Displayed level (0–1). ES: Nivel mostrado (0–1).</param>
    /// <param name="peak">EN: Raw audio peak (0–1). ES: Pico de audio sin procesar (0–1).</param>
    public static double Next(double current, double peak)
    {
        double level = Math.Sqrt(Math.Clamp(peak, 0, 1)); // EN: more perceptual than linear. ES: curva más perceptual que la lineal.
        double value = Math.Max(level, current * Config.MeterDecay);
        return value < 0.01 ? 0 : value;
    }
}

/// <summary>
/// EN: Behavior shared by every volume slider.
/// ES: Comportamiento común de todos los sliders de volumen.
/// </summary>
internal static class SliderHelpers
{
    /// <summary>
    /// EN: View-owned behavior: mouse wheel (±2, Shift ±1), double-click (reset to 100 %) and telling the
    /// view model the user is dragging. The value itself travels through the Binding.
    /// ES: Comportamiento propio de la vista: rueda (±2, Shift ±1), doble clic (100 %) y aviso al
    /// ViewModel de que el usuario está arrastrando. El valor viaja por el Binding.
    /// </summary>
    public static void Attach(Slider slider)
    {
        slider.PreviewMouseWheel += (_, e) => OnWheel(slider, e);
        slider.PreviewMouseLeftButtonDown += (_, e) => OnMouseDown(slider, e);
        slider.PreviewMouseLeftButtonUp += (_, _) => EndDrag(slider);
        slider.LostMouseCapture += (_, _) => EndDrag(slider);
    }

    private static InteractiveViewModel? ViewModelOf(Slider slider) => slider.DataContext as InteractiveViewModel;

    private static void OnWheel(Slider slider, MouseWheelEventArgs e)
    {
        ViewModelOf(slider)?.Touch();
        int step = (Keyboard.Modifiers & ModifierKeys.Shift) != 0 ? Config.WheelStepFine : Config.WheelStep;
        int dir = e.Delta > 0 ? 1 : -1;
        slider.Value = Math.Clamp(Math.Round(slider.Value) + dir * step, 0, 100);
        e.Handled = true; // EN: keeps the wheel from also scrolling the list. ES: evita que la rueda también desplace la lista.
    }

    private static void OnMouseDown(Slider slider, MouseButtonEventArgs e)
    {
        if (e.ClickCount == 2)
        {
            slider.Value = Config.ResetValue;
            e.Handled = true;
            return;
        }
        if (ViewModelOf(slider) is { } vm) vm.IsDragging = true;
    }

    private static void EndDrag(Slider slider)
    {
        if (ViewModelOf(slider) is not { } vm) return;
        vm.IsDragging = false;
        vm.Touch(); // EN: a short margin after release. ES: un margen corto tras soltar.
    }
}

internal static class ColorUtil
{
    /// <summary>
    /// EN: Stable color per name (circle with the initial when an app has no icon): the hash picks the hue.
    /// ES: Color estable por nombre (círculo con inicial cuando no hay icono): el hash elige el tono.
    /// </summary>
    public static Color FromName(string name)
    {
        var hash = MD5.HashData(Encoding.UTF8.GetBytes(name.ToLowerInvariant()));
        return FromHsv(hash[0] / 255.0 * 6, saturation: 0.55, value: 0.75);
    }

    /// <summary>EN: HSV → RGB, with the hue expressed in sixths of the color wheel (0–6). ES: HSV → RGB, con el tono en sextos de la rueda de color (0–6).</summary>
    private static Color FromHsv(double hue, double saturation, double value)
    {
        int i = (int)hue;
        double f = hue - i;
        double p = value * (1 - saturation);
        double q = value * (1 - saturation * f);
        double t = value * (1 - saturation * (1 - f));
        (double r, double g, double b) = (i % 6) switch
        {
            0 => (value, t, p), 1 => (q, value, p), 2 => (p, value, t),
            3 => (p, q, value), 4 => (t, p, value), _ => (value, p, q),
        };
        return Color.FromRgb((byte)(r * 255), (byte)(g * 255), (byte)(b * 255));
    }
}
