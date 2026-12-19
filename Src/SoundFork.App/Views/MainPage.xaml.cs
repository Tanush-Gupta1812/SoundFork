using CommunityToolkit.Mvvm.Input;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media.Imaging;
using SoundFork.App.ViewModels;
using SoundFork.Core;
using Windows.Storage;
using Windows.Storage.Pickers;
using WinRT.Interop;

namespace SoundFork.App.Views;

public sealed partial class MainPage : Page, IDisposable
{
    private readonly Window _hostWindow;
    private readonly Action _restoreCallback;
    private readonly Action _exitCallback;
    private System.Drawing.Icon? _trayIcon;

    public MainPage(
        MainViewModel viewModel,
        Window hostWindow,
        Action restoreCallback,
        Action exitCallback)
    {
        ViewModel = viewModel;
        _hostWindow = hostWindow;
        _restoreCallback = restoreCallback;
        _exitCallback = exitCallback;
        RestoreWindowCommand = new RelayCommand(_restoreCallback);

        InitializeComponent();
        LoadBrandingAssets();
        ViewModel.ThemeChanged += ApplyTheme;
    }

    public MainViewModel ViewModel { get; }

    public UIElement TitleBarElement => AppTitleBar;

    public IRelayCommand RestoreWindowCommand { get; }

    public void ApplyTheme(string themeMode)
    {
        RootGrid.RequestedTheme = themeMode switch
        {
            "Light" => ElementTheme.Light,
            "Dark" => ElementTheme.Dark,
            _ => ElementTheme.Default
        };
    }

    public void Dispose() => DisposeTray();

    public void DisposeTray()
    {
        TrayIcon.Dispose();
        _trayIcon?.Dispose();
        _trayIcon = null;
    }

    private void LoadBrandingAssets()
    {
        string logoPath = Path.Combine(AppContext.BaseDirectory, "Assets", "SoundForkLogo.png");
        if (File.Exists(logoPath))
        {
            TitleBarLogo.Source = new BitmapImage(new Uri(logoPath));
        }

        string iconPath = Path.Combine(AppContext.BaseDirectory, "Assets", "SoundFork.ico");
        if (File.Exists(iconPath))
        {
            _trayIcon = new System.Drawing.Icon(iconPath);
            TrayIcon.Icon = _trayIcon;
        }
    }

    private void OnTrayOpenClick(object sender, RoutedEventArgs e) => _restoreCallback();

    private void OnTrayExitClick(object sender, RoutedEventArgs e) => _exitCallback();

    private void OnBufferProfileClick(object sender, RoutedEventArgs e)
    {
        if (sender is Microsoft.UI.Xaml.Controls.Primitives.ButtonBase { Tag: string tag } && Enum.TryParse(tag, out BufferProfile profile))
        {
            ViewModel.SelectedBufferProfile = profile;
        }
    }

    private async void OnSavePresetClick(object sender, RoutedEventArgs e)
    {
        TextBox input = new() { PlaceholderText = "e.g., Movie Night" };
        ContentDialog dialog = new()
        {
            Title = "Save Preset",
            Content = input,
            PrimaryButtonText = "Save",
            CloseButtonText = "Cancel",
            XamlRoot = RootGrid.XamlRoot
        };

        if (await dialog.ShowAsync() == ContentDialogResult.Primary && !string.IsNullOrWhiteSpace(input.Text))
        {
            await ViewModel.SavePresetAsync(input.Text).ConfigureAwait(true);
        }
    }

    private async void OnExportLogsClick(object sender, RoutedEventArgs e)
    {
        FileSavePicker picker = new()
        {
            SuggestedStartLocation = PickerLocationId.Desktop,
            SuggestedFileName = $"SoundFork-Logs-{DateTime.Now:yyyyMMdd-HHmm}"
        };
        picker.FileTypeChoices.Add("Log File", [".log", ".txt"]);

        nint hwnd = WindowNative.GetWindowHandle(_hostWindow);
        InitializeWithWindow.Initialize(picker, hwnd);

        StorageFile? file = await picker.PickSaveFileAsync();
        if (file is not null)
        {
            await ViewModel.ExportLogsAsync(file.Path, CancellationToken.None).ConfigureAwait(true);
        }
    }
}
