using System.Windows;
using System.Windows.Controls;
using Knobby.Services;

namespace Knobby;

/// <summary>
/// EN: Small modal dialog that asks for one line of text (used for the preset name).
/// ES: Diálogo modal pequeño que pide una línea de texto (se usa para el nombre del preset).
/// </summary>
internal sealed class InputDialog : Window
{
    private readonly TextBox _box = new() { Margin = new Thickness(0, 8, 0, 14) };

    /// <summary>EN: Trimmed text, set only when the user confirms. ES: Texto recortado; solo se fija si el usuario confirma.</summary>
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

        var panel = new StackPanel { Margin = new Thickness(16) };
        panel.Children.Add(new TextBlock { Text = prompt });
        panel.Children.Add(_box);
        panel.Children.Add(BuildButtons());
        Content = panel;

        Loaded += (_, _) => _box.Focus();
    }

    private StackPanel BuildButtons()
    {
        var ok = new Button { Content = Loc.Get("Common_Save"), IsDefault = true, MinWidth = 80, Margin = new Thickness(0, 0, 8, 0) };
        ok.Click += (_, _) => { Result = _box.Text.Trim(); DialogResult = true; };
        var cancel = new Button { Content = Loc.Get("Common_Cancel"), IsCancel = true, MinWidth = 80 };

        var buttons = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right };
        buttons.Children.Add(ok);
        buttons.Children.Add(cancel);
        return buttons;
    }
}
