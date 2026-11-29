using System.Windows;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using XtremePlayer.Models;
using XtremePlayer.Services;

namespace XtremePlayer.ViewModels
{
    public partial class SettingsViewModel : BaseViewModel
    {
        private readonly SettingsService _settingsService;

        [ObservableProperty]
        private string _defaultVideoFormat;

        [ObservableProperty]
        private bool _autoPlayNext;

        [ObservableProperty]
        private double _volume;

        [ObservableProperty]
        private bool _hardwareAcceleration;

        [ObservableProperty]
        private bool _showEpg;

        [ObservableProperty]
        private string _epgTimeshiftHours;

        [ObservableProperty]
        private bool _allowInsecureSsl;

        [ObservableProperty]
        private string? _statusMessage;

        [ObservableProperty]
        private string _accountName = string.Empty;

        [ObservableProperty]
        private string _accountStatus = string.Empty;

        [ObservableProperty]
        private string _serverUrl = string.Empty;

        public event Action? LogoutRequested;
        public event Action? SettingsSaved;
        public event Action? FavoritesCleared;

        public SettingsViewModel(SettingsService settingsService, UserAccount account)
        {
            _settingsService = settingsService;

            _defaultVideoFormat = settingsService.Settings.DefaultVideoFormat;
            _autoPlayNext = settingsService.Settings.AutoPlayNext;
            _volume = settingsService.Settings.Volume;
            _hardwareAcceleration = settingsService.Settings.HardwareAcceleration;
            _showEpg = settingsService.Settings.ShowEpg;
            _epgTimeshiftHours = settingsService.Settings.EpgTimeshiftHours;
            _allowInsecureSsl = settingsService.Settings.AllowInsecureSsl;

            AccountName = account.Name;
            AccountStatus = account.UserInfo?.Status ?? "Unknown";
            ServerUrl = account.IsM3u ? account.M3uSource : account.Credentials.Server;
        }

        [RelayCommand]
        private void Save()
        {
            _settingsService.Settings.DefaultVideoFormat = DefaultVideoFormat;
            _settingsService.Settings.AutoPlayNext = AutoPlayNext;
            _settingsService.Settings.Volume = Volume;
            _settingsService.Settings.HardwareAcceleration = HardwareAcceleration;
            _settingsService.Settings.ShowEpg = ShowEpg;
            _settingsService.Settings.EpgTimeshiftHours = EpgTimeshiftHours;
            _settingsService.Settings.AllowInsecureSsl = AllowInsecureSsl;
            _settingsService.Save();
            StatusMessage = "Settings saved.";
            SettingsSaved?.Invoke();
        }

        [RelayCommand]
        private void Logout()
        {
            _settingsService.Settings.SelectedAccountId = string.Empty;
            _settingsService.Save();
            LogoutRequested?.Invoke();
        }

        [RelayCommand]
        private void ClearFavorites()
        {
            var result = MessageBox.Show(
                "Are you sure you want to clear all favorites for this account?",
                "Clear Favorites",
                MessageBoxButton.YesNo,
                MessageBoxImage.Warning);

            if (result != MessageBoxResult.Yes) return;

            var accountId = _settingsService.Settings.SelectedAccountId;
            _settingsService.Settings.Favorites.RemoveAll(f => f.AccountId == accountId);
            _settingsService.Save();
            StatusMessage = "All favorites cleared.";
            FavoritesCleared?.Invoke();
        }
    }
}
