using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

namespace Knobby.Services;

/// <summary>Icono de la bandeja del sistema (WinForms NotifyIcon, único uso de WinForms).</summary>
public sealed class TrayService : IDisposable
{
    private readonly NotifyIcon _icon;
    private readonly ContextMenuStrip _menu = new();
    private readonly Func<IEnumerable<string>> _presetNames;

    public event Action? ToggleRequested;
    public event Action? QuitRequested;
    public event Action<string>? PresetRequested;

    public TrayService(Func<IEnumerable<string>> presetNames)
    {
        _presetNames = presetNames;
        _menu.Opening += (_, _) => RebuildMenu(); // dinámico: se evalúa al abrir el menú
        _icon = new NotifyIcon
        {
            Icon = IconFactory.MakeIcon(IconFactory.Accent),
            Text = Config.AppTitle,
            ContextMenuStrip = _menu,
            Visible = true,
        };
        _icon.MouseClick += (_, e) =>
        {
            if (e.Button == MouseButtons.Left) ToggleRequested?.Invoke();
        };
    }

    private void RebuildMenu()
    {
        _menu.Items.Clear();

        var toggle = new ToolStripMenuItem(Loc.Get("Tray_Toggle")) { Font = new Font(_menu.Font, FontStyle.Bold) };
        toggle.Click += (_, _) => ToggleRequested?.Invoke();
        _menu.Items.Add(toggle);

        List<string> names;
        try { names = new List<string>(_presetNames()); } catch { names = new(); }
        if (names.Count > 0)
        {
            _menu.Items.Add(new ToolStripSeparator());
            var presets = new ToolStripMenuItem(Loc.Get("Tray_Presets"));
            foreach (var name in names)
            {
                var item = new ToolStripMenuItem(name);
                var captured = name;
                item.Click += (_, _) => PresetRequested?.Invoke(captured);
                presets.DropDownItems.Add(item);
            }
            _menu.Items.Add(presets);
        }

        _menu.Items.Add(new ToolStripSeparator());
        var auto = new ToolStripMenuItem(Loc.Get("Common_Autostart")) { Checked = Autostart.IsEnabled(), CheckOnClick = false };
        auto.Click += (_, _) => Autostart.SetEnabled(!Autostart.IsEnabled());
        _menu.Items.Add(auto);

        var quit = new ToolStripMenuItem(Loc.Get("Tray_Quit"));
        quit.Click += (_, _) => QuitRequested?.Invoke();
        _menu.Items.Add(quit);
    }

    public void SetTooltip(string text) =>
        _icon.Text = text.Length > 63 ? text[..63] : text; // límite de NotifyIcon

    public void Notify(string text)
    {
        try { _icon.ShowBalloonTip(2000, Config.AppTitle, text, ToolTipIcon.Info); } catch { }
    }

    public void Dispose()
    {
        _icon.Visible = false;
        _icon.Dispose();
        _menu.Dispose();
    }
}
