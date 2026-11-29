using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using XtremePlayer.Models;
using XtremePlayer.Services;

namespace XtremePlayer.ViewModels
{
    public partial class SeriesViewModel : BaseViewModel
    {
        private readonly XtreamApiService _apiService;
        private readonly SettingsService _settingsService;
        private readonly string _accountId;
        private List<SeriesInfo> _allSeries = new();
        private List<SeriesInfo> _currentCategorySeries = new();
        private CancellationTokenSource? _loadCts;
        private CancellationTokenSource? _detailCts;
        private EpisodeInfo? _currentEpisode;

        [ObservableProperty]
        private ObservableCollection<Category> _categories = new();

        [ObservableProperty]
        private ObservableCollection<SeriesInfo> _seriesList = new();

        [ObservableProperty]
        private Category? _selectedCategory;

        [ObservableProperty]
        private SeriesInfo? _selectedSeries;

        [ObservableProperty]
        private SeriesDetailInfo? _seriesDetail;

        [ObservableProperty]
        private string _searchText = string.Empty;

        [ObservableProperty]
        private string _selectedSort = "Recently Added";

        public IReadOnlyList<string> SortOptions => MediaSortHelper.SortOptions;

        [ObservableProperty]
        private bool _showDetail;

        [ObservableProperty]
        private ObservableCollection<SeasonInfo> _seasons = new();

        [ObservableProperty]
        private SeasonInfo? _selectedSeason;

        [ObservableProperty]
        private ObservableCollection<EpisodeInfo> _episodes = new();

        [ObservableProperty]
        private bool _isEmpty;

        public event Action<string, string>? PlayRequested;

        public SeriesViewModel(XtreamApiService apiService, SettingsService settingsService, string accountId)
        {
            _apiService = apiService;
            _settingsService = settingsService;
            _accountId = accountId;
        }

        public void RefreshFavoriteFlags()
        {
            var favIds = _settingsService.GetFavorites(_accountId, "series").Select(f => f.StreamId).ToHashSet();
            foreach (var s in _allSeries)
                s.IsFavorite = favIds.Contains(s.SeriesId);
            foreach (var s in SeriesList)
                s.IsFavorite = favIds.Contains(s.SeriesId);

            if (SelectedCategory?.CategoryId == "favorites")
                _ = LoadSeriesAsync("favorites");
        }

        [RelayCommand]
        public async Task RefreshAsync()
        {
            _apiService.ClearCache();
            _allSeries.Clear();
            await LoadCategoriesAsync();
        }

        [RelayCommand]
        public async Task LoadCategoriesAsync()
        {
            SetLoading(true, "Loading categories...");
            try
            {
                var cats = await _apiService.GetSeriesCategoriesAsync();
                Categories.Clear();
                Categories.Add(new Category { CategoryId = "", CategoryName = "All Series" });
                Categories.Add(new Category { CategoryId = "favorites", CategoryName = "Favorites" });
                foreach (var cat in cats)
                {
                    cat.CategoryName = cat.CategoryName.Trim();
                    Categories.Add(cat);
                }

                SelectedCategory = Categories.FirstOrDefault();
                SetLoading(false);
            }
            catch (Exception ex)
            {
                SetError($"Failed to load categories: {ex.Message}");
            }
        }

        partial void OnSelectedCategoryChanged(Category? value)
        {
            if (value != null)
            {
                ShowDetail = false;
                _ = LoadSeriesAsync(value.CategoryId);
            }
        }

