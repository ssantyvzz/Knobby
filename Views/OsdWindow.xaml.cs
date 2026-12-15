using System;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media.Animation;
using System.Windows.Threading;
using Knobby.Services;

namespace Knobby;

/// <summary>
/// EN: Floating volume indicator: it never takes focus, lets clicks through and fades out on its own.
/// ES: Indicador flotante de volumen: no roba el foco, deja pasar los clics y se desvanece solo.
/// </summary>
public partial class OsdWindow : Window
{
    private const int GWL_EXSTYLE = -20;
    private const int WS_EX_TRANSPARENT = 0x00000020;
    private const int WS_EX_TOOLWINDOW = 0x00000080;
    private const int WS_EX_NOACTIVATE = 0x08000000;

    private const int VisibleMs = 1200;  // EN: time shown before fading. ES: tiempo visible antes de desvanecerse.
    private const int FadeMs = 250;
    private const double TopOffset = 60; // EN: distance from the top of the work area. ES: distancia al borde superior del área de trabajo.

    private readonly DispatcherTimer _timer = new() { Interval = TimeSpan.FromMilliseconds(VisibleMs) };

    /// <summary>EN: Avoids an old fade-out hiding a newer notice. ES: Evita que un desvanecimiento antiguo oculte un aviso nuevo.</summary>
    private int _generation;

    public OsdWindow()
    {
        InitializeComponent();
        SourceInitialized += (_, _) => MakeClickThrough();
        _timer.Tick += (_, _) => { _timer.Stop(); FadeOut(); };
    }

    /// <summary>
    /// EN: Extended styles: clicks pass through, no taskbar/Alt+Tab entry and it never activates.
    /// ES: Estilos extendidos: los clics pasan, no aparece en la barra ni en Alt+Tab y nunca se activa.
    /// </summary>
    private void MakeClickThrough()
    {
        try
        {
            var hwnd = new WindowInteropHelper(this).Handle;
            int style = Native.GetWindowLong(hwnd, GWL_EXSTYLE);
            Native.SetWindowLong(hwnd, GWL_EXSTYLE, style | WS_EX_TRANSPARENT | WS_EX_TOOLWINDOW | WS_EX_NOACTIVATE);
        }
        catch (Exception ex) { Log.Error("No se pudo configurar el OSD", ex); }
    }

    /// <summary>
    /// EN: Shows (or refreshes) the indicator with the given volume and restarts the hide timer.
    /// ES: Muestra (o refresca) el indicador con el volumen indicado y reinicia el temporizador de ocultar.
    /// </summary>
    public void ShowLevel(int volume, bool muted)
    {
        UpdateContent(volume, muted);

        _timer.Stop();
        _generation++;
        BeginAnimation(OpacityProperty, null); // EN: cancels a fade-out in progress. ES: cancela un desvanecimiento en curso.
        Opacity = 1;

        CenterAtTop();
        if (!IsVisible) Show();
        _timer.Start();
    }

    private void UpdateContent(int volume, bool muted)
    {
        GlyphText.Text = VolumeIcons.Symbol(volume, muted);
        int fill = muted ? 0 : Math.Clamp(volume, 0, 100);
        FillColumn.Width = new GridLength(fill, GridUnitType.Star);
        RestColumn.Width = new GridLength(100 - fill, GridUnitType.Star);
        PercentText.Text = muted ? Loc.Get("Osd_Muted") : $"{volume}%";
    }

    private void CenterAtTop()
    {
        var area = SystemParameters.WorkArea;
        Left = area.Left + (area.Width - Width) / 2;
        Top = area.Top + TopOffset;
    }

    private void FadeOut()
    {
        int generation = _generation;
        var animation = new DoubleAnimation(0, TimeSpan.FromMilliseconds(FadeMs));
        animation.Completed += (_, _) =>
        {
            if (generation == _generation) Hide();
        };
        BeginAnimation(OpacityProperty, animation);
    }
}
