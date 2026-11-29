using System.Collections.ObjectModel;
using System.IO;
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
        private bool _isM3uMode;

        [ObservableProperty]
        private string _playlistName = string.Empty;

        [ObservableProperty]
        private string _serverUrl = string.Empty;

        [ObservableProperty]
        private string _username = string.Empty;

        [ObservableProperty]
        private string _password = string.Empty;

        [ObservableProperty]
        private string _m3uSource = string.Empty;

        [ObservableProperty]
        private ObservableCollection<UserAccount> _savedAccounts = new();

        [ObservableProperty]
        private UserAccount? _selectedAccount;

        [ObservableProperty]
        private bool _showAddNew = true;

        [ObservableProperty]
        private bool _allowInsecureSsl;

        public LoginViewModel(XtreamApiService apiService, SettingsService settingsService, Action<UserAccount> onLoginSuccess)
        {
            _apiService = apiService;
            _settingsService = settingsService;
            _onLoginSuccess = onLoginSuccess;
            _allowInsecureSsl = settingsService.Settings.AllowInsecureSsl;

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
            if (IsM3uMode)
            {
                await LoginM3uAsync();
                return;
            }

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

                _settingsService.Settings.AllowInsecureSsl = AllowInsecureSsl;
                _apiService.SetAllowInsecureSsl(AllowInsecureSsl);
                _apiService.SetCredentials(credentials);
                var authResponse = await _apiService.AuthenticateAsync();

                if (authResponse?.UserInfo?.Auth == 1)
                {
                    var displayName = string.IsNullOrWhiteSpace(PlaylistName) ? credentials.Username : PlaylistName.Trim();
                    var account = new UserAccount
                    {
                        Name = displayName,
                        PlaylistType = "Xtream",
                        Credentials = credentials,
                        UserInfo = authResponse.UserInfo,
                        ServerInfo = authResponse.ServerInfo,
                        LastLoginAt = DateTime.Now
                    };

                    // Check if account already exists (match normalized BaseUrl + Username)
                    var existing = _settingsService.Settings.Accounts
                        .Find(a => !a.IsM3u &&
                                   string.Equals(a.Credentials.BaseUrl, credentials.BaseUrl, StringComparison.OrdinalIgnoreCase) &&
                                   string.Equals(a.Credentials.Username, credentials.Username, StringComparison.Ordinal));

                    if (existing != null)
                    {
                        if (!string.IsNullOrWhiteSpace(PlaylistName))
                            existing.Name = displayName;
                        existing.Credentials = credentials;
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
                    Password = string.Empty;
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

        private async Task LoginM3uAsync()
        {
            if (string.IsNullOrWhiteSpace(M3uSource))
            {
                SetError("Please enter an M3U/M3U8 URL or select a playlist file.");
                return;
            }

            var source = M3uSource.Trim();
            SetLoading(true, "Loading M3U/M3U8 playlist...");

            try
            {
                _settingsService.Settings.AllowInsecureSsl = AllowInsecureSsl;
                _apiService.SetAllowInsecureSsl(AllowInsecureSsl);
                _apiService.SetM3uSource(source);
                var authResponse = await _apiService.AuthenticateAsync();

                var fallbackName = File.Exists(source)
                    ? Path.GetFileNameWithoutExtension(source)
                    : Uri.TryCreate(source, UriKind.Absolute, out var uri) ? uri.Host : "M3U Playlist";
                var displayName = string.IsNullOrWhiteSpace(PlaylistName) ? fallbackName : PlaylistName.Trim();

                var existing = _settingsService.Settings.Accounts
                    .Find(a => a.IsM3u && string.Equals(a.M3uSource, source, StringComparison.OrdinalIgnoreCase));

                UserAccount account;
                if (existing != null)
                {
                    if (!string.IsNullOrWhiteSpace(PlaylistName))
                        existing.Name = displayName;
                    existing.UserInfo = authResponse?.UserInfo;
                    existing.ServerInfo = authResponse?.ServerInfo;
                    existing.LastLoginAt = DateTime.Now;
                    _settingsService.Save();
                    account = existing;
                }
                else
                {
                    account = new UserAccount
                    {
                        Name = displayName,
                        PlaylistType = "M3U",
                        M3uSource = source,
                        UserInfo = authResponse?.UserInfo,
                        ServerInfo = authResponse?.ServerInfo,
                        LastLoginAt = DateTime.Now
                    };
                    _settingsService.AddAccount(account);
                }

                _settingsService.SelectAccount(account.Id);
                SetLoading(false);
                _onLoginSuccess(account);
            }
            catch (Exception ex)
            {
                SetError($"Playlist error: {ex.Message}");
            }
        }

        [RelayCommand]
        private async Task LoginWithSavedAccountAsync()
        {
            if (SelectedAccount == null) return;

            SetLoading(true, SelectedAccount.IsM3u ? "Loading playlist..." : "Connecting...");

            try
            {
                _settingsService.Settings.AllowInsecureSsl = AllowInsecureSsl;
                _apiService.SetAllowInsecureSsl(AllowInsecureSsl);
                if (SelectedAccount.IsM3u)
                    _apiService.SetM3uSource(SelectedAccount.M3uSource);
                else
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
