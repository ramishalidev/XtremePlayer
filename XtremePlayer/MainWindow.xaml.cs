using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using XtremePlayer.Models;
using XtremePlayer.ViewModels;

namespace XtremePlayer
{
    public partial class MainWindow : Window
    {
        private MainViewModel _viewModel = null!;
        private bool _isInitialized;
        private bool _isFullScreen;
        private bool _isNavigating;
        private WindowState _restoreWindowState = WindowState.Normal;

        [DllImport("dwmapi.dll")]
        private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int attrValue, int attrSize);

        public MainWindow()
        {
            InitializeComponent();
        }

        private void Window_SourceInitialized(object? sender, EventArgs e)
        {
            try
            {
                var hwnd = new WindowInteropHelper(this).Handle;
                int darkMode = 1;
                if (DwmSetWindowAttribute(hwnd, 20, ref darkMode, sizeof(int)) != 0)
                {
                    DwmSetWindowAttribute(hwnd, 19, ref darkMode, sizeof(int));
                }
            }
            catch
            {
                // Ignore on unsupported Windows versions
            }
        }

        private void Window_StateChanged(object? sender, EventArgs e)
        {
            UpdateWindowChromeLayout();
        }

        private void UpdateWindowChromeLayout()
        {
            if (WindowState == WindowState.Maximized)
            {
                MaxRestoreButton.Content = "\uE923";
                MaxRestoreButton.ToolTip = "Restore";
                RootBorder.Padding = _isFullScreen ? new Thickness(0) : new Thickness(7);
            }
            else
            {
                MaxRestoreButton.Content = "\uE922";
                MaxRestoreButton.ToolTip = "Maximize";
                RootBorder.Padding = new Thickness(0);
            }
        }

        private void Minimize_Click(object sender, RoutedEventArgs e) => WindowState = WindowState.Minimized;

        private void MaxRestore_Click(object sender, RoutedEventArgs e)
        {
            WindowState = WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized;
        }

        private void Close_Click(object sender, RoutedEventArgs e) => Close();

        private void Window_Loaded(object sender, RoutedEventArgs e)
        {
            _viewModel = new MainViewModel();
            DataContext = _viewModel;

            // Setup Login
            var loginVm = new LoginViewModel(
                _viewModel.ApiService,
                _viewModel.SettingsService,
                OnLoginSuccess);
            LoginViewControl.DataContext = loginVm;

            // Setup Dashboard navigation events
            DashboardViewControl.NavigateRequested += page =>
            {
                NavigateToPage(page);
            };

            // Setup Fullscreen
            _viewModel.FullScreenChanged += isFullScreen =>
            {
                _isFullScreen = isFullScreen;
                if (isFullScreen)
                {
                    _restoreWindowState = WindowState == WindowState.Minimized ? WindowState.Normal : WindowState;
                    TitleBar.Visibility = Visibility.Collapsed;
                    AppWindowChrome.CaptionHeight = 0;
                    AppWindowChrome.ResizeBorderThickness = new Thickness(0);
                    WindowStyle = WindowStyle.None;
                    WindowState = WindowState.Maximized;
                }
                else
                {
                    TitleBar.Visibility = Visibility.Visible;
                    AppWindowChrome.CaptionHeight = 38;
                    AppWindowChrome.ResizeBorderThickness = new Thickness(6);
                    WindowStyle = WindowStyle.SingleBorderWindow;
                    WindowState = _restoreWindowState;
                }
                UpdateWindowChromeLayout();
            };

            // Setup child ViewModels for both manual and auto-login
            _viewModel.LoggedIn += SetupViewModels;

            _viewModel.Initialize();
        }

        private void OnLoginSuccess(UserAccount account)
        {
            _viewModel.OnLoginSuccess(account);
        }

        private void SetupViewModels(UserAccount account)
        {
            if (_isInitialized) return;
            _isInitialized = true;

            // Dashboard
            var dashVm = new DashboardViewModel(account);
            DashboardViewControl.DataContext = dashVm;

            // Live TV
            var liveTvVm = new LiveTvViewModel(_viewModel.ApiService, _viewModel.SettingsService, account.Id);
            liveTvVm.PlayRequested += (url, name) => _viewModel.PlayStream(url, name);
            LiveTvViewControl.DataContext = liveTvVm;

            // Movies
            var moviesVm = new MoviesViewModel(_viewModel.ApiService, _viewModel.SettingsService, account.Id);
            moviesVm.PlayRequested += (url, name) => _viewModel.PlayStream(url, name);
            MoviesViewControl.DataContext = moviesVm;

            // Series
            var seriesVm = new SeriesViewModel(_viewModel.ApiService, _viewModel.SettingsService, account.Id);
            seriesVm.PlayRequested += (url, name) => _viewModel.PlayStream(url, name, () => seriesVm.TryPlayNextEpisode());
            SeriesViewControl.DataContext = seriesVm;

            // Settings
            var settingsVm = new SettingsViewModel(_viewModel.SettingsService, account);
            settingsVm.SettingsSaved += () =>
            {
                _viewModel.ApplySettings();
                liveTvVm.RefreshSettings();
            };
            settingsVm.FavoritesCleared += () =>
            {
                liveTvVm.RefreshFavoriteFlags();
                moviesVm.RefreshFavoriteFlags();
                seriesVm.RefreshFavoriteFlags();
            };
            settingsVm.LogoutRequested += () =>
            {
                _isInitialized = false;
                _viewModel.Logout();
                var loginVm = new LoginViewModel(
                    _viewModel.ApiService,
                    _viewModel.SettingsService,
                    OnLoginSuccess);
                LoginViewControl.ClearPassword();
                LoginViewControl.DataContext = loginVm;
            };
            SettingsViewControl.DataContext = settingsVm;
            NavDashboard.IsChecked = true;
        }

