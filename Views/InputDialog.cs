using System.Windows;
using System.Windows.Controls;
using Knobby.Services;

namespace Knobby;

internal sealed class InputDialog : Window
{
    private readonly TextBox _box = new() { Margin = new Thickness(0, 8, 0, 14) };
    public string? Result { get; private set; }

    public InputDialog(Window owner, string title, string prompt, int maxLength)
    {
        Owner = owner;
        Title = title;
        Width = 300;
        SizeToContent = SizeToContent.Height;
        ResizeMode = ResizeMode.NoResize;
        ShowInTaskbar = false;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        _box.MaxLength = maxLength;

        var ok = new Button { Content = Loc.Get("Common_Save"), IsDefault = true, MinWidth = 80, Margin = new Thickness(0, 0, 8, 0) };
        ok.Click += (_, _) => { Result = _box.Text.Trim(); DialogResult = true; };
        var cancel = new Button { Content = Loc.Get("Common_Cancel"), IsCancel = true, MinWidth = 80 };
        var buttons = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right };
        buttons.Children.Add(ok);
        buttons.Children.Add(cancel);

        var panel = new StackPanel { Margin = new Thickness(16) };
        panel.Children.Add(new TextBlock { Text = prompt });
        panel.Children.Add(_box);
        panel.Children.Add(buttons);
        Content = panel;

        Loaded += (_, _) => _box.Focus();
    }
}
