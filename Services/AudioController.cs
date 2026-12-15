using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NAudio.CoreAudioApi;
using NAudio.CoreAudioApi.Interfaces;

namespace Knobby.Services;

/// <summary>
/// EN: All audio sessions of one application (e.g. several Chrome processes), controlled as a single unit.
/// ES: Todas las sesiones de audio de una misma aplicación (p. ej. varias de Chrome), controladas como una sola.
/// </summary>
public sealed class AppGroup
{
    private readonly List<SimpleAudioVolume> _volumes = new();
    private readonly List<AudioMeterInformation> _meters = new();

    public AppGroup(string name, string? exe) { Name = name; Exe = exe; }

    public string Name { get; }
    public string? Exe { get; set; }

    public void Add(SimpleAudioVolume volume, AudioMeterInformation? meter)
    {
        _volumes.Add(volume);
        if (meter is not null) _meters.Add(meter);
    }

    /// <summary>EN: Highest volume among the sessions, in %. ES: Volumen más alto entre las sesiones, en %.</summary>
    public int GetVolume() => (int)Math.Round(_volumes.Max(v => v.Volume) * 100);

    public void SetVolume(int percent)
    {
        float level = Math.Clamp(percent, 0, 100) / 100f;
        foreach (var volume in _volumes) volume.Volume = level;
    }

    /// <summary>EN: Muted only if every session is muted. ES: Silenciada solo si todas las sesiones lo están.</summary>
    public bool IsMuted() => _volumes.All(v => v.Mute);

    public void SetMuted(bool muted)
    {
        foreach (var volume in _volumes) volume.Mute = muted;
    }

    /// <summary>EN: Highest current peak (0–1) among the sessions. ES: Pico actual más alto (0–1) entre las sesiones.</summary>
    public float GetPeak()
    {
        float peak = 0;
        foreach (var meter in _meters)
        {
            try { peak = Math.Max(peak, meter.MasterPeakValue); } catch { }
        }
        return peak;
    }
}

/// <summary>
/// EN: Access layer over the Windows Core Audio API (NAudio). Use only from the UI thread.
/// ES: Capa de acceso a la Core Audio API de Windows (NAudio). Usar solo desde el hilo de la UI.
/// </summary>
public sealed class AudioController : IDisposable
{
    private readonly MMDeviceEnumerator _enum = new();
    private readonly NotificationClient _notifications;
    private MMDevice? _device;
    private AudioEndpointVolume? _watchedVolume;

    /// <summary>EN: Master volume or mute changed. Raised from a COM thread. ES: Cambió el volumen o el silencio del maestro. Se dispara desde un hilo de COM.</summary>
    public event Action? MasterChanged;

    /// <summary>EN: Default output changed, or a device was added/removed/altered. COM thread. ES: Cambió la salida predeterminada o se añadió/quitó/alteró un dispositivo. Hilo de COM.</summary>
    public event Action? DevicesChanged;

    public AudioController()
    {
        _notifications = new NotificationClient(() => DevicesChanged?.Invoke());
        _enum.RegisterEndpointNotificationCallback(_notifications);
        Reconnect();
    }

    private MMDevice Device => _device ?? throw new InvalidOperationException("No hay dispositivo de salida");

    /// <summary>EN: Id of the controlled device (the Windows default output). ES: Id del dispositivo que se está controlando (la salida predeterminada de Windows).</summary>
    public string? DeviceId => _device?.ID;

    // ---------- Devices / Dispositivos ----------
    /// <summary>EN: Active output devices as (id, friendly name). ES: Dispositivos de salida activos como (id, nombre).</summary>
    public List<(string Id, string Name)> ListDevices()
    {
        var result = new List<(string, string)>();
        try
        {
            foreach (var device in _enum.EnumerateAudioEndPoints(DataFlow.Render, DeviceState.Active))
            {
                using (device) result.Add((device.ID, device.FriendlyName));
            }
        }
        catch { }
        return result;
    }

    /// <summary>EN: Makes a device the Windows default output and rebinds to it. ES: Hace de un dispositivo la salida predeterminada de Windows y se enlaza a él.</summary>
    public bool SetDefaultDevice(string deviceId)
    {
        if (!PolicyConfig.SetDefaultOutput(deviceId)) return false;
        try { Reconnect(); return true; }
        catch (Exception ex) { Log.Error("No se pudo enlazar con el nuevo dispositivo", ex); return false; }
    }

    /// <summary>
    /// EN: Rebinds only if the default output changed (or disappeared), moving the volume subscription along.
    /// ES: Se vuelve a enlazar solo si cambió (o desapareció) la salida predeterminada, moviendo la suscripción de volumen.
    /// </summary>
    public void Reconnect()
    {
        MMDevice? fresh = null;
        try { fresh = _enum.GetDefaultAudioEndpoint(DataFlow.Render, Role.Multimedia); }
        catch { /* EN: no output devices. ES: sin dispositivos de salida. */ }

        if (fresh is not null && _device is not null && _device.ID == fresh.ID)
        {
            fresh.Dispose(); // EN: same device, keep the current binding. ES: mismo dispositivo, se conserva el enlace.
            return;
        }

        Unwatch();
        _device?.Dispose();
        _device = fresh;
        if (fresh is not null) Watch();
    }

