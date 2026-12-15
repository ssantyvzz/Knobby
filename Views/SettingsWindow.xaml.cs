using System.Windows;
using Knobby.ViewModels;

namespace Knobby;

/// <summary>
/// EN: Settings dialog. The view model edits a copy of the preferences; this window only wires up the hotkey fields.
/// ES: Diálogo de configuración. El view model edita una copia de las preferencias; esta ventana solo prepara los campos de atajos.
/// </summary>
public partial class SettingsWindow : Window
{
    public SettingsWindow(SettingsViewModel viewModel)
    {
        InitializeComponent();
        DataContext = viewModel;
        viewModel.CloseRequested += saved => DialogResult = saved;

        foreach (var box in new[] { ToggleBox, UpBox, DownBox, MuteBox })
            HotkeyCapture.Attach(box);
    }
}