        private async Task LoadSeriesAsync(string categoryId)
        {
            _loadCts?.Cancel();
            _loadCts?.Dispose();
            var cts = new CancellationTokenSource();
            _loadCts = cts;

            IsEmpty = false;
            SetLoading(true, "Loading series...");
            try
            {
                var favIds = _settingsService.GetFavorites(_accountId, "series")
                    .Select(f => f.StreamId)
                    .ToHashSet();

                List<SeriesInfo> streams;
                if (categoryId == "favorites")
                {
                    if (_allSeries.Count == 0)
                        _allSeries = await _apiService.GetSeriesAsync(null, cts.Token);

                    streams = _allSeries
                        .Where(s => favIds.Contains(s.SeriesId))
                        .ToList();
                }
                else if (string.IsNullOrEmpty(categoryId))
                {
                    if (_allSeries.Count == 0)
                        _allSeries = await _apiService.GetSeriesAsync(null, cts.Token);
                    streams = _allSeries;
                }
                else
                {
                    streams = await _apiService.GetSeriesAsync(categoryId, cts.Token);
                }

                if (cts.Token.IsCancellationRequested) return;

                foreach (var s in streams)
                    s.IsFavorite = favIds.Contains(s.SeriesId);

                if (_allSeries.Count > 0)
                    Category.NormalizeAndPopulateCounts(Categories, _allSeries, s => s.CategoryId, favIds.Count);
                else if (!string.IsNullOrEmpty(categoryId) && categoryId != "favorites")
                {
                    var activeCat = Categories.FirstOrDefault(c => c.CategoryId == categoryId);
                    if (activeCat != null) activeCat.StreamCount = streams.Count;
                }

                _currentCategorySeries = streams;
                SetLoading(false);
                ApplyFilter();
            }
            catch (OperationCanceledException)
            {
                // Superseded by a newer category selection
            }
            catch (Exception ex)
            {
                if (!cts.Token.IsCancellationRequested)
                    SetError($"Failed to load series: {ex.Message}");
            }
        }

        partial void OnSearchTextChanged(string value)
        {
            ApplyFilter();
        }

        partial void OnSelectedSortChanged(string value)
        {
            ApplyFilter();
        }

        private void ApplyFilter()
        {
            var source = _currentCategorySeries;
            IEnumerable<SeriesInfo> filtered = string.IsNullOrWhiteSpace(SearchText)
                ? source
                : source.Where(s => s.Name.Contains(SearchText, StringComparison.OrdinalIgnoreCase));

            filtered = MediaSortHelper.ApplySort(
                filtered,
                SelectedSort,
                s => s.Name,
                s => s.LastModified,
                s => s.Rating5Based,
                s => s.Rating,
                s => s.ReleaseDate);

            SeriesList = new ObservableCollection<SeriesInfo>(filtered);
            IsEmpty = !IsLoading && !HasError && SeriesList.Count == 0;
        }

        [RelayCommand]
        private async Task ShowSeriesDetailAsync(SeriesInfo? series)
        {
            if (series == null) return;

            _detailCts?.Cancel();
            _detailCts?.Dispose();
            var cts = new CancellationTokenSource();
            _detailCts = cts;

            SeriesDetail = null;
            Seasons.Clear();
            Episodes.Clear();
            SelectedSeries = series;
            ShowDetail = true;

            try
            {
                var detail = await _apiService.GetSeriesInfoAsync(series.SeriesId, cts.Token);
                if (cts.Token.IsCancellationRequested) return;

                SeriesDetail = detail;
                if (detail == null) return;

                var seasonList = detail.Seasons?.Count > 0
                    ? detail.Seasons
                    : BuildFallbackSeasons(detail.Episodes);

                foreach (var season in seasonList)
                    Seasons.Add(season);

                SelectedSeason = Seasons.FirstOrDefault();
            }
            catch (OperationCanceledException)
            {
                // Superseded
            }
            catch
            {
                if (!cts.Token.IsCancellationRequested)
                    SeriesDetail = null;
            }
        }

        private static List<SeasonInfo> BuildFallbackSeasons(Dictionary<string, List<EpisodeInfo>>? episodes)
        {
            if (episodes == null || episodes.Count == 0) return new();

            return episodes
                .Select(kvp => new
                {
                    Key = kvp.Key,
                    Num = int.TryParse(kvp.Key, out var n) ? n : 0,
                    Count = kvp.Value?.Count ?? 0
                })
                .OrderBy(x => x.Num)
                .Select(x => new SeasonInfo
                {
                    SeasonNumber = x.Num,
                    Name = x.Num > 0 ? $"Season {x.Num}" : $"Season {x.Key}",
                    EpisodeCount = x.Count
                })
                .ToList();
        }

        partial void OnSelectedSeasonChanged(SeasonInfo? value)
        {
            Episodes.Clear();
            if (value == null || SeriesDetail?.Episodes == null) return;

            var seasonKey = value.SeasonNumber.ToString();
            if (SeriesDetail.Episodes.TryGetValue(seasonKey, out var eps))
            {
                foreach (var ep in eps)
                    Episodes.Add(ep);
                return;
            }

            foreach (var ep in SeriesDetail.Episodes.Values.SelectMany(list => list).Where(e => e.Season == value.SeasonNumber))
                Episodes.Add(ep);
        }

