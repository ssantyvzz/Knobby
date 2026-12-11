using System;
using System.Threading;

namespace VolumeControl.Services;

/// <summary>Instancia única: una segunda ejecución avisa a la primera para que muestre su ventana.</summary>
public sealed class SingleInstance : IDisposable
{
    private const string MutexName = "Local\\ControlVolumen.SingleInstance";
    private const string EventName = "Local\\ControlVolumen.Show";

    private Mutex? _mutex;
    private EventWaitHandle? _event;
    private RegisteredWaitHandle? _wait;

    /// <summary>True si es la primera instancia; False si ya hay otra (a la que se avisa).</summary>
    public bool Acquire()
    {
        _mutex = new Mutex(true, MutexName, out bool created);
        if (!created)
        {
            try { using var ev = EventWaitHandle.OpenExisting(EventName); ev.Set(); } catch { }
            return false;
        }
        _event = new EventWaitHandle(false, EventResetMode.AutoReset, EventName);
        return true;
    }

    /// <summary>Se invoca desde un hilo del pool: quien lo use debe pasar al hilo de la UI.</summary>
    public void Listen(Action onShowRequested)
    {
        if (_event is null) return;
        _wait = ThreadPool.RegisterWaitForSingleObject(_event, (_, _) => onShowRequested(), null, Timeout.Infinite, false);
    }

    public void Dispose()
    {
        _wait?.Unregister(null);
        _event?.Dispose();
        _mutex?.Dispose();
    }
}