        private void NavigateToPage(string page)
        {
            if (_viewModel == null || _isNavigating) return;

            _isNavigating = true;
            try
            {
                // Load data when first visiting
                switch (page)
                {
                    case "LiveTV":
                        _viewModel.NavigateTo("LiveTV");
                        if (LiveTvViewControl.DataContext is LiveTvViewModel liveTv)
                        {
                            liveTv.RefreshSettings();
                            if (liveTv.Categories.Count == 0)
                                _ = liveTv.LoadCategoriesAsync();
                        }
                        NavLiveTV.IsChecked = true;
                        break;
                    case "Movies":
                        _viewModel.NavigateTo("Movies");
                        if (MoviesViewControl.DataContext is MoviesViewModel movies && movies.Categories.Count == 0)
                            _ = movies.LoadCategoriesAsync();
                        NavMovies.IsChecked = true;
                        break;
                    case "Series":
                        _viewModel.NavigateTo("Series");
                        if (SeriesViewControl.DataContext is SeriesViewModel series && series.Categories.Count == 0)
                            _ = series.LoadCategoriesAsync();
                        NavSeries.IsChecked = true;
                        break;
                    case "Dashboard":
                        _viewModel.NavigateTo("Dashboard");
                        NavDashboard.IsChecked = true;
                        break;
                    case "Settings":
                        _viewModel.NavigateTo("Settings");
                        NavSettings.IsChecked = true;
                        break;
                    case "Favorites":
                        // Navigate to Live TV with favorites category selected
                        _viewModel.NavigateTo("LiveTV");
                        if (LiveTvViewControl.DataContext is LiveTvViewModel liveTvFav)
                        {
                            liveTvFav.RefreshSettings();
                            liveTvFav.SelectFavoritesCategory();
                        }
                        NavFavorites.IsChecked = true;
                        break;
                }
            }
            finally
            {
                _isNavigating = false;
            }
        }

        private void Nav_Checked(object sender, RoutedEventArgs e)
        {
            if (_viewModel == null) return;

            if (sender is RadioButton rb)
            {
                var page = rb.Name switch
                {
                    "NavDashboard" => "Dashboard",
                    "NavLiveTV" => "LiveTV",
                    "NavMovies" => "Movies",
                    "NavSeries" => "Series",
                    "NavFavorites" => "Favorites",
                    "NavSettings" => "Settings",
                    _ => "Dashboard"
                };
                NavigateToPage(page);
            }
        }

        private void Window_KeyDown(object sender, KeyEventArgs e)
        {
            if (_viewModel.IsPlayerVisible && _viewModel.PlayerVM != null)
            {
                switch (e.Key)
                {
                    case Key.Space:
                        _viewModel.PlayerVM.TogglePlayPauseCommand.Execute(null);
                        e.Handled = true;
                        break;
                    case Key.Escape:
                        if (_viewModel.PlayerVM.IsFullScreen)
                        {
                            _viewModel.PlayerVM.ToggleFullScreenCommand.Execute(null);
                        }
                        else
                        {
                            _viewModel.PlayerVM.CloseCommand.Execute(null);
                        }
                        e.Handled = true;
                        break;
                    case Key.Left:
                        _viewModel.PlayerVM.SeekBackwardCommand.Execute(null);
                        e.Handled = true;
                        break;
                    case Key.Right:
                        _viewModel.PlayerVM.SeekForwardCommand.Execute(null);
                        e.Handled = true;
                        break;
                    case Key.Up:
                        _viewModel.PlayerVM.Volume = Math.Min(100, _viewModel.PlayerVM.Volume + 5);
                        e.Handled = true;
                        break;
                    case Key.Down:
                        _viewModel.PlayerVM.Volume = Math.Max(0, _viewModel.PlayerVM.Volume - 5);
                        e.Handled = true;
                        break;
                    case Key.M:
                        _viewModel.PlayerVM.ToggleMuteCommand.Execute(null);
                        e.Handled = true;
                        break;
                    case Key.F:
                    case Key.F11:
                        _viewModel.PlayerVM.ToggleFullScreenCommand.Execute(null);
                        e.Handled = true;
                        break;
                }
            }
            else if (e.Key == Key.Escape)
            {
                if (_viewModel.CurrentPage == "Movies" &&
                    MoviesViewControl.DataContext is MoviesViewModel mvm &&
                    mvm.ShowDetail)
                {
                    mvm.CloseDetailCommand.Execute(null);
                    e.Handled = true;
                }
                else if (_viewModel.CurrentPage == "Series" &&
                         SeriesViewControl.DataContext is SeriesViewModel svm &&
                         svm.ShowDetail)
                {
                    svm.CloseDetailCommand.Execute(null);
                    e.Handled = true;
                }
            }
        }

        private void Window_Closing(object sender, CancelEventArgs e)
        {
            _viewModel.Cleanup();
        }
    }
}
