using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;
using SoundFork.App.ViewModels;
using SoundFork.App.Views;
using Windows.Graphics;

namespace SoundFork.App;

public sealed partial class MainWindow : Window
{
    private readonly MainViewModel _viewModel;
    private readonly MainPage _mainPage;
    private bool _allowClose;

    public MainWindow(MainViewModel viewModel)
    {
        _viewModel = viewModel ?? throw new ArgumentNullException(nameof(viewModel));
        InitializeComponent();

        _mainPage = new MainPage(
            _viewModel,
            this,
            RestoreFromTray,
            ExitFromTray);
        Content = _mainPage;

        ExtendsContentIntoTitleBar = true;
        SetTitleBar(_mainPage.TitleBarElement);
        AppWindow.Resize(new SizeInt32(960, 640));
        AppWindow.Closing += OnAppWindowClosing;

        _ = InitializeViewModelAsync();
    }

    private async Task InitializeViewModelAsync()
    {
        await _viewModel.InitializeAsync(CancellationToken.None).ConfigureAwait(true);
        _mainPage.ApplyTheme(_viewModel.SelectedTheme);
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
