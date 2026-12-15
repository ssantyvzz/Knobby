using System;
using System.Threading;

namespace Knobby.Services;

/// <summary>
/// EN: Single-instance guard: a second launch signals the first one to show its window.
/// ES: Instancia única: una segunda ejecución avisa a la primera para que muestre su ventana.
/// </summary>
public sealed class SingleInstance : IDisposable
{
    private const string MutexName = "Local\\Knobby.SingleInstance";
    private const string EventName = "Local\\Knobby.Show";

    private Mutex? _mutex;
    private EventWaitHandle? _event;
    private RegisteredWaitHandle? _wait;

    /// <summary>
    /// EN: True if this is the first instance; false if another one exists (it is signaled to show itself).
    /// ES: True si es la primera instancia; false si ya hay otra (a la que se avisa).
    /// </summary>
    public bool Acquire()
    {
        _mutex = new Mutex(true, MutexName, out bool created);
        if (!created)
        {
            try { using var existing = EventWaitHandle.OpenExisting(EventName); existing.Set(); } catch { }
            return false;
        }
        _event = new EventWaitHandle(false, EventResetMode.AutoReset, EventName);
        return true;
    }

    /// <summary>
    /// EN: Invokes the callback on a thread-pool thread whenever another launch asks to show the window;
    /// the caller must marshal to the UI thread.
    /// ES: Invoca el callback desde un hilo del pool cuando otra ejecución pide mostrar la ventana;
    /// quien lo use debe pasar al hilo de la UI.
    /// </summary>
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