    // ---------- Windows events (replace polling) / Eventos de Windows (sustituyen al sondeo) ----------
    private void Watch()
    {
        try
        {
            _watchedVolume = _device!.AudioEndpointVolume;
            _watchedVolume.OnVolumeNotification += OnVolumeNotification;
        }
        catch (Exception ex) { Log.Error("No se pudo suscribir a los cambios de volumen", ex); }
    }

    private void Unwatch()
    {
        try
        {
            if (_watchedVolume is not null)
                _watchedVolume.OnVolumeNotification -= OnVolumeNotification;
        }
        catch { }
        _watchedVolume = null;
    }

    private void OnVolumeNotification(AudioVolumeNotificationData data) => MasterChanged?.Invoke();

    /// <summary>EN: Forwards device notifications that matter. ES: Reenvía las notificaciones de dispositivo que importan.</summary>
    private sealed class NotificationClient : IMMNotificationClient
    {
        private readonly Action _onChange;
        public NotificationClient(Action onChange) => _onChange = onChange;

        public void OnDefaultDeviceChanged(DataFlow flow, Role role, string defaultDeviceId)
        {
            if (flow == DataFlow.Render && role == Role.Multimedia) _onChange();
        }
        public void OnDeviceAdded(string pwstrDeviceId) => _onChange();
        public void OnDeviceRemoved(string deviceId) => _onChange();
        public void OnDeviceStateChanged(string deviceId, DeviceState newState) => _onChange();
        public void OnPropertyValueChanged(string pwstrDeviceId, PropertyKey key) { } // EN: very frequent, ignored. ES: muy frecuente: se ignora.
    }

    // ---------- Master volume / Volumen maestro ----------
    public int GetVolume() => (int)Math.Round(Device.AudioEndpointVolume.MasterVolumeLevelScalar * 100);

    public void SetVolume(int percent) =>
        Device.AudioEndpointVolume.MasterVolumeLevelScalar = Math.Clamp(percent, 0, 100) / 100f;

    public bool IsMuted() => Device.AudioEndpointVolume.Mute;

    public void SetMuted(bool muted) => Device.AudioEndpointVolume.Mute = muted;

    /// <summary>EN: Current master peak (0–1); 0 if unavailable. ES: Pico maestro actual (0–1); 0 si no está disponible.</summary>
    public float GetMasterPeak()
    {
        try { return _device?.AudioMeterInformation.MasterPeakValue ?? 0f; }
        catch { return 0f; }
    }

    // ---------- Per-app mixer / Mezclador por aplicación ----------
    /// <summary>
    /// EN: Sessions grouped by application: "System sounds" first, then alphabetical.
    /// ES: Sesiones agrupadas por aplicación: "Sonidos del sistema" primero y luego orden alfabético.
    /// </summary>
    public List<AppGroup> GetAppGroups()
    {
        var groups = new Dictionary<string, AppGroup>();
        var manager = Device.AudioSessionManager;
        manager.RefreshSessions();
        var sessions = manager.Sessions;

        for (int i = 0; i < sessions.Count; i++)
        {
            try
            {
                var session = sessions[i];
                if (session.State == AudioSessionState.AudioSessionStateExpired) continue;

                var (name, exe) = SessionInfo(session);
                if (!groups.TryGetValue(name, out var group))
                    groups[name] = group = new AppGroup(name, exe);
                group.Exe ??= exe;

                AudioMeterInformation? meter = null;
                try { meter = session.AudioMeterInformation; } catch { }
                group.Add(session.SimpleAudioVolume, meter);
            }
            catch { /* EN: the session vanished while reading it. ES: sesión que desapareció mientras la leíamos. */ }
        }

        return groups.Values
            .OrderBy(g => g.Name != Config.SystemSoundsName)
            .ThenBy(g => g.Name, StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    /// <summary>
    /// EN: Display name (capitalized process name) and .exe path of a session; system sounds have no .exe.
    /// ES: Nombre visible (proceso con inicial mayúscula) y ruta del .exe de una sesión; los sonidos del sistema no tienen .exe.
    /// </summary>
    private static (string Name, string? Exe) SessionInfo(AudioSessionControl session)
    {
        uint pid = session.GetProcessID;
        if (session.IsSystemSoundsSession || pid == 0) return (Config.SystemSoundsName, null);

        var exe = Native.GetProcessExe(pid);
        string name = exe is not null ? Path.GetFileNameWithoutExtension(exe) : session.DisplayName;
        if (string.IsNullOrWhiteSpace(name)) name = $"PID {pid}";
        return (char.ToUpperInvariant(name[0]) + name[1..], exe);
    }

    public void Dispose()
    {
        try { _enum.UnregisterEndpointNotificationCallback(_notifications); } catch { }
        Unwatch();
        _device?.Dispose();
        _enum.Dispose();
    }
}
