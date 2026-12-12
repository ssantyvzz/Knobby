using System.Windows;
using Knobby.ViewModels;

namespace Knobby;

public partial class SettingsWindow : Window
{
    public SettingsWindow(SettingsViewModel viewModel)
    {
        InitializeComponent();
        DataContext = viewModel;
        viewModel.CloseRequested += saved => DialogResult = saved;

        HotkeyCapture.Attach(ToggleBox);
        HotkeyCapture.Attach(UpBox);
        HotkeyCapture.Attach(DownBox);
        HotkeyCapture.Attach(MuteBox);
    }
}
