using System.ComponentModel;
using System.Diagnostics;

namespace SoundFork.Devices;

/// <summary>
/// Launches UAC-elevated pnputil commands only when the user explicitly requests
/// installing or uninstalling the SoundFork Speaker driver.
/// </summary>
public sealed class DriverInstaller
{
    public static async Task<bool> InstallDriverAsync(string infPath, CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(infPath);
        if (!File.Exists(infPath))
        {
            throw new FileNotFoundException("Driver INF file not found.", infPath);
        }

        return await RunElevatedPnpUtilAsync($"/add-driver \"{infPath}\" /install", cancellationToken)
            .ConfigureAwait(false);
    }

    public static async Task<bool> UninstallDriverAsync(string infFileName, CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(infFileName);
        return await RunElevatedPnpUtilAsync($"/delete-driver \"{infFileName}\" /uninstall /force", cancellationToken)
            .ConfigureAwait(false);
    }

    private static async Task<bool> RunElevatedPnpUtilAsync(string arguments, CancellationToken cancellationToken)
    {
        ProcessStartInfo psi = new()
        {
            FileName = "pnputil.exe",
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
            // User cancelled UAC prompt.
            return false;
        }
    }
}
