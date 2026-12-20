using System.ComponentModel;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;

namespace SoundFork.Devices;

/// <summary>
/// Installs and uninstalls root-enumerated virtual audio drivers (SoundFork Speaker or Virtual-Audio-Driver)
/// using Windows SetupAPI/Newdev and pnputil with explicit UAC elevation.
/// </summary>
public sealed class DriverInstaller
{
    private const uint DicdGenerateId = 0x00000001;
    private const uint SpdrpHardwareId = 0x00000001;
    private const uint DifRegisterDevice = 0x00000019;
    private const uint InstallFlagForce = 0x00000001;

    public static async Task<bool> InstallDriverAsync(
        string infPath,
        string hardwareId,
        CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(infPath);
        ArgumentException.ThrowIfNullOrWhiteSpace(hardwareId);
        if (!File.Exists(infPath))
        {
            throw new FileNotFoundException("Driver INF file not found.", infPath);
        }

        string setupExe = Path.Combine(AppContext.BaseDirectory, "SoundFork.DriverSetup.exe");
        if (File.Exists(setupExe))
        {
            return await RunElevatedProcessAsync(
                setupExe,
                $"install \"{infPath}\" \"{hardwareId}\"",
                cancellationToken).ConfigureAwait(false);
        }

        return await RunElevatedProcessAsync(
            "pnputil.exe",
            $"/add-driver \"{infPath}\" /install",
            cancellationToken).ConfigureAwait(false);
    }

    public static async Task<bool> UninstallDriverAsync(
        string hardwareId,
        string infFileName,
        CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(hardwareId);
        ArgumentException.ThrowIfNullOrWhiteSpace(infFileName);

        string setupExe = Path.Combine(AppContext.BaseDirectory, "SoundFork.DriverSetup.exe");
        if (File.Exists(setupExe))
        {
            return await RunElevatedProcessAsync(
                setupExe,
                $"uninstall \"{hardwareId}\" \"{infFileName}\"",
                cancellationToken).ConfigureAwait(false);
        }

        return await RunElevatedProcessAsync(
            "pnputil.exe",
            $"/delete-driver \"{infFileName}\" /uninstall /force",
            cancellationToken).ConfigureAwait(false);
    }

    public static void InstallRootEnumeratedDriver(string infPath, string hardwareId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(infPath);
        ArgumentException.ThrowIfNullOrWhiteSpace(hardwareId);

        string fullInfPath = Path.GetFullPath(infPath);
        if (!File.Exists(fullInfPath))
        {
            throw new FileNotFoundException("Driver INF file not found.", fullInfPath);
        }

        char[] classNameBuffer = new char[32];
        if (!SetupDiGetINFClassW(fullInfPath, out Guid classGuid, classNameBuffer, (uint)classNameBuffer.Length, out _))
        {
            throw new Win32Exception(Marshal.GetLastWin32Error(), "SetupDiGetINFClassW failed.");
        }

        int nullIdx = Array.IndexOf(classNameBuffer, '\0');
        string className = nullIdx >= 0 ? new string(classNameBuffer, 0, nullIdx) : new string(classNameBuffer);

        nint devInfoSet = SetupDiCreateDeviceInfoList(ref classGuid, nint.Zero);
        if (devInfoSet == -1)
        {
            throw new Win32Exception(Marshal.GetLastWin32Error(), "SetupDiCreateDeviceInfoList failed.");
        }

        try
        {
            SpDevInfoData devInfoData = new() { cbSize = (uint)Marshal.SizeOf<SpDevInfoData>() };
            if (!SetupDiCreateDeviceInfoW(
                devInfoSet,
                className,
                ref classGuid,
                null,
                nint.Zero,
                DicdGenerateId,
                ref devInfoData))
            {
                throw new Win32Exception(Marshal.GetLastWin32Error(), "SetupDiCreateDeviceInfoW failed.");
            }

            byte[] hwIdBytes = Encoding.Unicode.GetBytes(hardwareId + "\0\0");
            if (!SetupDiSetDeviceRegistryPropertyW(
                devInfoSet,
                ref devInfoData,
                SpdrpHardwareId,
                hwIdBytes,
                (uint)hwIdBytes.Length))
            {
                throw new Win32Exception(Marshal.GetLastWin32Error(), "SetupDiSetDeviceRegistryPropertyW failed.");
            }

            if (!SetupDiCallClassInstaller(DifRegisterDevice, devInfoSet, ref devInfoData))
            {
                throw new Win32Exception(Marshal.GetLastWin32Error(), "SetupDiCallClassInstaller(DIF_REGISTERDEVICE) failed.");
            }

            if (!UpdateDriverForPlugAndPlayDevicesW(nint.Zero, hardwareId, fullInfPath, InstallFlagForce, out _))
            {
                throw new Win32Exception(Marshal.GetLastWin32Error(), "UpdateDriverForPlugAndPlayDevicesW failed.");
            }
        }
        finally
        {
            _ = SetupDiDestroyDeviceInfoList(devInfoSet);
        }
    }

