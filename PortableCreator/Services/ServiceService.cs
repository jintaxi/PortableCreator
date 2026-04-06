using System;
using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Text;

namespace PortableCreator.Services;

/// <summary>
/// Service for installing and managing Windows services using native Windows API.
/// </summary>
public static class ServiceService
{
    private const uint SERVICE_WIN32_OWN_PROCESS = 0x00000010;
    private const uint SERVICE_WIN32_SHARE_PROCESS = 0x00000020;
    private const uint SERVICE_AUTO_START = 2;
    private const uint SERVICE_DEMAND_START = 3;
    private const uint SERVICE_DISABLED = 4;
    private const uint SERVICE_ERROR_IGNORE = 0;
    private const uint SERVICE_ERROR_NORMAL = 1;
    private const uint SC_MANAGER_ALL_ACCESS = 0xF003F;
    private const uint SERVICE_ALL_ACCESS = 0xF01FF;
    private const uint SERVICE_CONTROL_STOP = 1;
    private const uint SERVICE_CONTROL_PAUSE = 2;
    private const uint SERVICE_CONTROL_CONTINUE = 3;
    private const uint SERVICE_CONTROL_INTERROGATE = 4;

    [DllImport("advapi32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
    private static extern IntPtr OpenSCManager(string? lpMachineName, string? lpDatabaseName, uint dwDesiredAccess);

    [DllImport("advapi32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
    private static extern IntPtr CreateService(
        IntPtr hSCManager,
        string lpServiceName,
        string lpDisplayName,
        uint dwDesiredAccess,
        uint dwServiceType,
        uint dwStartType,
        uint dwErrorControl,
        string? lpBinaryPathName,
        string? lpLoadOrderGroup,
        IntPtr lpdwTagId,
        string? lpDependencies,
        string? lpServiceStartName,
        string? lpPassword);

    [DllImport("advapi32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
    private static extern bool ChangeServiceConfig(
        IntPtr hService,
        uint dwServiceType,
        uint dwStartType,
        uint dwErrorControl,
        string? lpBinaryPathName,
        string? lpLoadOrderGroup,
        IntPtr lpdwTagId,
        string? lpDependencies,
        string? lpServiceStartName,
        string? lpPassword,
        string? lpDisplayName);

    [DllImport("advapi32.dll", SetLastError = true)]
    private static extern bool CloseServiceHandle(IntPtr hSCObject);

    [DllImport("advapi32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
    private static extern bool StartService(IntPtr hService, uint dwNumServiceArgs, string[]? lpServiceArgVectors);

    [DllImport("advapi32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
    private static extern bool ControlService(IntPtr hService, uint dwControl, ref SERVICE_STATUS lpServiceStatus);

    [DllImport("advapi32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
    private static extern bool DeleteService(IntPtr hService);

    [DllImport("advapi32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
    private static extern IntPtr OpenService(IntPtr hSCManager, string lpServiceName, uint dwDesiredAccess);

    [StructLayout(LayoutKind.Sequential)]
    private struct SERVICE_STATUS
    {
        public uint dwServiceType;
        public uint dwCurrentState;
        public uint dwControlsAccepted;
        public uint dwWin32ExitCode;
        public uint dwServiceSpecificExitCode;
        public uint dwCheckPoint;
        public uint dwWaitHint;
    }

    /// <summary>
    /// Installs a Windows service.
    /// </summary>
    /// <param name="serviceName">The name of the service.</param>
    /// <param name="displayName">The display name of the service.</param>
    /// <param name="binaryPath">The full path to the service executable.</param>
    /// <param name="startType">The start type of the service (Auto, Manual, Disabled).</param>
    /// <param name="accountName">The account name to run the service under (null for LocalSystem).</param>
    /// <param name="password">The password for the account (null if not needed).</param>
    /// <returns>True if successful, false otherwise.</returns>
    public static bool InstallService(
        string serviceName, 
        string displayName, 
        string binaryPath, 
        ServiceStartType startType = ServiceStartType.Manual,
        string? accountName = null,
        string? password = null)
    {
        IntPtr scmHandle = IntPtr.Zero;
        IntPtr serviceHandle = IntPtr.Zero;

        try
        {
            scmHandle = OpenSCManager(null, "ServicesActive", SC_MANAGER_ALL_ACCESS);
            if (scmHandle == IntPtr.Zero)
            {
                throw new Win32Exception(Marshal.GetLastWin32Error(), "Failed to open Service Control Manager");
            }

            var startTypeValue = startType switch
            {
                ServiceStartType.Automatic => SERVICE_AUTO_START,
                ServiceStartType.Manual => SERVICE_DEMAND_START,
                ServiceStartType.Disabled => SERVICE_DISABLED,
                _ => SERVICE_DEMAND_START
            };

            serviceHandle = CreateService(
                scmHandle,
                serviceName,
                displayName,
                SERVICE_ALL_ACCESS,
                SERVICE_WIN32_OWN_PROCESS,
                startTypeValue,
                SERVICE_ERROR_NORMAL,
                binaryPath,
                null,
                IntPtr.Zero,
                null,
                accountName,
                password);

            if (serviceHandle == IntPtr.Zero)
            {
                var error = Marshal.GetLastWin32Error();
                if (error == 1073) // ERROR_SERVICE_EXISTS
                {
                    // Service exists, try to update it
                    return UpdateService(serviceName, displayName, binaryPath, startType, accountName, password);
                }
                throw new Win32Exception(error, $"Failed to create service. Error: {error}");
            }

            return true;
        }
        catch (Exception ex)
        {
            throw new InvalidOperationException($"Error installing service: {ex.Message}", ex);
        }
        finally
        {
            if (serviceHandle != IntPtr.Zero)
                CloseServiceHandle(serviceHandle);
            if (scmHandle != IntPtr.Zero)
                CloseServiceHandle(scmHandle);
        }
    }

    /// <summary>
    /// Updates an existing service configuration.
    /// </summary>
    private static bool UpdateService(
        string serviceName,
        string displayName,
        string binaryPath,
        ServiceStartType startType,
        string? accountName = null,
        string? password = null)
    {
        IntPtr scmHandle = IntPtr.Zero;
        IntPtr serviceHandle = IntPtr.Zero;

        try
        {
            scmHandle = OpenSCManager(null, "ServicesActive", SC_MANAGER_ALL_ACCESS);
            if (scmHandle == IntPtr.Zero)
            {
                throw new Win32Exception(Marshal.GetLastWin32Error(), "Failed to open Service Control Manager");
            }

            serviceHandle = OpenService(scmHandle, serviceName, SERVICE_ALL_ACCESS);
            if (serviceHandle == IntPtr.Zero)
            {
                throw new Win32Exception(Marshal.GetLastWin32Error(), "Failed to open existing service");
            }

            var startTypeValue = startType switch
            {
                ServiceStartType.Automatic => SERVICE_AUTO_START,
                ServiceStartType.Manual => SERVICE_DEMAND_START,
                ServiceStartType.Disabled => SERVICE_DISABLED,
                _ => SERVICE_DEMAND_START
            };

            var result = ChangeServiceConfig(
                serviceHandle,
                SERVICE_WIN32_OWN_PROCESS,
                startTypeValue,
                SERVICE_ERROR_NORMAL,
                binaryPath,
                null,
                IntPtr.Zero,
                null,
                accountName,
                password,
                displayName);

            if (!result)
            {
                throw new Win32Exception(Marshal.GetLastWin32Error(), "Failed to update service configuration");
            }

            return true;
        }
        finally
        {
            if (serviceHandle != IntPtr.Zero)
                CloseServiceHandle(serviceHandle);
            if (scmHandle != IntPtr.Zero)
                CloseServiceHandle(scmHandle);
        }
    }

    /// <summary>
    /// Starts a service.
    /// </summary>
    /// <param name="serviceName">The name of the service.</param>
    public static void StartServiceNative(string serviceName)
    {
        IntPtr scmHandle = IntPtr.Zero;
        IntPtr serviceHandle = IntPtr.Zero;

        try
        {
            scmHandle = OpenSCManager(null, "ServicesActive", SC_MANAGER_ALL_ACCESS);
            if (scmHandle == IntPtr.Zero)
            {
                throw new Win32Exception(Marshal.GetLastWin32Error(), "Failed to open Service Control Manager");
            }

            serviceHandle = OpenService(scmHandle, serviceName, SERVICE_ALL_ACCESS);
            if (serviceHandle == IntPtr.Zero)
            {
                throw new Win32Exception(Marshal.GetLastWin32Error(), "Failed to open service");
            }

            if (!StartService(serviceHandle, 0, null))
            {
                var error = Marshal.GetLastWin32Error();
                if (error != 1056 && error != 1053) // Already started or starting
                {
                    throw new Win32Exception(error, $"Failed to start service. Error: {error}");
                }
            }
        }
        finally
        {
            if (serviceHandle != IntPtr.Zero)
                CloseServiceHandle(serviceHandle);
            if (scmHandle != IntPtr.Zero)
                CloseServiceHandle(scmHandle);
        }
    }

    /// <summary>
    /// Stops a service.
    /// </summary>
    /// <param name="serviceName">The name of the service.</param>
    public static void StopService(string serviceName)
    {
        IntPtr scmHandle = IntPtr.Zero;
        IntPtr serviceHandle = IntPtr.Zero;

        try
        {
            scmHandle = OpenSCManager(null, "ServicesActive", SC_MANAGER_ALL_ACCESS);
            if (scmHandle == IntPtr.Zero)
            {
                throw new Win32Exception(Marshal.GetLastWin32Error(), "Failed to open Service Control Manager");
            }

            serviceHandle = OpenService(scmHandle, serviceName, SERVICE_ALL_ACCESS);
            if (serviceHandle == IntPtr.Zero)
            {
                throw new Win32Exception(Marshal.GetLastWin32Error(), "Failed to open service");
            }

            var status = new SERVICE_STATUS();
            if (!ControlService(serviceHandle, SERVICE_CONTROL_STOP, ref status))
            {
                var error = Marshal.GetLastWin32Error();
                if (error != 1062) // Not running
                {
                    throw new Win32Exception(error, $"Failed to stop service. Error: {error}");
                }
            }
        }
        finally
        {
            if (serviceHandle != IntPtr.Zero)
                CloseServiceHandle(serviceHandle);
            if (scmHandle != IntPtr.Zero)
                CloseServiceHandle(scmHandle);
        }
    }

    /// <summary>
    /// Removes a service.
    /// </summary>
    /// <param name="serviceName">The name of the service.</param>
    public static void RemoveService(string serviceName)
    {
        IntPtr scmHandle = IntPtr.Zero;
        IntPtr serviceHandle = IntPtr.Zero;

        try
        {
            scmHandle = OpenSCManager(null, "ServicesActive", SC_MANAGER_ALL_ACCESS);
            if (scmHandle == IntPtr.Zero)
            {
                throw new Win32Exception(Marshal.GetLastWin32Error(), "Failed to open Service Control Manager");
            }

            serviceHandle = OpenService(scmHandle, serviceName, SERVICE_ALL_ACCESS);
            if (serviceHandle == IntPtr.Zero)
            {
                throw new Win32Exception(Marshal.GetLastWin32Error(), "Failed to open service");
            }

            // Try to stop first
            try
            {
                StopService(serviceName);
            }
            catch
            {
                // Ignore if already stopped
            }

            if (!DeleteService(serviceHandle))
            {
                throw new Win32Exception(Marshal.GetLastWin32Error(), "Failed to delete service");
            }
        }
        finally
        {
            if (serviceHandle != IntPtr.Zero)
                CloseServiceHandle(serviceHandle);
            if (scmHandle != IntPtr.Zero)
                CloseServiceHandle(scmHandle);
        }
    }

    /// <summary>
    /// Checks if a service is installed.
    /// </summary>
    /// <param name="serviceName">The name of the service.</param>
    /// <returns>True if the service is installed, false otherwise.</returns>
    public static bool IsServiceInstalled(string serviceName)
    {
        IntPtr scmHandle = IntPtr.Zero;
        IntPtr serviceHandle = IntPtr.Zero;

        try
        {
            scmHandle = OpenSCManager(null, "ServicesActive", SC_MANAGER_ALL_ACCESS);
            if (scmHandle == IntPtr.Zero)
            {
                return false;
            }

            serviceHandle = OpenService(scmHandle, serviceName, SERVICE_ALL_ACCESS);
            return serviceHandle != IntPtr.Zero;
        }
        finally
        {
            if (serviceHandle != IntPtr.Zero)
                CloseServiceHandle(serviceHandle);
            if (scmHandle != IntPtr.Zero)
                CloseServiceHandle(scmHandle);
        }
    }

    /// <summary>
    /// Gets the current status of a service.
    /// </summary>
    /// <param name="serviceName">The name of the service.</param>
    /// <returns>The service status, or null if the service is not found.</returns>
    public static ServiceStatus? GetServiceStatus(string serviceName)
    {
        IntPtr scmHandle = IntPtr.Zero;
        IntPtr serviceHandle = IntPtr.Zero;

        try
        {
            scmHandle = OpenSCManager(null, "ServicesActive", SC_MANAGER_ALL_ACCESS);
            if (scmHandle == IntPtr.Zero)
            {
                return null;
            }

            serviceHandle = OpenService(scmHandle, serviceName, SERVICE_ALL_ACCESS);
            if (serviceHandle == IntPtr.Zero)
            {
                return null;
            }

            var status = new SERVICE_STATUS();
            if (!ControlService(serviceHandle, SERVICE_CONTROL_INTERROGATE, ref status))
            {
                return null;
            }

            return new ServiceStatus
            {
                State = (ServiceState)status.dwCurrentState,
                ControlsAccepted = (ServiceControlsAccepted)status.dwControlsAccepted,
                Win32ExitCode = status.dwWin32ExitCode
            };
        }
        finally
        {
            if (serviceHandle != IntPtr.Zero)
                CloseServiceHandle(serviceHandle);
            if (scmHandle != IntPtr.Zero)
                CloseServiceHandle(scmHandle);
        }
    }
}

/// <summary>
/// Enum representing service start types.
/// </summary>
public enum ServiceStartType
{
    Automatic = 2,
    Manual = 3,
    Disabled = 4
}

/// <summary>
/// Enum representing service states.
/// </summary>
public enum ServiceState : uint
{
    Stopped = 1,
    StartPending = 2,
    StopPending = 3,
    Running = 4,
    ContinuePending = 5,
    PausePending = 6,
    Paused = 7
}

/// <summary>
/// Enum representing service controls accepted.
/// </summary>
[Flags]
public enum ServiceControlsAccepted : uint
{
    None = 0,
    Stop = 1,
    PauseContinue = 2,
    Shutdown = 4
}

/// <summary>
/// Class representing service status information.
/// </summary>
public class ServiceStatus
{
    public ServiceState State { get; set; }
    public ServiceControlsAccepted ControlsAccepted { get; set; }
    public uint Win32ExitCode { get; set; }
}
