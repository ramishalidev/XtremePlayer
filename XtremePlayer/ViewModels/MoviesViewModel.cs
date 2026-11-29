using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using XtremePlayer.Models;
using XtremePlayer.Services;

namespace XtremePlayer.ViewModels
{
    public partial class MoviesViewModel : BaseViewModel
    {
        private readonly XtreamApiService _apiService;
        private readonly SettingsService _settingsService;
        private readonly string _accountId;
        private List<VodInfo> _allMovies = new();
        private List<VodInfo> _currentCategoryMovies = new();
        private CancellationTokenSource? _loadCts;
        private CancellationTokenSource? _detailCts;

        [ObservableProperty]
        private ObservableCollection<Category> _categories = new();

        [ObservableProperty]
        private ObservableCollection<VodInfo> _movies = new();

        [ObservableProperty]
        private Category? _selectedCategory;

        [ObservableProperty]
        private VodInfo? _selectedMovie;

        [ObservableProperty]
        private VodDetailInfo? _movieDetail;

        [ObservableProperty]
        private string _searchText = string.Empty;

        [ObservableProperty]
        private string _selectedSort = "Recently Added";

        public IReadOnlyList<string> SortOptions => MediaSortHelper.SortOptions;

        [ObservableProperty]
        private bool _showDetail;

        [ObservableProperty]
        private bool _isEmpty;

        public event Action<string, string>? PlayRequested;

        public MoviesViewModel(XtreamApiService apiService, SettingsService settingsService, string accountId)
        {
            _apiService = apiService;
            _settingsService = settingsService;
            _accountId = accountId;
        }

        public void RefreshFavoriteFlags()
        {
            var favIds = _settingsService.GetFavorites(_accountId, "vod").Select(f => f.StreamId).ToHashSet();
            foreach (var m in _allMovies)
                m.IsFavorite = favIds.Contains(m.StreamId);
            foreach (var m in Movies)
                m.IsFavorite = favIds.Contains(m.StreamId);

            if (SelectedCategory?.CategoryId == "favorites")
                _ = LoadMoviesAsync("favorites");
        }

        [RelayCommand]
        public async Task RefreshAsync()
        {
            _apiService.ClearCache();
            _allMovies.Clear();
            await LoadCategoriesAsync();
        }

        [RelayCommand]
        public async Task LoadCategoriesAsync()
        {
            SetLoading(true, "Loading categories...");
            try
            {
                var cats = await _apiService.GetVodCategoriesAsync();
                Categories.Clear();
                Categories.Add(new Category { CategoryId = "", CategoryName = "All Movies" });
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
                _ = LoadMoviesAsync(value.CategoryId);
            }
        }

        private async Task LoadMoviesAsync(string categoryId)
        {
            _loadCts?.Cancel();
            _loadCts?.Dispose();
            var cts = new CancellationTokenSource();
            _loadCts = cts;

            IsEmpty = false;
            SetLoading(true, "Loading movies...");
            try
            {
                var favIds = _settingsService.GetFavorites(_accountId, "vod")
                    .Select(f => f.StreamId)
                    .ToHashSet();

                List<VodInfo> streams;
                if (categoryId == "favorites")
                {
                    if (_allMovies.Count == 0)
                        _allMovies = await _apiService.GetVodStreamsAsync(null, cts.Token);

                    streams = _allMovies
                        .Where(m => favIds.Contains(m.StreamId))
                        .ToList();
                }
                else if (string.IsNullOrEmpty(categoryId))
                {
                    if (_allMovies.Count == 0)
                        _allMovies = await _apiService.GetVodStreamsAsync(null, cts.Token);
                    streams = _allMovies;
                }
                else
                {
                    streams = await _apiService.GetVodStreamsAsync(categoryId, cts.Token);
                }

                if (cts.Token.IsCancellationRequested) return;

                foreach (var m in streams)
                    m.IsFavorite = favIds.Contains(m.StreamId);

                if (_allMovies.Count > 0)
                    Category.NormalizeAndPopulateCounts(Categories, _allMovies, m => m.CategoryId, favIds.Count);
                else if (!string.IsNullOrEmpty(categoryId) && categoryId != "favorites")
                {
                    var activeCat = Categories.FirstOrDefault(c => c.CategoryId == categoryId);
                    if (activeCat != null) activeCat.StreamCount = streams.Count;
                }

                _currentCategoryMovies = streams;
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
                    SetError($"Failed to load movies: {ex.Message}");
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
            var source = _currentCategoryMovies;
            IEnumerable<VodInfo> filtered = string.IsNullOrWhiteSpace(SearchText)
                ? source
                : source.Where(m => m.Name.Contains(SearchText, StringComparison.OrdinalIgnoreCase));

            filtered = MediaSortHelper.ApplySort(
                filtered,
                SelectedSort,
                m => m.Name,
                m => m.Added,
                m => m.Rating5Based,
                m => m.Rating,
                _ => null);

            Movies = new ObservableCollection<VodInfo>(filtered);
            IsEmpty = !IsLoading && !HasError && Movies.Count == 0;
        }

        [RelayCommand]
        private async Task ShowMovieDetailAsync(VodInfo? movie)
        {
            if (movie == null) return;

            _detailCts?.Cancel();
            _detailCts?.Dispose();
            var cts = new CancellationTokenSource();
            _detailCts = cts;

            MovieDetail = null;
            SelectedMovie = movie;
            ShowDetail = true;

            try
            {
                var detail = await _apiService.GetVodInfoAsync(movie.StreamId, cts.Token);
                if (!cts.Token.IsCancellationRequested)
                    MovieDetail = detail;
            }
            catch (OperationCanceledException)
            {
                // Superseded
            }
            catch
            {
                if (!cts.Token.IsCancellationRequested)
                    MovieDetail = null;
            }
        }

        public int CachedMovieCount => _allMovies.Count;

        public async Task OpenFavoriteMovieAsync(int streamId, string name, string icon)
        {
            if (Categories.Count == 0)
                await LoadCategoriesAsync();

            var match = _allMovies.FirstOrDefault(m => m.StreamId == streamId)
                        ?? new VodInfo { StreamId = streamId, Name = name, StreamIcon = icon };
            await ShowMovieDetailAsync(match);
        }

        [RelayCommand]
        private void PlayMovie(VodInfo? movie)
        {
            if (movie == null) return;
            var url = _apiService.GetVodStreamUrl(movie.StreamId, movie.ContainerExtension);
            _settingsService.RecordWatchHistory(new WatchHistoryItem
            {
                AccountId = _accountId,
                StreamId = movie.StreamId,
                Name = movie.Name,
                Subtitle = "Movie",
                StreamIcon = movie.StreamIcon,
                Type = "vod",
                StreamUrl = url,
                Extension = movie.ContainerExtension
            });
            PlayRequested?.Invoke(url, movie.Name);
        }

        [RelayCommand]
        private void ToggleFavorite(VodInfo? movie)
        {
            if (movie == null) return;

            if (movie.IsFavorite)
            {
                _settingsService.RemoveFavorite(_accountId, movie.StreamId, "vod");
                movie.IsFavorite = false;

                if (SelectedCategory?.CategoryId == "favorites")
                {
                    _currentCategoryMovies.Remove(movie);
                    Movies.Remove(movie);
                }
            }
            else
            {
                _settingsService.AddFavorite(_accountId, movie.StreamId, movie.Name, movie.StreamIcon, "vod", movie.ContainerExtension);
                movie.IsFavorite = true;
            }
        }

        [RelayCommand]
        private void CloseDetail()
        {
            ShowDetail = false;
        }
    }
}
