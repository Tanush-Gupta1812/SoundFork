using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.UI.Dispatching;
using Microsoft.UI.Xaml;
using SoundFork.App.Services;
using SoundFork.App.ViewModels;
using SoundFork.Core;
using SoundFork.Core.Engine;
using SoundFork.Devices;

namespace SoundFork.App;

public sealed partial class App : Application
{
    private ServiceProvider? _serviceProvider;
    private MainWindow? _window;

    public App()
    {
        InitializeComponent();
    }

    protected override void OnLaunched(LaunchActivatedEventArgs args)
    {
        DispatcherQueue dispatcher = DispatcherQueue.GetForCurrentThread();
        RollingFileLoggerProvider fileLogger = new();

        ServiceCollection services = new();
        services.AddSingleton(fileLogger);
        services.AddLogging(builder =>
        {
            builder.SetMinimumLevel(LogLevel.Information);
            builder.AddProvider(fileLogger);
        });

        services.AddSingleton<WasapiDeviceProvider>();
        services.AddSingleton<IAudioDeviceProvider>(sp => sp.GetRequiredService<WasapiDeviceProvider>());
        services.AddSingleton<IAcousticSyncCalibrator, WasapiAcousticSyncCalibrator>();
        services.AddSingleton<SoundForkDriverProvider>();
        services.AddSingleton<VirtualAudioDriverProvider>();
        services.AddSingleton<VbCableVirtualDeviceProvider>();
        services.AddSingleton<IVirtualDeviceProvider, CompositeVirtualDeviceProvider>();
        services.AddSingleton<MirroringEngine>();
        services.AddSingleton<SettingsStore>();
        services.AddSingleton(sp => new MainViewModel(
            sp.GetRequiredService<IAudioDeviceProvider>(),
            sp.GetRequiredService<IVirtualDeviceProvider>(),
            sp.GetRequiredService<IAcousticSyncCalibrator>(),
            sp.GetRequiredService<MirroringEngine>(),
            sp.GetRequiredService<SettingsStore>(),
            sp.GetRequiredService<RollingFileLoggerProvider>(),
            sp.GetRequiredService<ILogger<MainViewModel>>(),
            action => dispatcher.TryEnqueue(() => action())));

        services.AddSingleton<MainWindow>();
        _serviceProvider = services.BuildServiceProvider();

        _window = _serviceProvider.GetRequiredService<MainWindow>();
        _window.Closed += (_, _) => _serviceProvider.Dispose();
        _window.Activate();
    }
}
