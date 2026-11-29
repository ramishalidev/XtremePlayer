using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using XtremePlayer.Models;
using XtremePlayer.Services;

namespace XtremePlayer.ViewModels
{
    public partial class LiveTvViewModel : BaseViewModel
    {
        private readonly XtreamApiService _apiService;
        private readonly SettingsService _settingsService;
        private readonly string _accountId;
        private List<Channel> _allChannels = new();
        private List<Channel> _currentCategoryChannels = new();
        private CancellationTokenSource? _loadCts;
        private CancellationTokenSource? _epgCts;
        private string? _pendingCategoryId;

        [ObservableProperty]
        private ObservableCollection<Category> _categories = new();

        [ObservableProperty]
        private ObservableCollection<Channel> _channels = new();

        [ObservableProperty]
        private Category? _selectedCategory;

        [ObservableProperty]
        private Channel? _selectedChannel;

        [ObservableProperty]
        private string _searchText = string.Empty;

        [ObservableProperty]
        private ObservableCollection<EpgListing> _epgListings = new();

        [ObservableProperty]
        private EpgListing? _currentEpg;

        [ObservableProperty]
        private EpgListing? _nextEpg;

        [ObservableProperty]
        private bool _showEpg;

        [ObservableProperty]
        private bool _isEpgVisible;

        [ObservableProperty]
        private bool _isEmpty;

        private bool? _manualEpgState;

        public bool IsEpgAvailable => ShowEpg && !_apiService.IsM3uMode;

        public event Action<string, string>? PlayRequested; // streamUrl, channelName

        public LiveTvViewModel(XtreamApiService apiService, SettingsService settingsService, string accountId)
        {
            _apiService = apiService;
            _settingsService = settingsService;
            _accountId = accountId;
            _showEpg = settingsService.Settings.ShowEpg;
        }

        public void RefreshSettings()
        {
            ShowEpg = _settingsService.Settings.ShowEpg;
            OnPropertyChanged(nameof(IsEpgAvailable));
            UpdateEpgVisibility();
            if (SelectedChannel != null && IsEpgAvailable)
                _ = LoadEpgAsync(SelectedChannel.StreamId);
        }

        partial void OnShowEpgChanged(bool value)
        {
            OnPropertyChanged(nameof(IsEpgAvailable));
            UpdateEpgVisibility();
        }

        [RelayCommand]
        private void ToggleEpgPanel()
        {
            if (!IsEpgAvailable) return;
            _manualEpgState = !IsEpgVisible;
            UpdateEpgVisibility();
        }

        private void UpdateEpgVisibility()
        {
            if (!IsEpgAvailable)
            {
                IsEpgVisible = false;
                return;
            }

            IsEpgVisible = _manualEpgState ?? (EpgListings.Count > 0 || CurrentEpg != null);
        }

        public void RefreshFavoriteFlags()
        {
            var favIds = _settingsService.GetFavorites(_accountId, "live").Select(f => f.StreamId).ToHashSet();
            foreach (var ch in _allChannels)
                ch.IsFavorite = favIds.Contains(ch.StreamId);
            foreach (var ch in Channels)
                ch.IsFavorite = favIds.Contains(ch.StreamId);

            if (SelectedCategory?.CategoryId == "favorites")
                _ = LoadChannelsAsync("favorites");
        }

        public void SelectFavoritesCategory()
        {
            var favCat = Categories.FirstOrDefault(c => c.CategoryId == "favorites");
            if (favCat != null)
            {
                SelectedCategory = favCat;
            }
            else
            {
                _pendingCategoryId = "favorites";
                if (Categories.Count == 0)
                    _ = LoadCategoriesAsync();
            }
        }

        [RelayCommand]
        public async Task RefreshAsync()
        {
            _apiService.ClearCache();
            _allChannels.Clear();
            await LoadCategoriesAsync();
        }

