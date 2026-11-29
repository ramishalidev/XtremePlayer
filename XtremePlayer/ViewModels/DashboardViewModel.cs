using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using XtremePlayer.Models;
using XtremePlayer.Services;

namespace XtremePlayer.ViewModels
{
    public partial class DashboardViewModel : BaseViewModel
    {
        private readonly UserAccount _account;
        private readonly XtreamApiService _apiService;
        private readonly SettingsService _settingsService;

        [ObservableProperty]
        private string _accountName = string.Empty;

        [ObservableProperty]
        private string _accountStatus = string.Empty;

        [ObservableProperty]
        private string _accountSummaryLine = string.Empty;

        [ObservableProperty]
        private string _expiryPillText = string.Empty;

        [ObservableProperty]
        private string _expirySeverity = "normal"; // normal | warning | danger

        [ObservableProperty]
        private bool _isTrialAccount;

        [ObservableProperty]
        private string _librarySummaryLine = string.Empty;

        [ObservableProperty]
        private ObservableCollection<WatchHistoryItem> _continueWatching = new();

        [ObservableProperty]
        private ObservableCollection<WatchHistoryItem> _recentChannels = new();

        [ObservableProperty]
        private ObservableCollection<FavoriteItem> _favoriteChannels = new();

        [ObservableProperty]
        private bool _hasContinueWatching;

        [ObservableProperty]
        private bool _hasRecentChannels;

        [ObservableProperty]
        private bool _hasFavoriteChannels;

        [ObservableProperty]
        private bool _showEmptyHistoryBanner;

        public event Action<string, string>? PlayRequested;
        public event Action<string>? NavigateRequested;

        public DashboardViewModel(UserAccount account, XtreamApiService apiService, SettingsService settingsService)
        {
            _account = account;
            _apiService = apiService;
            _settingsService = settingsService;
            AccountName = account.Name;

            if (account.IsM3u)
            {
                AccountStatus = account.UserInfo?.Status ?? "Active";
                ExpiryPillText = "Playlist";
                ExpirySeverity = "normal";
                AccountSummaryLine = "M3U / M3U8 Playlist  ·  Live TV, VOD & Series";
            }
            else if (account.UserInfo != null)
            {
                AccountStatus = account.UserInfo.Status;
                IsTrialAccount = account.UserInfo.IsTrial == "1";

                string expiryText = "Unlimited";
                if (account.UserInfo.ExpDate != null && long.TryParse(account.UserInfo.ExpDate, out var expTimestamp))
                {
                    var expDate = DateTimeOffset.FromUnixTimeSeconds(expTimestamp).LocalDateTime;
                    expiryText = expDate.ToString("MMM dd, yyyy");
                    var daysLeft = (int)Math.Ceiling((expDate - DateTime.Now).TotalDays);
                    if (daysLeft <= 0)
                    {
                        ExpiryPillText = "Expired";
                        ExpirySeverity = "danger";
                    }
                    else
                    {
                        ExpiryPillText = daysLeft == 1 ? "1 day left" : $"{daysLeft} days left";
                        ExpirySeverity = daysLeft <= 3 ? "danger" : (daysLeft <= 14 ? "warning" : "normal");
                    }
                }
                else
                {
                    ExpiryPillText = "Unlimited";
                    ExpirySeverity = "normal";
                }

                AccountSummaryLine = $"Expires {expiryText}  ·  Connections {account.UserInfo.ActiveCons}/{account.UserInfo.MaxConnections}";
            }

            Refresh();
        }

