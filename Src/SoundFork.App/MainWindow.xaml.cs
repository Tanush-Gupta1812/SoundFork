using Microsoft.Extensions.Logging;
using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;
using SoundFork.App.ViewModels;
using SoundFork.App.Views;
using Windows.Graphics;

namespace SoundFork.App;

public sealed partial class MainWindow : Window, IDisposable
{
    private static readonly Action<ILogger, Exception?> LogInitializeFailed =
        LoggerMessage.Define(LogLevel.Error, new EventId(1, nameof(InitializeViewModelAsync)), "Failed To Initialize Main View Model.");

    private readonly MainViewModel _viewModel;
    private readonly ILogger<MainWindow> _logger;
    private readonly MainPage _mainPage;
    private readonly bool _startMinimized;
    private bool _allowClose;

    public MainWindow(MainViewModel viewModel, ILogger<MainWindow> logger)
    {
        _viewModel = viewModel ?? throw new ArgumentNullException(nameof(viewModel));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        _startMinimized = Environment.GetCommandLineArgs()
            .Any(arg => string.Equals(arg, "--minimized", StringComparison.OrdinalIgnoreCase));

        InitializeComponent();

        _mainPage = new MainPage(
            _viewModel,
            this,
            RestoreFromTray,
            ExitFromTray);
        Content = _mainPage;

        ExtendsContentIntoTitleBar = true;
        SetTitleBar(_mainPage.TitleBarElement);

        string iconPath = Path.Combine(AppContext.BaseDirectory, "Assets", "SoundFork.ico");
        if (File.Exists(iconPath))
        {
            AppWindow.SetIcon(iconPath);
        }

        AppWindow.Resize(new SizeInt32(980, 660));
        AppWindow.Closing += OnAppWindowClosing;

        _ = InitializeViewModelAsync();
    }

    public void Dispose()
    {
        _mainPage.Dispose();
    }

    private async Task InitializeViewModelAsync()
    {
        try
        {
            await _viewModel.InitializeAsync(CancellationToken.None).ConfigureAwait(true);
            _mainPage.ApplyTheme(_viewModel.SelectedTheme);

            if (_startMinimized && _viewModel.MinimizeToTray)
            {
                AppWindow.Hide();
            }
        }
        catch (Exception ex)
        {
            LogInitializeFailed(_logger, ex);
        }
    }

    private void OnAppWindowClosing(AppWindow sender, AppWindowClosingEventArgs args)
    {
        if (!_allowClose && _viewModel.MinimizeToTray)
        {
            args.Cancel = true;
            AppWindow.Hide();
            return;
        }

        _mainPage.DisposeTray();
        _viewModel.Dispose();
    }

    private void RestoreFromTray()
    {
        AppWindow.Show();
        Activate();
    }

    private void ExitFromTray()
    {
        _allowClose = true;
        Close();
    }
}
