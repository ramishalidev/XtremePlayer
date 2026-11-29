using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using XtremePlayer.Models;
using XtremePlayer.Services;

namespace XtremePlayer.ViewModels
{
    public partial class FavoritesViewModel : BaseViewModel
    {
        private readonly SettingsService _settingsService;
        private readonly XtreamApiService _apiService;
        private readonly string _accountId;

        [ObservableProperty]
        private string _selectedTab = "live";

        [ObservableProperty]
        private string _searchText = string.Empty;

        [ObservableProperty]
        private ObservableCollection<FavoriteItem> _filteredItems = new();

        [ObservableProperty]
        private int _channelsCount;

        [ObservableProperty]
        private int _moviesCount;

        [ObservableProperty]
        private int _seriesCount;

        [ObservableProperty]
        private bool _isEmpty;

        public bool IsChannelsTab => SelectedTab == "live";
        public bool IsMoviesTab => SelectedTab == "vod";
        public bool IsSeriesTab => SelectedTab == "series";

        public string ChannelsTabLabel => $"Channels ({ChannelsCount})";
        public string MoviesTabLabel => $"Movies ({MoviesCount})";
        public string SeriesTabLabel => $"TV Series ({SeriesCount})";

        public string EmptyTitle => SelectedTab switch
        {
            "vod" => "No favorite movies yet",
            "series" => "No favorite TV series yet",
            _ => "No favorite channels yet"
        };

        public string EmptySubtitle => SelectedTab switch
        {
            "vod" => "Star any movie card to save it here for quick viewing.",
            "series" => "Star any TV series card to save it here for quick viewing.",
            _ => "Star any Live TV channel to pin it here for one-click playback."
        };

        public string EmptyActionLabel => SelectedTab switch
        {
            "vod" => "Browse Movies",
            "series" => "Browse TV Series",
            _ => "Browse Live TV"
        };

        public event Action<string, string>? PlayRequested;
        public event Action<FavoriteItem>? OpenMovieRequested;
        public event Action<FavoriteItem>? OpenSeriesRequested;
        public event Action<string>? NavigateRequested;
        public event Action? FavoritesChanged;

        public FavoritesViewModel(XtreamApiService apiService, SettingsService settingsService, string accountId)
        {
            _apiService = apiService;
            _settingsService = settingsService;
            _accountId = accountId;
            Refresh();
        }

        public void Refresh()
        {
            var all = _settingsService.GetFavorites(_accountId);
            ChannelsCount = all.Count(f => f.Type == "live");
            MoviesCount = all.Count(f => f.Type == "vod");
            SeriesCount = all.Count(f => f.Type == "series");

            OnPropertyChanged(nameof(ChannelsTabLabel));
            OnPropertyChanged(nameof(MoviesTabLabel));
            OnPropertyChanged(nameof(SeriesTabLabel));

            var forTab = all.Where(f => f.Type == SelectedTab);
            if (!string.IsNullOrWhiteSpace(SearchText))
                forTab = forTab.Where(f => f.Name.Contains(SearchText, StringComparison.OrdinalIgnoreCase));

            FilteredItems = new ObservableCollection<FavoriteItem>(forTab);
            IsEmpty = FilteredItems.Count == 0;
        }

        partial void OnSelectedTabChanged(string value)
        {
            OnPropertyChanged(nameof(IsChannelsTab));
            OnPropertyChanged(nameof(IsMoviesTab));
            OnPropertyChanged(nameof(IsSeriesTab));
            OnPropertyChanged(nameof(EmptyTitle));
            OnPropertyChanged(nameof(EmptySubtitle));
            OnPropertyChanged(nameof(EmptyActionLabel));
            Refresh();
        }

        partial void OnSearchTextChanged(string value)
        {
            Refresh();
        }

        [RelayCommand]
        private void SelectTab(string? tab)
        {
            if (!string.IsNullOrEmpty(tab))
                SelectedTab = tab;
        }

        [RelayCommand]
        private void OpenItem(FavoriteItem? item)
        {
            if (item == null) return;

            switch (item.Type)
            {
                case "live":
                    var format = _settingsService.Settings.DefaultVideoFormat;
                    var url = _apiService.GetLiveStreamUrl(item.StreamId, format);
                    _settingsService.RecordWatchHistory(new WatchHistoryItem
                    {
                        AccountId = _accountId,
                        StreamId = item.StreamId,
                        Name = item.Name,
                        Subtitle = "Live TV",
                        StreamIcon = item.StreamIcon,
                        Type = "live",
                        StreamUrl = url,
                        Extension = format
                    });
                    PlayRequested?.Invoke(url, item.Name);
                    break;

                case "vod":
                    OpenMovieRequested?.Invoke(item);
                    break;

                case "series":
                    OpenSeriesRequested?.Invoke(item);
                    break;
            }
        }

        [RelayCommand]
        private void RemoveFavorite(FavoriteItem? item)
        {
            if (item == null) return;
            _settingsService.RemoveFavorite(_accountId, item.StreamId, item.Type);
            Refresh();
            FavoritesChanged?.Invoke();
        }

        [RelayCommand]
        private void GoToBrowse()
        {
            var page = SelectedTab switch
            {
                "vod" => "Movies",
                "series" => "Series",
                _ => "LiveTV"
            };
            NavigateRequested?.Invoke(page);
        }
    }
}
