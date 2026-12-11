using System.Windows.Controls;

namespace Knobby;

public partial class AppRowView : UserControl
{
    public AppRowView()
    {
        InitializeComponent();
        SliderHelpers.Attach(VolumeSlider); // rueda, doble clic y arrastre
    }
}
