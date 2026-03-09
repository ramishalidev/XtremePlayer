using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using XtremePlayer.Models;
using XtremePlayer.Services;

namespace XtremePlayer.ViewModels
{
    public partial class LoginViewModel : BaseViewModel
    {
        private readonly XtreamApiService _apiService;
        private readonly SettingsService _settingsService;
        private readonly Action<UserAccount> _onLoginSuccess;

        [ObservableProperty]
        private string _playlistName = string.Empty;

        [ObservableProperty]
        private string _serverUrl = string.Empty;

        [ObservableProperty]
        private string _username = string.Empty;

        [ObservableProperty]
        private string _password = string.Empty;

        [ObservableProperty]
        private ObservableCollection<UserAccount> _savedAccounts = new();

        [ObservableProperty]
        private UserAccount? _selectedAccount;

        [ObservableProperty]
        private bool _showAddNew = true;

        public LoginViewModel(XtreamApiService apiService, SettingsService settingsService, Action<UserAccount> onLoginSuccess)
        {
            _apiService = apiService;
            _settingsService = settingsService;
            _onLoginSuccess = onLoginSuccess;

            LoadSavedAccounts();
        }

        private void LoadSavedAccounts()
        {
            SavedAccounts.Clear();
            foreach (var account in _settingsService.Settings.Accounts)
            {
                SavedAccounts.Add(account);
            }
            ShowAddNew = SavedAccounts.Count == 0;
        }

        [RelayCommand]
        private async Task LoginAsync()
        {
            if (string.IsNullOrWhiteSpace(ServerUrl) || string.IsNullOrWhiteSpace(Username))
            {
                SetError("Please fill in all required fields.");
                return;
            }

            SetLoading(true, "Authenticating...");

            try
            {
                var credentials = new XtreamCredentials
                {
                    Server = ServerUrl.Trim(),
                    Username = Username.Trim(),
                    Password = Password
                };

                _apiService.SetCredentials(credentials);
                var authResponse = await _apiService.AuthenticateAsync();

                if (authResponse?.UserInfo?.Auth == 1)
                {
                    var account = new UserAccount
                    {
                        Name = string.IsNullOrWhiteSpace(PlaylistName) ? Username : PlaylistName,
                        Credentials = credentials,
                        UserInfo = authResponse.UserInfo,
                        ServerInfo = authResponse.ServerInfo,
                        LastLoginAt = DateTime.Now
                    };

                    // Check if account already exists
                    var existing = _settingsService.Settings.Accounts
                        .Find(a => a.Credentials.Server == credentials.Server &&
                                   a.Credentials.Username == credentials.Username);

                    if (existing != null)
                    {
                        existing.UserInfo = authResponse.UserInfo;
                        existing.ServerInfo = authResponse.ServerInfo;
                        existing.LastLoginAt = DateTime.Now;
                        _settingsService.Save();
                        account = existing;
                    }
                    else
                    {
                        _settingsService.AddAccount(account);
                    }

                    _settingsService.SelectAccount(account.Id);
                    SetLoading(false);
                    _onLoginSuccess(account);
                }
                else
                {
                    SetError("Authentication failed. Please check your credentials.");
                }
            }
            catch (Exception ex)
            {
                SetError($"Connection error: {ex.Message}");
            }
        }

        [RelayCommand]
        private async Task LoginWithSavedAccountAsync()
        {
            if (SelectedAccount == null) return;

            SetLoading(true, "Connecting...");

            try
            {
                _apiService.SetCredentials(SelectedAccount.Credentials);
                var authResponse = await _apiService.AuthenticateAsync();

                if (authResponse?.UserInfo?.Auth == 1)
                {
                    SelectedAccount.UserInfo = authResponse.UserInfo;
                    SelectedAccount.ServerInfo = authResponse.ServerInfo;
                    SelectedAccount.LastLoginAt = DateTime.Now;
                    _settingsService.SelectAccount(SelectedAccount.Id);
                    _settingsService.Save();

                    SetLoading(false);
                    _onLoginSuccess(SelectedAccount);
                }
                else
                {
                    SetError("Authentication failed. The account may have expired.");
                }
            }
            catch (Exception ex)
            {
                SetError($"Connection error: {ex.Message}");
            }
        }

        [RelayCommand]
        private void DeleteAccount(UserAccount? account)
        {
            if (account == null) return;
            _settingsService.RemoveAccount(account.Id);
            SavedAccounts.Remove(account);
            if (SavedAccounts.Count == 0)
                ShowAddNew = true;
        }

        [RelayCommand]
        private void ToggleAddNew()
        {
            ShowAddNew = !ShowAddNew;
        }

        public void SetPassword(string pwd)
        {
            Password = pwd;
        }
    }
}
