using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Shell;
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
        private WindowChrome? _savedWindowChrome;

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

            // Preserve XAML WindowChrome so fullscreen can cleanly detach & re-attach it
            _savedWindowChrome = WindowChrome.GetWindowChrome(this) ?? AppWindowChrome;

            // Setup Fullscreen
            _viewModel.FullScreenChanged += ApplyFullScreenState;

            // Setup child ViewModels for both manual and auto-login
            _viewModel.LoggedIn += SetupViewModels;

            _viewModel.Initialize();
        }

        private void ApplyFullScreenState(bool isFullScreen)
        {
            _isFullScreen = isFullScreen;
            if (isFullScreen)
            {
                _restoreWindowState = WindowState == WindowState.Minimized ? WindowState.Normal : WindowState;
                TitleBar.Visibility = Visibility.Collapsed;
                RootBorder.Padding = new Thickness(0);

                // WindowChrome constrains Maximized windows to rcWork (leaving the taskbar visible).
                // Detach it and bounce Normal -> Maximized so Win32 covers the full monitor rect.
                WindowChrome.SetWindowChrome(this, null);
                if (WindowState == WindowState.Maximized)
                    WindowState = WindowState.Normal;

                WindowStyle = WindowStyle.None;
                ResizeMode = ResizeMode.NoResize;
                WindowState = WindowState.Maximized;
            }
            else
            {
                if (WindowState == WindowState.Maximized)
                    WindowState = WindowState.Normal;

                ResizeMode = ResizeMode.CanResize;
                WindowStyle = WindowStyle.SingleBorderWindow;
                if (_savedWindowChrome != null)
                {
                    _savedWindowChrome.CaptionHeight = 38;
                    _savedWindowChrome.ResizeBorderThickness = new Thickness(6);
                    WindowChrome.SetWindowChrome(this, _savedWindowChrome);
                }

                TitleBar.Visibility = Visibility.Visible;
                WindowState = _restoreWindowState;
            }
            UpdateWindowChromeLayout();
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
            var dashVm = new DashboardViewModel(account, _viewModel.ApiService, _viewModel.SettingsService);
            dashVm.PlayRequested += (url, name) => _viewModel.PlayStream(url, name);
            dashVm.NavigateRequested += NavigateToPage;
            DashboardViewControl.DataContext = dashVm;

            // Live TV
            var liveTvVm = new LiveTvViewModel(_viewModel.ApiService, _viewModel.SettingsService, account.Id);
            liveTvVm.PlayRequested += (url, name) => _viewModel.PlayStream(
                url,
                name,
                liveChannels: liveTvVm.Channels,
                currentChannel: liveTvVm.SelectedChannel ?? liveTvVm.Channels.FirstOrDefault(c => c.Name == name),
                channelSwitchCallback: ch => liveTvVm.PlayChannelCommand.Execute(ch));
            LiveTvViewControl.DataContext = liveTvVm;

            // Movies
            var moviesVm = new MoviesViewModel(_viewModel.ApiService, _viewModel.SettingsService, account.Id);
            moviesVm.PlayRequested += (url, name) => _viewModel.PlayStream(url, name);
            MoviesViewControl.DataContext = moviesVm;

            // Series
            var seriesVm = new SeriesViewModel(_viewModel.ApiService, _viewModel.SettingsService, account.Id);
            seriesVm.PlayRequested += (url, name) => _viewModel.PlayStream(
                url,
                name,
                playNextAction: () => seriesVm.TryPlayNextEpisode(),
                nextEpisodeTitle: seriesVm.GetNextEpisodeTitle());
            SeriesViewControl.DataContext = seriesVm;

            // Favorites
            var favoritesVm = new FavoritesViewModel(_viewModel.ApiService, _viewModel.SettingsService, account.Id);
            favoritesVm.PlayRequested += (url, name) => _viewModel.PlayStream(url, name);
            favoritesVm.OpenMovieRequested += item =>
            {
                NavigateToPage("Movies");
                _ = moviesVm.OpenFavoriteMovieAsync(item.StreamId, item.Name, item.StreamIcon);
            };
            favoritesVm.OpenSeriesRequested += item =>
            {
                NavigateToPage("Series");
                _ = seriesVm.OpenFavoriteSeriesAsync(item.StreamId, item.Name, item.StreamIcon);
            };
            favoritesVm.NavigateRequested += NavigateToPage;
            favoritesVm.FavoritesChanged += () =>
            {
                liveTvVm.RefreshFavoriteFlags();
                moviesVm.RefreshFavoriteFlags();
                seriesVm.RefreshFavoriteFlags();
            };
            FavoritesViewControl.DataContext = favoritesVm;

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
                favoritesVm.Refresh();
                dashVm.Refresh(liveTvVm.CachedChannelCount, moviesVm.CachedMovieCount, seriesVm.CachedSeriesCount);
            };
            settingsVm.LogoutRequested += PerformLogout;
            SettingsViewControl.DataContext = settingsVm;
            NavDashboard.IsChecked = true;
        }

        private void PerformLogout()
        {
            _isInitialized = false;
            _viewModel.Logout();
            var loginVm = new LoginViewModel(
                _viewModel.ApiService,
                _viewModel.SettingsService,
                OnLoginSuccess);
            LoginViewControl.ClearPassword();
            LoginViewControl.DataContext = loginVm;
        }

        private void UserCard_Click(object sender, System.Windows.Input.MouseButtonEventArgs e)
        {
            if (sender is FrameworkElement fe && fe.ContextMenu != null)
            {
                fe.ContextMenu.PlacementTarget = fe;
                fe.ContextMenu.Placement = System.Windows.Controls.Primitives.PlacementMode.Top;
                fe.ContextMenu.IsOpen = true;
                e.Handled = true;
            }
        }

        private void UserMenu_AccountInfo_Click(object sender, RoutedEventArgs e) => NavigateToPage("Dashboard");

        private void UserMenu_SwitchPlaylist_Click(object sender, RoutedEventArgs e) => PerformLogout();

        private void UserMenu_Logout_Click(object sender, RoutedEventArgs e)
        {
            var accountName = _viewModel.CurrentAccount?.Name ?? "this account";
            var res = MessageBox.Show(
                $"Sign out of \"{accountName}\" and return to the login screen?",
                "Confirm Logout",
                MessageBoxButton.YesNo,
                MessageBoxImage.Question);
            if (res == MessageBoxResult.Yes)
                PerformLogout();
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
                        if (DashboardViewControl.DataContext is DashboardViewModel dash)
                        {
                            int chCount = (LiveTvViewControl.DataContext as LiveTvViewModel)?.CachedChannelCount ?? 0;
                            int movCount = (MoviesViewControl.DataContext as MoviesViewModel)?.CachedMovieCount ?? 0;
                            int serCount = (SeriesViewControl.DataContext as SeriesViewModel)?.CachedSeriesCount ?? 0;
                            dash.Refresh(chCount, movCount, serCount);
                        }
                        NavDashboard.IsChecked = true;
                        break;
                    case "Settings":
                        _viewModel.NavigateTo("Settings");
                        NavSettings.IsChecked = true;
                        break;
                    case "Favorites":
                        _viewModel.NavigateTo("Favorites");
                        if (FavoritesViewControl.DataContext is FavoritesViewModel favVm)
                            favVm.Refresh();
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
                    case Key.PageUp:
                        _viewModel.PlayerVM.ZapPreviousChannelCommand.Execute(null);
                        e.Handled = true;
                        break;
                    case Key.PageDown:
                        _viewModel.PlayerVM.ZapNextChannelCommand.Execute(null);
                        e.Handled = true;
                        break;
                    case Key.L:
                        _viewModel.PlayerVM.ToggleChannelDrawerCommand.Execute(null);
                        e.Handled = true;
                        break;
                }
            }
            else if (_viewModel.IsLoggedIn)
            {
                if (e.Key == Key.F && (Keyboard.Modifiers & ModifierKeys.Control) == ModifierKeys.Control)
                {
                    switch (_viewModel.CurrentPage)
                    {
                        case "LiveTV": LiveTvViewControl.FocusSearch(); e.Handled = true; break;
                        case "Movies": MoviesViewControl.FocusSearch(); e.Handled = true; break;
                        case "Series": SeriesViewControl.FocusSearch(); e.Handled = true; break;
                        case "Favorites": FavoritesViewControl.FocusSearch(); e.Handled = true; break;
                    }
                    return;
                }

                if (e.Key == Key.Escape)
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
                    return;
                }

                // Skip section hotkeys when typing in a TextBox / PasswordBox
                if (Keyboard.FocusedElement is System.Windows.Controls.Primitives.TextBoxBase or PasswordBox)
                    return;

                if (Keyboard.Modifiers == ModifierKeys.None)
                {
                    switch (e.Key)
                    {
                        case Key.D1: NavigateToPage("Dashboard"); e.Handled = true; break;
                        case Key.D2: NavigateToPage("LiveTV"); e.Handled = true; break;
                        case Key.D3: NavigateToPage("Movies"); e.Handled = true; break;
                        case Key.D4: NavigateToPage("Series"); e.Handled = true; break;
                        case Key.D5: NavigateToPage("Favorites"); e.Handled = true; break;
                    }
                }
            }
        }

        private void Window_Closing(object sender, CancelEventArgs e)
        {
            _viewModel.Cleanup();
        }
    }
}
