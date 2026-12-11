using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NAudio.CoreAudioApi;
using NAudio.CoreAudioApi.Interfaces;

namespace VolumeControl.Services;

/// <summary>Todas las sesiones de audio de una misma aplicación (p. ej. varias de Chrome).</summary>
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

    public int GetVolume() => (int)Math.Round(_volumes.Max(v => v.Volume) * 100);

    public void SetVolume(int percent)
    {
        float level = Math.Clamp(percent, 0, 100) / 100f;
        foreach (var v in _volumes) v.Volume = level;
    }

    public bool IsMuted() => _volumes.All(v => v.Mute);

    public void SetMuted(bool muted)
    {
        foreach (var v in _volumes) v.Mute = muted;
    }

    public float GetPeak()
    {
        float peak = 0;
        foreach (var m in _meters)
        {
            try { peak = Math.Max(peak, m.MasterPeakValue); } catch { }
        }
        return peak;
    }
}

/// <summary>Capa de acceso a la Core Audio API de Windows (NAudio). Usar solo desde el hilo de la UI.</summary>
public sealed class AudioController : IDisposable
{
    private readonly MMDeviceEnumerator _enum = new();
    private readonly NotificationClient _notifications;
    private MMDevice? _device;
    private AudioEndpointVolume? _watchedVolume;

    /// <summary>Cambió el volumen o el silencio del maestro. Se dispara desde un hilo de COM.</summary>
    public event Action? MasterChanged;

    /// <summary>Cambió la salida predeterminada o se añadió/quitó/alteró un dispositivo. Hilo de COM.</summary>
    public event Action? DevicesChanged;

    public AudioController()
    {
        _notifications = new NotificationClient(() => DevicesChanged?.Invoke());
        _enum.RegisterEndpointNotificationCallback(_notifications);
        Reconnect();
    }

    private MMDevice Device => _device ?? throw new InvalidOperationException("No hay dispositivo de salida");

    /// <summary>Id del dispositivo que se está controlando (la salida predeterminada de Windows).</summary>
    public string? DeviceId => _device?.ID;

    // ---------- Dispositivos ----------
    public List<(string Id, string Name)> ListDevices()
    {
        var result = new List<(string, string)>();
        try
        {
            foreach (var d in _enum.EnumerateAudioEndPoints(DataFlow.Render, DeviceState.Active))
            {
                using (d) result.Add((d.ID, d.FriendlyName));
            }
        }
        catch { }
        return result;
    }

    public bool SetDefaultDevice(string deviceId)
    {
        if (!PolicyConfig.SetDefaultOutput(deviceId)) return false;
        try { Reconnect(); return true; }
        catch (Exception ex) { Log.Error("No se pudo enlazar con el nuevo dispositivo", ex); return false; }
    }

    /// <summary>Se vuelve a enlazar solo si cambió la salida predeterminada.</summary>
    public void Reconnect()
    {
        MMDevice? fresh = null;
        try { fresh = _enum.GetDefaultAudioEndpoint(DataFlow.Render, Role.Multimedia); }
        catch { /* sin dispositivos de salida */ }

        if (fresh is null)
        {
            Unwatch();
            _device?.Dispose();
            _device = null;
            return;
        }
        if (_device is not null && _device.ID == fresh.ID)
        {
            fresh.Dispose();
            return;
        }
        Unwatch();
        _device?.Dispose();
        _device = fresh;
        Watch();
    }

    // ---------- Eventos de Windows (sustituyen al sondeo) ----------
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
        public void OnPropertyValueChanged(string pwstrDeviceId, PropertyKey key) { } // muy frecuente: se ignora
    }

    // ---------- Volumen maestro ----------
    public int GetVolume() => (int)Math.Round(Device.AudioEndpointVolume.MasterVolumeLevelScalar * 100);

    public void SetVolume(int percent) =>
        Device.AudioEndpointVolume.MasterVolumeLevelScalar = Math.Clamp(percent, 0, 100) / 100f;

    public bool IsMuted() => Device.AudioEndpointVolume.Mute;

    public void SetMuted(bool muted) => Device.AudioEndpointVolume.Mute = muted;

    public float GetMasterPeak()
    {
        try { return _device?.AudioMeterInformation.MasterPeakValue ?? 0f; }
        catch { return 0f; }
    }

    // ---------- Mezclador por aplicación ----------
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
                var s = sessions[i];
                if (s.State == AudioSessionState.AudioSessionStateExpired) continue;
                var (name, exe) = SessionInfo(s);
                if (!groups.TryGetValue(name, out var group))
                    groups[name] = group = new AppGroup(name, exe);
                group.Exe ??= exe;
                AudioMeterInformation? meter = null;
                try { meter = s.AudioMeterInformation; } catch { }
                group.Add(s.SimpleAudioVolume, meter);
            }
            catch { /* sesión que desapareció mientras la leíamos */ }
        }

        return groups.Values
            .OrderBy(g => g.Name != Config.SystemSoundsName)
            .ThenBy(g => g.Name, StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    private static (string Name, string? Exe) SessionInfo(AudioSessionControl s)
    {
        uint pid = s.GetProcessID;
        if (s.IsSystemSoundsSession || pid == 0) return (Config.SystemSoundsName, null);

        var exe = Native.GetProcessExe(pid);
        string name = exe is not null ? Path.GetFileNameWithoutExtension(exe) : s.DisplayName;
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
