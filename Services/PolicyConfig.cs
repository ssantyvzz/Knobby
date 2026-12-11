using System;
using System.Runtime.InteropServices;

namespace VolumeControl.Services;

/// <summary>
/// Cambiar el dispositivo de salida predeterminado de Windows.
/// Windows no ofrece API pública: se usa la interfaz COM no documentada IPolicyConfig
/// (la misma del panel de sonido y de utilidades como SoundSwitch). No requiere administrador.
/// </summary>
internal static class PolicyConfig
{
    [ComImport, Guid("870af99c-171d-4f9e-af0d-e63df40c2bc9")]
    private class PolicyConfigClient { }

    // Solo importa el ORDEN de la tabla virtual: los métodos que no se usan van como relleno.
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

    // eConsole, eMultimedia, eCommunications: como hace el panel de Windows
    private static readonly uint[] Roles = { 0, 1, 2 };

    public static bool SetDefaultOutput(string deviceId)
    {
        object? obj = null;
        try
        {
            obj = new PolicyConfigClient();
            var policy = (IPolicyConfig)obj;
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
            if (obj is not null && Marshal.IsComObject(obj)) Marshal.ReleaseComObject(obj);
        }
    }
}
