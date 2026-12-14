using System;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media.Animation;
using System.Windows.Threading;
using Knobby.Services;

namespace Knobby;

/// <summary>Indicador flotante de volumen: no roba el foco, deja pasar los clics y se desvanece solo.</summary>
public partial class OsdWindow : Window
{
    private const int GWL_EXSTYLE = -20;
    private const int WS_EX_TRANSPARENT = 0x00000020;
    private const int WS_EX_TOOLWINDOW = 0x00000080;
    private const int WS_EX_NOACTIVATE = 0x08000000;

    private readonly DispatcherTimer _timer = new() { Interval = TimeSpan.FromMilliseconds(1200) };
    private int _generation; // evita que un desvanecimiento antiguo oculte un aviso nuevo

    public OsdWindow()
    {
        InitializeComponent();
        SourceInitialized += (_, _) => MakeClickThrough();
        _timer.Tick += (_, _) => { _timer.Stop(); FadeOut(); };
    }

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

    public void ShowLevel(int volume, bool muted)
    {
        GlyphText.Text = VolumeIcons.Symbol(volume, muted);
        int fill = muted ? 0 : Math.Clamp(volume, 0, 100);
        FillColumn.Width = new GridLength(fill, GridUnitType.Star);
        RestColumn.Width = new GridLength(100 - fill, GridUnitType.Star);
        PercentText.Text = muted ? Loc.Get("Osd_Muted") : $"{volume}%";

        _timer.Stop();
        _generation++;
        BeginAnimation(OpacityProperty, null); // cancela un desvanecimiento en curso
        Opacity = 1;

        var area = SystemParameters.WorkArea;
        Left = area.Left + (area.Width - Width) / 2;
        Top = area.Top + 60;
        if (!IsVisible) Show();
        _timer.Start();
    }

    private void FadeOut()
    {
        int generation = _generation;
        var animation = new DoubleAnimation(0, TimeSpan.FromMilliseconds(250));
        animation.Completed += (_, _) =>
        {
            if (generation == _generation) Hide();
        };
        BeginAnimation(OpacityProperty, animation);
    }
}