    public static void UninstallRootEnumeratedDriver(string hardwareId, string infFileName)
    {
        RunPnpUtil($"/remove-device /deviceid \"{hardwareId}\" /subtree /force");
        RunPnpUtil($"/delete-driver \"{infFileName}\" /uninstall /force");
    }

    private static void RunPnpUtil(string arguments)
    {
        using Process? proc = Process.Start(new ProcessStartInfo
        {
            FileName = "pnputil.exe",
            Arguments = arguments,
            UseShellExecute = false,
            CreateNoWindow = true
        });
        proc?.WaitForExit();
    }

    private static async Task<bool> RunElevatedProcessAsync(
        string fileName,
        string arguments,
        CancellationToken cancellationToken)
    {
        ProcessStartInfo psi = new()
        {
            FileName = fileName,
            Arguments = arguments,
            UseShellExecute = true,
            Verb = "runas",
            WindowStyle = ProcessWindowStyle.Hidden
        };

        try
        {
            using Process? proc = Process.Start(psi);
            if (proc is null)
            {
                return false;
            }

            await proc.WaitForExitAsync(cancellationToken).ConfigureAwait(false);
            return proc.ExitCode == 0;
        }
        catch (Win32Exception)
        {
            return false;
        }
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct SpDevInfoData
    {
        public uint cbSize;
        public Guid ClassGuid;
        public uint DevInst;
        public nint Reserved;
    }

    [DllImport("setupapi.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern bool SetupDiGetINFClassW(
        string infName,
        out Guid classGuid,
        [Out] char[] className,
        uint classNameSize,
        out uint requiredSize);

    [DllImport("setupapi.dll", SetLastError = true)]
    private static extern nint SetupDiCreateDeviceInfoList(ref Guid classGuid, nint hwndParent);

    [DllImport("setupapi.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern bool SetupDiCreateDeviceInfoW(
        nint deviceInfoSet,
        string deviceName,
        ref Guid classGuid,
        string? deviceDescription,
        nint hwndParent,
        uint creationFlags,
        ref SpDevInfoData deviceInfoData);

    [DllImport("setupapi.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern bool SetupDiSetDeviceRegistryPropertyW(
        nint deviceInfoSet,
        ref SpDevInfoData deviceInfoData,
        uint property,
        byte[] propertyBuffer,
        uint propertyBufferSize);

    [DllImport("setupapi.dll", SetLastError = true)]
    private static extern bool SetupDiCallClassInstaller(
        uint installFunction,
        nint deviceInfoSet,
        ref SpDevInfoData deviceInfoData);

    [DllImport("setupapi.dll", SetLastError = true)]
    private static extern bool SetupDiDestroyDeviceInfoList(nint deviceInfoSet);

    [DllImport("newdev.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern bool UpdateDriverForPlugAndPlayDevicesW(
        nint hwndParent,
        string hardwareId,
        string fullInfPath,
        uint installFlags,
        out bool rebootRequired);
}
