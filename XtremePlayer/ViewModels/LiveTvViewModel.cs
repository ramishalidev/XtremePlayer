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

        public event Action<string, string>? PlayRequested; // streamUrl, channelName

        public LiveTvViewModel(XtreamApiService apiService, SettingsService settingsService, string accountId)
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
                var cats = await _apiService.GetLiveCategoriesAsync();
                Categories.Clear();
                Categories.Add(new Category { CategoryId = "", CategoryName = "All Channels" });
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
                _ = LoadChannelsAsync(value.CategoryId);
        }

        private async Task LoadChannelsAsync(string categoryId)
        {
            SetLoading(true, "Loading channels...");
            try
            {
                if (categoryId == "favorites")
                {
                    var favs = _settingsService.GetFavorites(_accountId, "live");
                    if (_allChannels.Count == 0)
                        _allChannels = await _apiService.GetLiveStreamsAsync();

                    var favChannels = _allChannels
                        .Where(c => favs.Any(f => f.StreamId == c.StreamId))
                        .ToList();

                    Channels.Clear();
                    foreach (var ch in favChannels)
                    {
                        ch.IsFavorite = true;
                        Channels.Add(ch);
                    }
                }
                else
                {
                    List<Channel> streams;
                    if (string.IsNullOrEmpty(categoryId))
                    {
                        if (_allChannels.Count == 0)
                            _allChannels = await _apiService.GetLiveStreamsAsync();
                        streams = _allChannels;
                    }
                    else
                    {
                        streams = await _apiService.GetLiveStreamsAsync(categoryId);
                    }

                    Channels.Clear();
                    foreach (var ch in streams)
                    {
                        ch.IsFavorite = _settingsService.IsFavorite(_accountId, ch.StreamId, "live");
                        Channels.Add(ch);
                    }
                }
                SetLoading(false);
            }
            catch (Exception ex)
            {
                SetError($"Failed to load channels: {ex.Message}");
            }
        }

        partial void OnSearchTextChanged(string value)
        {
            FilterChannels();
        }

        private void FilterChannels()
        {
            if (string.IsNullOrWhiteSpace(SearchText))
            {
                if (SelectedCategory != null)
                    _ = LoadChannelsAsync(SelectedCategory.CategoryId);
                return;
            }

            var filtered = _allChannels
                .Where(c => c.Name.Contains(SearchText, StringComparison.OrdinalIgnoreCase))
                .ToList();

            Channels.Clear();
            foreach (var ch in filtered)
            {
                ch.IsFavorite = _settingsService.IsFavorite(_accountId, ch.StreamId, "live");
                Channels.Add(ch);
            }
        }

        partial void OnSelectedChannelChanged(Channel? value)
        {
            if (value != null)
                _ = LoadEpgAsync(value.StreamId);
        }

        private async Task LoadEpgAsync(int streamId)
        {
            try
            {
                var epg = await _apiService.GetEpgAsync(streamId);
                EpgListings.Clear();
                if (epg?.Listings != null)
                {
                    foreach (var listing in epg.Listings)
                        EpgListings.Add(listing);

                    CurrentEpg = epg.Listings.FirstOrDefault(l => l.IsCurrentlyPlaying);
                    NextEpg = epg.Listings.FirstOrDefault(l => l.StartTimestamp > (CurrentEpg?.StopTimestamp ?? 0));
                }
            }
            catch
            {
                // EPG is optional, don't show error
            }
        }

        [RelayCommand]
        private void PlayChannel(Channel? channel)
        {
            if (channel == null) return;
            var url = _apiService.GetLiveStreamUrl(channel.StreamId);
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
            }
            else
            {
                _settingsService.AddFavorite(_accountId, channel.StreamId, channel.Name, channel.StreamIcon, "live");
                channel.IsFavorite = true;
            }

            // Refresh the item in the collection
            var idx = Channels.IndexOf(channel);
            if (idx >= 0)
            {
                Channels.RemoveAt(idx);
                Channels.Insert(idx, channel);
            }
        }
    }
}
