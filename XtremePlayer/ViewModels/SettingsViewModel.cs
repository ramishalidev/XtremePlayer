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
        private readonly bool _isReady;
        private CancellationTokenSource? _saveDebounceCts;
        private CancellationTokenSource? _statusClearCts;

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

        public IReadOnlyList<string> TimeshiftOptions { get; } = Enumerable.Range(-12, 25)
            .Select(h => h > 0 ? $"+{h}" : h.ToString())
            .ToList();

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
            _epgTimeshiftHours = int.TryParse(settingsService.Settings.EpgTimeshiftHours, out var parsedTs)
                ? (parsedTs > 0 ? $"+{Math.Clamp(parsedTs, -12, 12)}" : Math.Clamp(parsedTs, -12, 12).ToString())
                : "0";
            _allowInsecureSsl = settingsService.Settings.AllowInsecureSsl;

            AccountName = account.Name;
            AccountStatus = account.UserInfo?.Status ?? "Unknown";
            ServerUrl = account.IsM3u ? account.M3uSource : account.Credentials.Server;
            _isReady = true;
        }

        partial void OnDefaultVideoFormatChanged(string value) { if (_isReady) SaveNow(); }
        partial void OnAutoPlayNextChanged(bool value) { if (_isReady) SaveNow(); }
        partial void OnHardwareAccelerationChanged(bool value) { if (_isReady) SaveNow(); }
        partial void OnShowEpgChanged(bool value) { if (_isReady) SaveNow(); }
        partial void OnAllowInsecureSslChanged(bool value) { if (_isReady) SaveNow(); }
        partial void OnVolumeChanged(double value) { if (_isReady) ScheduleSave(); }
        partial void OnEpgTimeshiftHoursChanged(string value) { if (_isReady) ScheduleSave(); }

        private void ScheduleSave()
        {
            _saveDebounceCts?.Cancel();
            _saveDebounceCts?.Dispose();
            var cts = new CancellationTokenSource();
            _saveDebounceCts = cts;
            _ = DebouncedSaveAsync(cts.Token);
        }

        private async Task DebouncedSaveAsync(CancellationToken token)
        {
            try
            {
                await Task.Delay(200, token);
                if (!token.IsCancellationRequested)
                    SaveNow();
            }
            catch (OperationCanceledException)
            {
                // Superseded by newer change
            }
        }

        private void SaveNow()
        {
            _saveDebounceCts?.Cancel();
            _settingsService.Settings.DefaultVideoFormat = DefaultVideoFormat;
            _settingsService.Settings.AutoPlayNext = AutoPlayNext;
            _settingsService.Settings.Volume = Volume;
            _settingsService.Settings.HardwareAcceleration = HardwareAcceleration;
            _settingsService.Settings.ShowEpg = ShowEpg;
            _settingsService.Settings.EpgTimeshiftHours = EpgTimeshiftHours;
            _settingsService.Settings.AllowInsecureSsl = AllowInsecureSsl;
            _settingsService.Save();
            SettingsSaved?.Invoke();
            ShowTransientStatus("Saved ✓");
        }

        private void ShowTransientStatus(string message)
        {
            StatusMessage = message;
            _statusClearCts?.Cancel();
            _statusClearCts?.Dispose();
            var cts = new CancellationTokenSource();
            _statusClearCts = cts;
            _ = ClearStatusAfterDelayAsync(cts.Token);
        }

        private async Task ClearStatusAfterDelayAsync(CancellationToken token)
        {
            try
            {
                await Task.Delay(2000, token);
                if (!token.IsCancellationRequested)
                    StatusMessage = null;
            }
            catch (OperationCanceledException)
            {
                // Replaced by newer status message
            }
        }

        [RelayCommand]
        private void SwitchPlaylist()
        {
            _settingsService.Settings.SelectedAccountId = string.Empty;
            _settingsService.Save();
            LogoutRequested?.Invoke();
        }

        [RelayCommand]
        private void Logout()
        {
            var result = MessageBox.Show(
                $"Sign out of \"{AccountName}\" and return to the login screen?",
                "Confirm Logout",
                MessageBoxButton.YesNo,
                MessageBoxImage.Question);

            if (result != MessageBoxResult.Yes) return;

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
            ShowTransientStatus("All favorites cleared");
            FavoritesCleared?.Invoke();
        }
    }
}