        [RelayCommand]
        public async Task LoadCategoriesAsync()
        {
            OnPropertyChanged(nameof(IsEpgAvailable));
            UpdateEpgVisibility();
            SetLoading(true, "Loading categories...");
            try
            {
                var cats = await _apiService.GetLiveCategoriesAsync();
                Categories.Clear();
                Categories.Add(new Category { CategoryId = "", CategoryName = "All Channels" });
                Categories.Add(new Category { CategoryId = "favorites", CategoryName = "Favorites" });
                foreach (var cat in cats)
                {
                    cat.CategoryName = cat.CategoryName.Trim();
                    Categories.Add(cat);
                }

                var targetId = _pendingCategoryId;
                _pendingCategoryId = null;
                SelectedCategory = targetId != null
                    ? Categories.FirstOrDefault(c => c.CategoryId == targetId) ?? Categories.FirstOrDefault()
                    : Categories.FirstOrDefault();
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
                _ = LoadChannelsAsync(value.CategoryId);
        }

        private async Task LoadChannelsAsync(string categoryId)
        {
            _loadCts?.Cancel();
            _loadCts?.Dispose();
            var cts = new CancellationTokenSource();
            _loadCts = cts;

            IsEmpty = false;
            SetLoading(true, "Loading channels...");
            try
            {
                var favIds = _settingsService.GetFavorites(_accountId, "live")
                    .Select(f => f.StreamId)
                    .ToHashSet();

                List<Channel> streams;
                if (categoryId == "favorites")
                {
                    if (_allChannels.Count == 0)
                        _allChannels = await _apiService.GetLiveStreamsAsync(null, cts.Token);

                    streams = _allChannels
                        .Where(c => favIds.Contains(c.StreamId))
                        .ToList();
                }
                else if (string.IsNullOrEmpty(categoryId))
                {
                    if (_allChannels.Count == 0)
                        _allChannels = await _apiService.GetLiveStreamsAsync(null, cts.Token);
                    streams = _allChannels;
                }
                else
                {
                    streams = await _apiService.GetLiveStreamsAsync(categoryId, cts.Token);
                }

                if (cts.Token.IsCancellationRequested) return;

                var catNames = Categories
                    .Where(c => !string.IsNullOrEmpty(c.CategoryId) && c.CategoryId != "favorites")
                    .GroupBy(c => c.CategoryId)
                    .ToDictionary(g => g.Key, g => g.First().CategoryName);

                foreach (var ch in streams)
                {
                    ch.IsFavorite = favIds.Contains(ch.StreamId);
                    if (string.IsNullOrEmpty(ch.CategoryName) && catNames.TryGetValue(ch.CategoryId, out var cName))
                        ch.CategoryName = cName;
                }

                if (_allChannels.Count > 0)
                    Category.NormalizeAndPopulateCounts(Categories, _allChannels, c => c.CategoryId, favIds.Count);
                else if (!string.IsNullOrEmpty(categoryId) && categoryId != "favorites")
                {
                    var activeCat = Categories.FirstOrDefault(c => c.CategoryId == categoryId);
                    if (activeCat != null) activeCat.StreamCount = streams.Count;
                }

                _currentCategoryChannels = streams;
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
                    SetError($"Failed to load channels: {ex.Message}");
            }
        }

        partial void OnSearchTextChanged(string value)
        {
            ApplyFilter();
        }

        private void ApplyFilter()
        {
            var source = _currentCategoryChannels;
            IEnumerable<Channel> filtered = string.IsNullOrWhiteSpace(SearchText)
                ? source
                : source.Where(c => c.Name.Contains(SearchText, StringComparison.OrdinalIgnoreCase));

            Channels = new ObservableCollection<Channel>(filtered);
            IsEmpty = !IsLoading && !HasError && Channels.Count == 0;
        }

        partial void OnSelectedChannelChanged(Channel? value)
        {
            // Clear a manual "show" peek when switching channels; keep an explicit "hide"
            if (_manualEpgState == true)
                _manualEpgState = null;

            if (value != null && IsEpgAvailable)
            {
                _ = LoadEpgAsync(value.StreamId);
            }
            else
            {
                _epgCts?.Cancel();
                EpgListings.Clear();
                CurrentEpg = null;
                NextEpg = null;
                UpdateEpgVisibility();
            }
        }

        private async Task LoadEpgAsync(int streamId)
        {
            _epgCts?.Cancel();
            _epgCts?.Dispose();
            var cts = new CancellationTokenSource();
            _epgCts = cts;

            EpgListings.Clear();
            CurrentEpg = null;
            NextEpg = null;
            UpdateEpgVisibility();

            try
            {
                var epg = await _apiService.GetEpgAsync(streamId, cancellationToken: cts.Token);
                if (cts.Token.IsCancellationRequested) return;

                if (epg?.Listings != null)
                {
                    _ = int.TryParse(_settingsService.Settings.EpgTimeshiftHours, out var timeshiftHours);
                    foreach (var listing in epg.Listings)
                        listing.TimeshiftHours = timeshiftHours;

                    EpgListings = new ObservableCollection<EpgListing>(epg.Listings);
                    CurrentEpg = epg.Listings.FirstOrDefault(l => l.IsCurrentlyPlaying);
                    NextEpg = epg.Listings.FirstOrDefault(l => l.StartTimestamp > (CurrentEpg?.StopTimestamp ?? 0));

                    if (SelectedChannel != null && SelectedChannel.StreamId == streamId)
                    {
                        SelectedChannel.NowPlayingTitle = CurrentEpg?.Title ?? string.Empty;
                        SelectedChannel.NowPlayingProgress = (CurrentEpg?.Progress ?? 0) * 100.0;
                    }
                }
            }
            catch (OperationCanceledException)
            {
                // Superseded by a newer channel selection
            }
            catch
            {
                // EPG is optional, don't show error
            }
            finally
            {
                if (!cts.Token.IsCancellationRequested)
                    UpdateEpgVisibility();
            }
        }

        public int CachedChannelCount => _allChannels.Count;

        [RelayCommand]
        private void PlayChannel(Channel? channel)
        {
            if (channel == null) return;
            var format = _settingsService.Settings.DefaultVideoFormat;
            var url = _apiService.GetLiveStreamUrl(channel.StreamId, format);
            _settingsService.RecordWatchHistory(new WatchHistoryItem
            {
                AccountId = _accountId,
                StreamId = channel.StreamId,
                Name = channel.Name,
                Subtitle = "Live TV",
                StreamIcon = channel.StreamIcon,
                Type = "live",
                StreamUrl = url,
                Extension = format
            });
            PlayRequested?.Invoke(url, channel.Name);
        }

        [RelayCommand]
        private void ToggleFavorite(Channel? channel)
        {
            if (channel == null) return;

            if (channel.IsFavorite)
            {
                _settingsService.RemoveFavorite(_accountId, channel.StreamId, "live");
                channel.IsFavorite = false;

                if (SelectedCategory?.CategoryId == "favorites")
                {
                    _currentCategoryChannels.Remove(channel);
                    Channels.Remove(channel);
                }
            }
            else
            {
                _settingsService.AddFavorite(_accountId, channel.StreamId, channel.Name, channel.StreamIcon, "live");
                channel.IsFavorite = true;
            }
        }
    }
}
