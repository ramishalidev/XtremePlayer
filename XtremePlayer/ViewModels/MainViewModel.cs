using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using XtremePlayer.Models;
using XtremePlayer.Services;

namespace XtremePlayer.ViewModels
{
    public partial class MainViewModel : BaseViewModel
    {
        private readonly XtreamApiService _apiService;
        private readonly SettingsService _settingsService;

        [ObservableProperty]
        private object? _currentView;

        [ObservableProperty]
        private string _currentPage = "Login";

        [ObservableProperty]
        private bool _isLoggedIn;

        [ObservableProperty]
        private bool _isPlayerVisible;

        [ObservableProperty]
        private UserAccount? _currentAccount;

        [ObservableProperty]
        private string _windowTitle = "Xtreme IPTV Player";

        [ObservableProperty]
        private bool _isSidebarCollapsed;

        private PlayerViewModel? _playerViewModel;
        private Action? _playNextAction;

        public PlayerViewModel? PlayerVM => _playerViewModel;
        public PlayerViewModel? ActivePlayerVM => IsPlayerVisible ? _playerViewModel : null;

        partial void OnIsPlayerVisibleChanged(bool value)
        {
            OnPropertyChanged(nameof(ActivePlayerVM));
        }

        public event Action<bool>? FullScreenChanged;
        public event Action<UserAccount>? LoggedIn;

        public MainViewModel()
        {
            _apiService = new XtreamApiService();
            _settingsService = new SettingsService();
            _apiService.SetAllowInsecureSsl(_settingsService.Settings.AllowInsecureSsl);
            Converters.ImageHelper.AllowInsecureSsl = _settingsService.Settings.AllowInsecureSsl;
            _isSidebarCollapsed = _settingsService.Settings.SidebarCollapsed;
        }

        [RelayCommand]
        private void ToggleSidebar()
        {
            IsSidebarCollapsed = !IsSidebarCollapsed;
            _settingsService.Settings.SidebarCollapsed = IsSidebarCollapsed;
            _settingsService.Save();
        }

        public void Initialize()
        {
            // Check for saved login
            var account = _settingsService.GetSelectedAccount();
            if (account != null)
            {
                // Try auto-login
                _ = AutoLoginAsync(account);
            }
            else
            {
                ShowLogin();
            }
        }

        private async Task AutoLoginAsync(UserAccount account)
        {
            try
            {
                if (account.IsM3u)
                    _apiService.SetM3uSource(account.M3uSource);
                else
                    _apiService.SetCredentials(account.Credentials);

                var auth = await _apiService.AuthenticateAsync();
                if (auth?.UserInfo?.Auth == 1)
                {
                    account.UserInfo = auth.UserInfo;
                    account.ServerInfo = auth.ServerInfo;
                    account.LastLoginAt = DateTime.Now;
                    _settingsService.Save();
                    OnLoginSuccess(account);
                }
                else
                {
                    ShowLogin();
                }
            }
            catch
            {
                ShowLogin();
            }
        }

        private void ShowLogin()
        {
            IsLoggedIn = false;
            CurrentPage = "Login";
        }

        public void OnLoginSuccess(UserAccount account)
        {
            CurrentAccount = account;
            IsLoggedIn = true;
            WindowTitle = $"Xtreme IPTV Player - {account.Name}";
            NavigateTo("Dashboard");
            LoggedIn?.Invoke(account);

            // Pre-warm LibVLC off the UI thread so channel playback starts immediately
            EnsurePlayerViewModelCreated();
        }

        [RelayCommand]
        public void NavigateTo(string? page)
        {
            if (page == null) return;

            // Hide player when navigating away
            if (page != "Player" && IsPlayerVisible)
            {
                if (_playerViewModel?.IsFullScreen == true)
                {
                    _playerViewModel.IsFullScreen = false;
                    FullScreenChanged?.Invoke(false);
                }
                _playerViewModel?.Stop();
                IsPlayerVisible = false;
            }

            CurrentPage = page;
        }

        private PlayerViewModel EnsurePlayerViewModelCreated()
        {
            if (_playerViewModel == null)
            {
                _playerViewModel = new PlayerViewModel();
                _playerViewModel.Initialize(_settingsService.Settings.HardwareAcceleration);
                _playerViewModel.Volume = _settingsService.Settings.Volume;
                _playerViewModel.FullScreenToggled += () => FullScreenChanged?.Invoke(_playerViewModel.IsFullScreen);
                _playerViewModel.MediaEnded += () =>
                {
                    if (_settingsService.Settings.AutoPlayNext)
                        _playNextAction?.Invoke();
                };
                _playerViewModel.CloseRequested += () =>
                {
                    _playNextAction = null;
                    IsPlayerVisible = false;
                    OnPropertyChanged(nameof(PlayerVM));
                };
                OnPropertyChanged(nameof(PlayerVM));
            }
            return _playerViewModel;
        }

        public void PlayStream(
            string url,
            string title,
            Action? playNextAction = null,
            string? nextEpisodeTitle = null,
            IReadOnlyList<Channel>? liveChannels = null,
            Channel? currentChannel = null,
            Action<Channel>? channelSwitchCallback = null)
        {
            _playNextAction = playNextAction;
            var vm = EnsurePlayerViewModelCreated();
            vm.SetLiveChannelContext(liveChannels, currentChannel, channelSwitchCallback);
            vm.SetNextEpisodeContext(nextEpisodeTitle, playNextAction);

            IsPlayerVisible = true;
            OnPropertyChanged(nameof(PlayerVM));
            OnPropertyChanged(nameof(ActivePlayerVM));

            vm.Play(url, title);
        }

        public void ApplySettings()
        {
            _apiService.SetAllowInsecureSsl(_settingsService.Settings.AllowInsecureSsl);
            Converters.ImageHelper.AllowInsecureSsl = _settingsService.Settings.AllowInsecureSsl;
            if (_playerViewModel != null)
            {
                _playerViewModel.Volume = _settingsService.Settings.Volume;
            }
        }

        public XtreamApiService ApiService => _apiService;
        public SettingsService SettingsService => _settingsService;

        public void Logout()
        {
            _playerViewModel?.Dispose();
            _playerViewModel = null;
            IsPlayerVisible = false;
            OnPropertyChanged(nameof(PlayerVM));
            OnPropertyChanged(nameof(ActivePlayerVM));
            _settingsService.Settings.SelectedAccountId = string.Empty;
            _settingsService.Save();
            CurrentAccount = null;
            WindowTitle = "Xtreme IPTV Player";
            IsLoggedIn = false;
            ShowLogin();
        }

        public void Cleanup()
        {
            _playerViewModel?.Dispose();
            _apiService.Dispose();
            _settingsService.Save();
        }
    }
}
