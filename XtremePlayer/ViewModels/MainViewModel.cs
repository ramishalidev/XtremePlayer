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

        private PlayerViewModel? _playerViewModel;

        public PlayerViewModel? PlayerVM => _playerViewModel;

        public event Action<bool>? FullScreenChanged;

        public MainViewModel()
        {
            _apiService = new XtreamApiService();
            _settingsService = new SettingsService();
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
        }

        [RelayCommand]
        public void NavigateTo(string? page)
        {
            if (page == null) return;

            // Hide player when navigating away
            if (page != "Player" && IsPlayerVisible)
            {
                _playerViewModel?.Stop();
                IsPlayerVisible = false;
            }

            CurrentPage = page;
        }

        public void PlayStream(string url, string title)
        {
            if (_playerViewModel == null)
            {
                _playerViewModel = new PlayerViewModel();
                _playerViewModel.Initialize(_settingsService.Settings.HardwareAcceleration);
                _playerViewModel.Volume = _settingsService.Settings.Volume;
                _playerViewModel.FullScreenToggled += () => FullScreenChanged?.Invoke(_playerViewModel.IsFullScreen);
                _playerViewModel.CloseRequested += () =>
                {
                    IsPlayerVisible = false;
                    OnPropertyChanged(nameof(PlayerVM));
                };
            }

            _playerViewModel.Play(url, title);
            IsPlayerVisible = true;
            OnPropertyChanged(nameof(PlayerVM));
        }

        public XtreamApiService ApiService => _apiService;
        public SettingsService SettingsService => _settingsService;

        public void Logout()
        {
            _playerViewModel?.Dispose();
            _playerViewModel = null;
            IsPlayerVisible = false;
            _settingsService.Settings.SelectedAccountId = string.Empty;
            _settingsService.Save();
            CurrentAccount = null;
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
