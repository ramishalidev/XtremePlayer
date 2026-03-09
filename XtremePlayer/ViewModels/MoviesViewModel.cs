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
        private bool _showDetail;

        public event Action<string, string>? PlayRequested;

        public MoviesViewModel(XtreamApiService apiService, SettingsService settingsService, string accountId)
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
                var cats = await _apiService.GetVodCategoriesAsync();
                Categories.Clear();
                Categories.Add(new Category { CategoryId = "", CategoryName = "All Movies" });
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
                _ = LoadMoviesAsync(value.CategoryId);
            }
        }

        private async Task LoadMoviesAsync(string categoryId)
        {
            SetLoading(true, "Loading movies...");
            try
            {
                if (categoryId == "favorites")
                {
                    var favs = _settingsService.GetFavorites(_accountId, "vod");
                    if (_allMovies.Count == 0)
                        _allMovies = await _apiService.GetVodStreamsAsync();

                    var favMovies = _allMovies
                        .Where(m => favs.Any(f => f.StreamId == m.StreamId))
                        .ToList();

                    Movies.Clear();
                    foreach (var m in favMovies)
                    {
                        m.IsFavorite = true;
                        Movies.Add(m);
                    }
                }
                else
                {
                    List<VodInfo> streams;
                    if (string.IsNullOrEmpty(categoryId))
                    {
                        if (_allMovies.Count == 0)
                            _allMovies = await _apiService.GetVodStreamsAsync();
                        streams = _allMovies;
                    }
                    else
                    {
                        streams = await _apiService.GetVodStreamsAsync(categoryId);
                    }

                    Movies.Clear();
                    foreach (var m in streams)
                    {
                        m.IsFavorite = _settingsService.IsFavorite(_accountId, m.StreamId, "vod");
                        Movies.Add(m);
                    }
                }
                SetLoading(false);
            }
            catch (Exception ex)
            {
                SetError($"Failed to load movies: {ex.Message}");
            }
        }

        partial void OnSearchTextChanged(string value)
        {
            FilterMovies();
        }

        private void FilterMovies()
        {
            if (string.IsNullOrWhiteSpace(SearchText))
            {
                if (SelectedCategory != null)
                    _ = LoadMoviesAsync(SelectedCategory.CategoryId);
                return;
            }

            var filtered = _allMovies
                .Where(m => m.Name.Contains(SearchText, StringComparison.OrdinalIgnoreCase))
                .ToList();

            Movies.Clear();
            foreach (var m in filtered)
            {
                m.IsFavorite = _settingsService.IsFavorite(_accountId, m.StreamId, "vod");
                Movies.Add(m);
            }
        }

        [RelayCommand]
        private async Task ShowMovieDetailAsync(VodInfo? movie)
        {
            if (movie == null) return;
            SelectedMovie = movie;
            ShowDetail = true;

            try
            {
                MovieDetail = await _apiService.GetVodInfoAsync(movie.StreamId);
            }
            catch
            {
                MovieDetail = null;
            }
        }

        [RelayCommand]
        private void PlayMovie(VodInfo? movie)
        {
            if (movie == null) return;
            var url = _apiService.GetVodStreamUrl(movie.StreamId, movie.ContainerExtension);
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
            }
            else
            {
                _settingsService.AddFavorite(_accountId, movie.StreamId, movie.Name, movie.StreamIcon, "vod");
                movie.IsFavorite = true;
            }

            var idx = Movies.IndexOf(movie);
            if (idx >= 0)
            {
                Movies.RemoveAt(idx);
                Movies.Insert(idx, movie);
            }
        }

        [RelayCommand]
        private void CloseDetail()
        {
            ShowDetail = false;
        }
    }
}
