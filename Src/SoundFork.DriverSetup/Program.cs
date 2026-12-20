using SoundFork.Devices;

if (args.Length >= 3 && string.Equals(args[0], "install", StringComparison.OrdinalIgnoreCase))
{
    DriverInstaller.InstallRootEnumeratedDriver(args[1], args[2]);
    return 0;
}

if (args.Length >= 3 && string.Equals(args[0], "uninstall", StringComparison.OrdinalIgnoreCase))
{
    DriverInstaller.UninstallRootEnumeratedDriver(args[1], args[2]);
    return 0;
}

Console.Error.WriteLine("Usage: SoundFork.DriverSetup <install|uninstall> <arg1> <arg2>");
return 1;
