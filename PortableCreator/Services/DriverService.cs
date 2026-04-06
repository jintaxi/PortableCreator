using System;
using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Text;

namespace PortableCreator.Services;

/// <summary>
/// Service for installing and managing Windows drivers using native Windows API.
/// </summary>
public static class DriverService
{
    private const int INVALID_HANDLE_VALUE = -1;
    private const uint GENERIC_READ = 0x80000000;
    private const uint GENERIC_WRITE = 0x40000000;
    private const uint OPEN_EXISTING = 3;
    private const uint CREATE_NEW = 1;
    private const uint SERVICE_KERNEL_DRIVER = 1;
    private const uint SERVICE_FILE_SYSTEM_DRIVER = 2;
    private const uint SERVICE_AUTO_START = 2;
    private const uint SERVICE_DEMAND_START = 3;
    private const uint SERVICE_ERROR_IGNORE = 0;
    private const uint SERVICE_ERROR_NORMAL = 1;
    private const uint SC_MANAGER_ALL_ACCESS = 0xF003F;
    private const uint SERVICE_ALL_ACCESS = 0xF01FF;
    private const uint SERVICE_CONTROL_STOP = 1;
    private const uint SERVICE_STOP_PENDING = 3;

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

    [DllImport("kernel32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
    private static extern IntPtr CreateFile(
        string lpFileName,
        uint dwDesiredAccess,
        uint dwShareMode,
        IntPtr lpSecurityAttributes,
        uint dwCreationDisposition,
        uint dwFlagsAndAttributes,
        IntPtr hTemplateFile);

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
    /// Installs a kernel driver.
    /// </summary>
    /// <param name="driverName">The name of the driver service.</param>
    /// <param name="displayName">The display name of the driver.</param>
    /// <param name="driverPath">The full path to the driver .sys file.</param>
    /// <param name="autoStart">If true, the driver starts automatically; otherwise, on demand.</param>
    /// <returns>True if successful, false otherwise.</returns>
    public static bool InstallDriver(string driverName, string displayName, string driverPath, bool autoStart = false)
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

            var startType = autoStart ? SERVICE_AUTO_START : SERVICE_DEMAND_START;

            serviceHandle = CreateService(
                scmHandle,
                driverName,
                displayName,
                SERVICE_ALL_ACCESS,
                SERVICE_KERNEL_DRIVER,
                startType,
                SERVICE_ERROR_NORMAL,
                driverPath,
                null,
                IntPtr.Zero,
                null,
                null,
                null);

            if (serviceHandle == IntPtr.Zero)
            {
                var error = Marshal.GetLastWin32Error();
                if (error == 1073) // ERROR_SERVICE_EXISTS
                {
                    // Service exists, try to update it
                    return UpdateDriver(driverName, displayName, driverPath, autoStart);
                }
                throw new Win32Exception(error, $"Failed to create driver service. Error: {error}");
            }

            return true;
        }
        catch (Exception ex)
        {
            throw new InvalidOperationException($"Error installing driver: {ex.Message}", ex);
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
    /// Updates an existing driver configuration.
    /// </summary>
    private static bool UpdateDriver(string driverName, string displayName, string driverPath, bool autoStart)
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

            serviceHandle = OpenService(scmHandle, driverName, SERVICE_ALL_ACCESS);
            if (serviceHandle == IntPtr.Zero)
            {
                throw new Win32Exception(Marshal.GetLastWin32Error(), "Failed to open existing service");
            }

            var startType = autoStart ? SERVICE_AUTO_START : SERVICE_DEMAND_START;

            var result = ChangeServiceConfig(
                serviceHandle,
                SERVICE_KERNEL_DRIVER,
                startType,
                SERVICE_ERROR_NORMAL,
                driverPath,
                null,
                IntPtr.Zero,
                null,
                null,
                null,
                displayName);

            if (!result)
            {
                throw new Win32Exception(Marshal.GetLastWin32Error(), "Failed to update driver configuration");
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

    [DllImport("advapi32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
    private static extern IntPtr OpenService(IntPtr hSCManager, string lpServiceName, uint dwDesiredAccess);

    /// <summary>
    /// Starts a driver.
    /// </summary>
    /// <param name="driverName">The name of the driver service.</param>
    public static void StartDriver(string driverName)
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

            serviceHandle = OpenService(scmHandle, driverName, SERVICE_ALL_ACCESS);
            if (serviceHandle == IntPtr.Zero)
            {
                throw new Win32Exception(Marshal.GetLastWin32Error(), "Failed to open driver service");
            }

            if (!StartService(serviceHandle, 0, null))
            {
                var error = Marshal.GetLastWin32Error();
                if (error != 1056 && error != 1053) // Already started or starting
                {
                    throw new Win32Exception(error, $"Failed to start driver. Error: {error}");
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
    /// Stops a driver.
    /// </summary>
    /// <param name="driverName">The name of the driver service.</param>
    public static void StopDriver(string driverName)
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

            serviceHandle = OpenService(scmHandle, driverName, SERVICE_ALL_ACCESS);
            if (serviceHandle == IntPtr.Zero)
            {
                throw new Win32Exception(Marshal.GetLastWin32Error(), "Failed to open driver service");
            }

            var status = new SERVICE_STATUS();
            if (!ControlService(serviceHandle, SERVICE_CONTROL_STOP, ref status))
            {
                var error = Marshal.GetLastWin32Error();
                if (error != 1062) // Not running
                {
                    throw new Win32Exception(error, $"Failed to stop driver. Error: {error}");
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
    /// Removes a driver.
    /// </summary>
    /// <param name="driverName">The name of the driver service.</param>
    public static void RemoveDriver(string driverName)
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

            serviceHandle = OpenService(scmHandle, driverName, SERVICE_ALL_ACCESS);
            if (serviceHandle == IntPtr.Zero)
            {
                throw new Win32Exception(Marshal.GetLastWin32Error(), "Failed to open driver service");
            }

            // Try to stop first
            try
            {
                StopDriver(driverName);
            }
            catch
            {
                // Ignore if already stopped
            }

            if (!DeleteService(serviceHandle))
            {
                throw new Win32Exception(Marshal.GetLastWin32Error(), "Failed to delete driver service");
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
    /// Checks if a driver is installed.
    /// </summary>
    /// <param name="driverName">The name of the driver service.</param>
    /// <returns>True if the driver is installed, false otherwise.</returns>
    public static bool IsDriverInstalled(string driverName)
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

            serviceHandle = OpenService(scmHandle, driverName, SERVICE_ALL_ACCESS);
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
}