        public void Refresh(int cachedChannels = 0, int cachedMovies = 0, int cachedSeries = 0)
        {
            var history = _settingsService.GetWatchHistory(_account.Id);
            var vodAndSeries = history.Where(h => h.Type == "vod" || h.Type == "series").Take(10).ToList();
            var recentLive = history.Where(h => h.Type == "live").Take(10).ToList();
            var favLive = _settingsService.GetFavorites(_account.Id, "live").Take(12).ToList();

            ContinueWatching = new ObservableCollection<WatchHistoryItem>(vodAndSeries);
            RecentChannels = new ObservableCollection<WatchHistoryItem>(recentLive);
            FavoriteChannels = new ObservableCollection<FavoriteItem>(favLive);

            HasContinueWatching = ContinueWatching.Count > 0;
            HasRecentChannels = RecentChannels.Count > 0;
            HasFavoriteChannels = FavoriteChannels.Count > 0;
            ShowEmptyHistoryBanner = !HasContinueWatching && !HasRecentChannels;

            var summaryParts = new List<string>();
            if (cachedChannels > 0) summaryParts.Add($"{cachedChannels:N0} channels");
            if (cachedMovies > 0) summaryParts.Add($"{cachedMovies:N0} movies");
            if (cachedSeries > 0) summaryParts.Add($"{cachedSeries:N0} series");

            int totalFavs = _settingsService.GetFavorites(_account.Id).Count;
            if (summaryParts.Count > 0)
            {
                if (totalFavs > 0) summaryParts.Add($"{totalFavs} favorites");
                LibrarySummaryLine = string.Join("  ·  ", summaryParts);
            }
            else
            {
                LibrarySummaryLine = totalFavs > 0
                    ? $"{totalFavs} saved favorites  ·  Jump straight back in"
                    : "Your watch activity and pinned channels appear here";
            }
        }

        [RelayCommand]
        private void PlayHistoryItem(WatchHistoryItem? item)
        {
            if (item == null) return;

            var url = ResolveHistoryStreamUrl(item);
            if (string.IsNullOrEmpty(url)) return;

            var title = string.IsNullOrEmpty(item.Subtitle) || item.Subtitle is "Live TV" or "Movie"
                ? item.Name
                : $"{item.Name} - {item.Subtitle}";

            _settingsService.RecordWatchHistory(new WatchHistoryItem
            {
                AccountId = _account.Id,
                StreamId = item.StreamId,
                EpisodeId = item.EpisodeId,
                Name = item.Name,
                Subtitle = item.Subtitle,
                StreamIcon = item.StreamIcon,
                Type = item.Type,
                StreamUrl = url,
                Extension = item.Extension
            });

            Refresh();
            PlayRequested?.Invoke(url, title);
        }

        [RelayCommand]
        private void PlayFavoriteChannel(FavoriteItem? fav)
        {
            if (fav == null) return;
            var format = _settingsService.Settings.DefaultVideoFormat;
            var url = _apiService.GetLiveStreamUrl(fav.StreamId, format);
            _settingsService.RecordWatchHistory(new WatchHistoryItem
            {
                AccountId = _account.Id,
                StreamId = fav.StreamId,
                Name = fav.Name,
                Subtitle = "Live TV",
                StreamIcon = fav.StreamIcon,
                Type = "live",
                StreamUrl = url,
                Extension = format
            });
            Refresh();
            PlayRequested?.Invoke(url, fav.Name);
        }

        [RelayCommand]
        private void ClearHistory()
        {
            _settingsService.ClearWatchHistory(_account.Id);
            Refresh();
        }

        [RelayCommand]
        private void Navigate(string? page)
        {
            if (!string.IsNullOrEmpty(page))
                NavigateRequested?.Invoke(page);
        }

        private string ResolveHistoryStreamUrl(WatchHistoryItem item)
        {
            if (_apiService.IsM3uMode && !string.IsNullOrEmpty(item.StreamUrl))
                return item.StreamUrl;

            return item.Type switch
            {
                "live" when item.StreamId > 0 => _apiService.GetLiveStreamUrl(item.StreamId, _settingsService.Settings.DefaultVideoFormat),
                "vod" when item.StreamId > 0 => _apiService.GetVodStreamUrl(item.StreamId, item.Extension),
                "series" when !string.IsNullOrEmpty(item.EpisodeId) => _apiService.GetSeriesStreamUrl(item.EpisodeId, item.Extension),
                _ => item.StreamUrl
            };
        }
    }
}