        public int CachedSeriesCount => _allSeries.Count;

        public async Task OpenFavoriteSeriesAsync(int seriesId, string name, string cover)
        {
            if (Categories.Count == 0)
                await LoadCategoriesAsync();

            var match = _allSeries.FirstOrDefault(s => s.SeriesId == seriesId)
                        ?? new SeriesInfo { SeriesId = seriesId, Name = name, Cover = cover };
            await ShowSeriesDetailAsync(match);
        }

        [RelayCommand]
        private void PlayEpisode(EpisodeInfo? episode)
        {
            if (episode == null) return;
            _currentEpisode = episode;
            var url = _apiService.GetSeriesStreamUrl(episode.Id, episode.ContainerExtension);
            var epLabel = $"S{episode.Season:D2}E{episode.EpisodeNum:D2}";
            var seriesTitle = SelectedSeries?.Name ?? "Series";
            var title = $"{seriesTitle} - {epLabel} - {episode.Title}";
            _settingsService.RecordWatchHistory(new WatchHistoryItem
            {
                AccountId = _accountId,
                StreamId = SelectedSeries?.SeriesId ?? 0,
                EpisodeId = episode.Id,
                Name = seriesTitle,
                Subtitle = $"{epLabel} · {episode.Title}",
                StreamIcon = SelectedSeries?.Cover ?? string.Empty,
                Type = "series",
                StreamUrl = url,
                Extension = episode.ContainerExtension
            });
            PlayRequested?.Invoke(url, title);
        }

        public string? GetNextEpisodeTitle()
        {
            if (_currentEpisode == null || SeriesDetail?.Episodes == null) return null;

            var currentIdx = Episodes.IndexOf(_currentEpisode);
            if (currentIdx >= 0 && currentIdx + 1 < Episodes.Count)
            {
                var next = Episodes[currentIdx + 1];
                return $"S{next.Season:D2}E{next.EpisodeNum:D2} · {next.Title}";
            }

            if (SelectedSeason != null)
            {
                var seasonIdx = Seasons.IndexOf(SelectedSeason);
                if (seasonIdx >= 0 && seasonIdx + 1 < Seasons.Count)
                {
                    var nextSeason = Seasons[seasonIdx + 1];
                    var key = nextSeason.SeasonNumber.ToString();
                    if (SeriesDetail.Episodes.TryGetValue(key, out var nextEps) && nextEps.Count > 0)
                    {
                        var first = nextEps[0];
                        return $"S{first.Season:D2}E{first.EpisodeNum:D2} · {first.Title}";
                    }
                }
            }

            return null;
        }

        public bool TryPlayNextEpisode()
        {
            if (_currentEpisode == null || SeriesDetail?.Episodes == null) return false;

            var currentIdx = Episodes.IndexOf(_currentEpisode);
            if (currentIdx >= 0 && currentIdx + 1 < Episodes.Count)
            {
                PlayEpisode(Episodes[currentIdx + 1]);
                return true;
            }

            if (SelectedSeason != null)
            {
                var seasonIdx = Seasons.IndexOf(SelectedSeason);
                if (seasonIdx >= 0 && seasonIdx + 1 < Seasons.Count)
                {
                    SelectedSeason = Seasons[seasonIdx + 1];
                    if (Episodes.Count > 0)
                    {
                        PlayEpisode(Episodes[0]);
                        return true;
                    }
                }
            }

            return false;
        }

        [RelayCommand]
        private void ToggleFavorite(SeriesInfo? series)
        {
            if (series == null) return;

            if (series.IsFavorite)
            {
                _settingsService.RemoveFavorite(_accountId, series.SeriesId, "series");
                series.IsFavorite = false;

                if (SelectedCategory?.CategoryId == "favorites")
                {
                    _currentCategorySeries.Remove(series);
                    SeriesList.Remove(series);
                }
            }
            else
            {
                _settingsService.AddFavorite(_accountId, series.SeriesId, series.Name, series.Cover, "series");
                series.IsFavorite = true;
            }
        }

        [RelayCommand]
        private void CloseDetail()
        {
            ShowDetail = false;
        }
    }
}
