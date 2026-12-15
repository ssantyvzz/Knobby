using System;
using System.Runtime.InteropServices;

namespace Knobby.Services;

/// <summary>
/// EN: Changes the Windows default output device. Windows has no public API for this, so it uses the
/// undocumented IPolicyConfig COM interface (the one behind the sound panel and tools like SoundSwitch).
/// No administrator rights required.
/// ES: Cambia el dispositivo de salida predeterminado de Windows. No hay API pública: se usa la interfaz COM
/// no documentada IPolicyConfig (la del panel de sonido y de utilidades como SoundSwitch).
/// No requiere administrador.
/// </summary>
internal static class PolicyConfig
{
    [ComImport, Guid("870af99c-171d-4f9e-af0d-e63df40c2bc9")]
    private class PolicyConfigClient { }

    // EN: Only the vtable ORDER matters; unused methods are placeholders.
    // ES: Solo importa el ORDEN de la tabla virtual; los métodos sin uso son relleno.
    [ComImport, Guid("f8679f50-850a-41cf-9c72-430f290290c8"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IPolicyConfig
    {
        [PreserveSig] int GetMixFormat();
        [PreserveSig] int GetDeviceFormat();
        [PreserveSig] int ResetDeviceFormat();
        [PreserveSig] int SetDeviceFormat();
        [PreserveSig] int GetProcessingPeriod();
        [PreserveSig] int SetProcessingPeriod();
        [PreserveSig] int GetShareMode();
        [PreserveSig] int SetShareMode();
        [PreserveSig] int GetPropertyValue();
        [PreserveSig] int SetPropertyValue();
        [PreserveSig] int SetDefaultEndpoint([MarshalAs(UnmanagedType.LPWStr)] string deviceId, uint role);
        [PreserveSig] int SetEndpointVisibility([MarshalAs(UnmanagedType.LPWStr)] string deviceId, int isVisible);
    }

    /// <summary>
    /// EN: eConsole, eMultimedia, eCommunications: all three roles, like the Windows sound panel does.
    /// ES: eConsole, eMultimedia, eCommunications: los tres roles, como hace el panel de Windows.
    /// </summary>
    private static readonly uint[] Roles = { 0, 1, 2 };

    /// <summary>
    /// EN: Makes the given device the default output for every role. Returns false (and logs) on failure.
    /// ES: Hace del dispositivo indicado la salida predeterminada en todos los roles. Devuelve false (y registra) si falla.
    /// </summary>
    public static bool SetDefaultOutput(string deviceId)
    {
        object? client = null;
        try
        {
            client = new PolicyConfigClient();
            var policy = (IPolicyConfig)client;
            foreach (var role in Roles)
            {
                int hr = policy.SetDefaultEndpoint(deviceId, role);
                if (hr < 0) Marshal.ThrowExceptionForHR(hr);
            }
            return true;
        }
        catch (Exception ex)
        {
            Log.Error("No se pudo cambiar el dispositivo de salida predeterminado", ex);
            return false;
        }
        finally
        {
            if (client is not null && Marshal.IsComObject(client)) Marshal.ReleaseComObject(client);
        }
    }
}
