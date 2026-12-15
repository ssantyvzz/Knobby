using System.Windows.Controls;

namespace Knobby;

/// <summary>
/// EN: One mixer row. All state comes from AppRowViewModel through bindings.
/// ES: Una fila del mezclador. Todo el estado llega de AppRowViewModel mediante bindings.
/// </summary>
public partial class AppRowView : UserControl
{
    public AppRowView()
    {
        InitializeComponent();
        SliderHelpers.Attach(VolumeSlider); // EN: wheel, double-click and drag. ES: rueda, doble clic y arrastre.
    }
}
