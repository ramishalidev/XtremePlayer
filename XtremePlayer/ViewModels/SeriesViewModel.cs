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
        private bool _showDetail;

        [ObservableProperty]
        private ObservableCollection<SeasonInfo> _seasons = new();

        [ObservableProperty]
        private SeasonInfo? _selectedSeason;

        [ObservableProperty]
        private ObservableCollection<EpisodeInfo> _episodes = new();

        public event Action<string, string>? PlayRequested;

        public SeriesViewModel(XtreamApiService apiService, SettingsService settingsService, string accountId)
        {
            _apiService = apiService;
            _settingsService = settingsService;
            _accountId = accountId;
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
                Categories.Add(new Category { CategoryId = "favorites", CategoryName = "★ Favorites" });
                foreach (var cat in cats)
                    Categories.Add(cat);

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
            SetLoading(true, "Loading series...");
            try
            {
                if (categoryId == "favorites")
                {
                    var favs = _settingsService.GetFavorites(_accountId, "series");
                    if (_allSeries.Count == 0)
                        _allSeries = await _apiService.GetSeriesAsync();

                    var favSeries = _allSeries
                        .Where(s => favs.Any(f => f.StreamId == s.SeriesId))
                        .ToList();

                    SeriesList.Clear();
                    foreach (var s in favSeries)
                    {
                        s.IsFavorite = true;
                        SeriesList.Add(s);
                    }
                }
                else
                {
                    List<SeriesInfo> streams;
                    if (string.IsNullOrEmpty(categoryId))
                    {
                        if (_allSeries.Count == 0)
                            _allSeries = await _apiService.GetSeriesAsync();
                        streams = _allSeries;
                    }
                    else
                    {
                        streams = await _apiService.GetSeriesAsync(categoryId);
                    }

                    SeriesList.Clear();
                    foreach (var s in streams)
                    {
                        s.IsFavorite = _settingsService.IsFavorite(_accountId, s.SeriesId, "series");
                        SeriesList.Add(s);
                    }
                }
                SetLoading(false);
            }
            catch (Exception ex)
            {
                SetError($"Failed to load series: {ex.Message}");
            }
        }

        partial void OnSearchTextChanged(string value)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                if (SelectedCategory != null)
                    _ = LoadSeriesAsync(SelectedCategory.CategoryId);
                return;
            }

            var filtered = _allSeries
                .Where(s => s.Name.Contains(value, StringComparison.OrdinalIgnoreCase))
                .ToList();

            SeriesList.Clear();
            foreach (var s in filtered)
            {
                s.IsFavorite = _settingsService.IsFavorite(_accountId, s.SeriesId, "series");
                SeriesList.Add(s);
            }
        }

        [RelayCommand]
        private async Task ShowSeriesDetailAsync(SeriesInfo? series)
        {
            if (series == null) return;
            SelectedSeries = series;
            ShowDetail = true;

            try
            {
                SeriesDetail = await _apiService.GetSeriesInfoAsync(series.SeriesId);
                Seasons.Clear();
                Episodes.Clear();

                if (SeriesDetail?.Seasons != null)
                {
                    foreach (var season in SeriesDetail.Seasons)
                        Seasons.Add(season);
                    SelectedSeason = Seasons.FirstOrDefault();
                }
            }
            catch
            {
                SeriesDetail = null;
            }
        }

        partial void OnSelectedSeasonChanged(SeasonInfo? value)
        {
            Episodes.Clear();
            if (value != null && SeriesDetail?.Episodes != null)
            {
                var seasonKey = value.SeasonNumber.ToString();
                if (SeriesDetail.Episodes.TryGetValue(seasonKey, out var eps))
                {
                    foreach (var ep in eps)
                        Episodes.Add(ep);
                }
            }
        }

        [RelayCommand]
        private void PlayEpisode(EpisodeInfo? episode)
        {
            if (episode == null) return;
            var url = _apiService.GetSeriesStreamUrl(episode.Id, episode.ContainerExtension);
            var title = $"{SelectedSeries?.Name} - S{episode.Season:D2}E{episode.EpisodeNum:D2} - {episode.Title}";
            PlayRequested?.Invoke(url, title);
        }

        [RelayCommand]
        private void ToggleFavorite(SeriesInfo? series)
        {
            if (series == null) return;

            if (series.IsFavorite)
            {
                _settingsService.RemoveFavorite(_accountId, series.SeriesId, "series");
                series.IsFavorite = false;
            }
            else
            {
                _settingsService.AddFavorite(_accountId, series.SeriesId, series.Name, series.Cover, "series");
                series.IsFavorite = true;
            }

            var idx = SeriesList.IndexOf(series);
            if (idx >= 0)
            {
                SeriesList.RemoveAt(idx);
                SeriesList.Insert(idx, series);
            }
        }

        [RelayCommand]
        private void CloseDetail()
        {
            ShowDetail = false;
        }
    }
}
