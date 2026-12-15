using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

namespace Knobby.Services;

/// <summary>
/// EN: System tray icon (WinForms NotifyIcon, the only use of WinForms besides icon drawing).
/// ES: Icono de la bandeja del sistema (WinForms NotifyIcon, único uso de WinForms además del dibujo de iconos).
/// </summary>
public sealed class TrayService : IDisposable
{
    /// <summary>EN: NotifyIcon.Text limit. ES: Límite de NotifyIcon.Text.</summary>
    private const int MaxTooltipLength = 63;
    private const int BalloonMs = 2000;

    private readonly NotifyIcon _icon;
    private readonly ContextMenuStrip _menu = new();
    private readonly Func<IEnumerable<string>> _presetNames;

    public event Action? ToggleRequested;
    public event Action? QuitRequested;
    public event Action<string>? PresetRequested;

    public TrayService(Func<IEnumerable<string>> presetNames)
    {
        _presetNames = presetNames;
        _menu.Opening += (_, _) => RebuildMenu(); // EN: dynamic, built each time it opens. ES: dinámico: se evalúa al abrir el menú.
        _icon = new NotifyIcon
        {
            Icon = IconFactory.MakeTrayIcon(),
            Text = Config.AppTitle,
            ContextMenuStrip = _menu,
            Visible = true,
        };
        _icon.MouseClick += (_, e) =>
        {
            if (e.Button == MouseButtons.Left) ToggleRequested?.Invoke();
        };
    }

    /// <summary>
    /// EN: Menu layout: Show/hide, [Presets], Start with Windows, Quit.
    /// ES: Estructura del menú: Mostrar/ocultar, [Presets], Iniciar con Windows, Salir.
    /// </summary>
    private void RebuildMenu()
    {
        _menu.Items.Clear();
        AddToggleItem();
        AddPresetsMenu();
        _menu.Items.Add(new ToolStripSeparator());
        AddAutostartItem();
        AddQuitItem();
    }

    private void AddToggleItem()
    {
        var toggle = new ToolStripMenuItem(Loc.Get("Tray_Toggle")) { Font = new Font(_menu.Font, FontStyle.Bold) };
        toggle.Click += (_, _) => ToggleRequested?.Invoke();
        _menu.Items.Add(toggle);
    }

    /// <summary>EN: Presets submenu; omitted when there are no presets. ES: Submenú de presets; se omite si no hay presets.</summary>
    private void AddPresetsMenu()
    {
        List<string> names;
        try { names = new List<string>(_presetNames()); } catch { names = new(); }
        if (names.Count == 0) return;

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

    private void AddAutostartItem()
    {
        var autostart = new ToolStripMenuItem(Loc.Get("Common_Autostart")) { Checked = Autostart.IsEnabled(), CheckOnClick = false };
        autostart.Click += (_, _) => Autostart.SetEnabled(!Autostart.IsEnabled());
        _menu.Items.Add(autostart);
    }

    private void AddQuitItem()
    {
        var quit = new ToolStripMenuItem(Loc.Get("Tray_Quit"));
        quit.Click += (_, _) => QuitRequested?.Invoke();
        _menu.Items.Add(quit);
    }

    public void SetTooltip(string text) =>
        _icon.Text = text.Length > MaxTooltipLength ? text[..MaxTooltipLength] : text;

    /// <summary>EN: Shows a balloon notification; failures are ignored. ES: Muestra una notificación de globo; los fallos se ignoran.</summary>
    public void Notify(string text)
    {
        try { _icon.ShowBalloonTip(BalloonMs, Config.AppTitle, text, ToolTipIcon.Info); } catch { }
    }

    public void Dispose()
    {
        _icon.Visible = false;
        _icon.Dispose();
        _menu.Dispose();
    }
}
