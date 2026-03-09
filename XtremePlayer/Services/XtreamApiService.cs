using System.Net.Http;
using Newtonsoft.Json;
using XtremePlayer.Models;

namespace XtremePlayer.Services
{
    public class XtreamApiService
    {
        private readonly HttpClient _httpClient;
        private XtreamCredentials? _credentials;

        public XtreamApiService()
        {
            var handler = new HttpClientHandler
            {
                ServerCertificateCustomValidationCallback = (_, _, _, _) => true
            };
            _httpClient = new HttpClient(handler)
            {
                Timeout = TimeSpan.FromSeconds(30)
            };
            _httpClient.DefaultRequestHeaders.Add("User-Agent", "XtremePlayer/1.0");
        }

        public void SetCredentials(XtreamCredentials credentials)
        {
            _credentials = credentials;
        }

        public async Task<AuthenticationResponse?> AuthenticateAsync()
        {
            if (_credentials == null) throw new InvalidOperationException("Credentials not set");

            var url = _credentials.GetApiUrl("");
            url = $"{_credentials.BaseUrl}/player_api.php?username={Uri.EscapeDataString(_credentials.Username)}&password={Uri.EscapeDataString(_credentials.Password)}";
            var response = await _httpClient.GetStringAsync(url);
            return JsonConvert.DeserializeObject<AuthenticationResponse>(response);
        }

        // Live TV
        public async Task<List<Category>> GetLiveCategoriesAsync()
        {
            if (_credentials == null) throw new InvalidOperationException("Credentials not set");
            var url = _credentials.GetApiUrl("get_live_categories");
            var response = await _httpClient.GetStringAsync(url);
            return JsonConvert.DeserializeObject<List<Category>>(response) ?? new();
        }

        public async Task<List<Channel>> GetLiveStreamsAsync(string? categoryId = null)
        {
            if (_credentials == null) throw new InvalidOperationException("Credentials not set");
            var url = _credentials.GetApiUrl("get_live_streams");
            if (!string.IsNullOrEmpty(categoryId))
                url += $"&category_id={Uri.EscapeDataString(categoryId)}";
            var response = await _httpClient.GetStringAsync(url);
            return JsonConvert.DeserializeObject<List<Channel>>(response) ?? new();
        }

        // VOD / Movies
        public async Task<List<Category>> GetVodCategoriesAsync()
        {
            if (_credentials == null) throw new InvalidOperationException("Credentials not set");
            var url = _credentials.GetApiUrl("get_vod_categories");
            var response = await _httpClient.GetStringAsync(url);
            return JsonConvert.DeserializeObject<List<Category>>(response) ?? new();
        }

        public async Task<List<VodInfo>> GetVodStreamsAsync(string? categoryId = null)
        {
            if (_credentials == null) throw new InvalidOperationException("Credentials not set");
            var url = _credentials.GetApiUrl("get_vod_streams");
            if (!string.IsNullOrEmpty(categoryId))
                url += $"&category_id={Uri.EscapeDataString(categoryId)}";
            var response = await _httpClient.GetStringAsync(url);
            return JsonConvert.DeserializeObject<List<VodInfo>>(response) ?? new();
        }

        public async Task<VodDetailInfo?> GetVodInfoAsync(int vodId)
        {
            if (_credentials == null) throw new InvalidOperationException("Credentials not set");
            var url = _credentials.GetApiUrl("get_vod_info") + $"&vod_id={vodId}";
            var response = await _httpClient.GetStringAsync(url);
            return JsonConvert.DeserializeObject<VodDetailInfo>(response);
        }

        // Series
        public async Task<List<Category>> GetSeriesCategoriesAsync()
        {
            if (_credentials == null) throw new InvalidOperationException("Credentials not set");
            var url = _credentials.GetApiUrl("get_series_categories");
            var response = await _httpClient.GetStringAsync(url);
            return JsonConvert.DeserializeObject<List<Category>>(response) ?? new();
        }

        public async Task<List<SeriesInfo>> GetSeriesAsync(string? categoryId = null)
        {
            if (_credentials == null) throw new InvalidOperationException("Credentials not set");
            var url = _credentials.GetApiUrl("get_series");
            if (!string.IsNullOrEmpty(categoryId))
                url += $"&category_id={Uri.EscapeDataString(categoryId)}";
            var response = await _httpClient.GetStringAsync(url);
            return JsonConvert.DeserializeObject<List<SeriesInfo>>(response) ?? new();
        }

        public async Task<SeriesDetailInfo?> GetSeriesInfoAsync(int seriesId)
        {
            if (_credentials == null) throw new InvalidOperationException("Credentials not set");
            var url = _credentials.GetApiUrl("get_series_info") + $"&series_id={seriesId}";
            var response = await _httpClient.GetStringAsync(url);
            return JsonConvert.DeserializeObject<SeriesDetailInfo>(response);
        }

        // EPG
        public async Task<EpgListings?> GetEpgAsync(int streamId, int limit = 10)
        {
            if (_credentials == null) throw new InvalidOperationException("Credentials not set");
            var url = _credentials.GetApiUrl("get_short_epg") + $"&stream_id={streamId}&limit={limit}";
            var response = await _httpClient.GetStringAsync(url);
            return JsonConvert.DeserializeObject<EpgListings>(response);
        }

        public async Task<EpgListings?> GetFullEpgAsync(int streamId)
        {
            if (_credentials == null) throw new InvalidOperationException("Credentials not set");
            var url = _credentials.GetApiUrl("get_simple_data_table") + $"&stream_id={streamId}";
            var response = await _httpClient.GetStringAsync(url);
            return JsonConvert.DeserializeObject<EpgListings>(response);
        }

        // Stream URLs
        public string GetLiveStreamUrl(int streamId, string extension = "ts")
        {
            if (_credentials == null) throw new InvalidOperationException("Credentials not set");
            return _credentials.GetStreamUrl(streamId.ToString(), extension);
        }

        public string GetVodStreamUrl(int streamId, string extension)
        {
            if (_credentials == null) throw new InvalidOperationException("Credentials not set");
            return $"{_credentials.BaseUrl}/movie/{Uri.EscapeDataString(_credentials.Username)}/{Uri.EscapeDataString(_credentials.Password)}/{streamId}.{extension}";
        }

        public string GetSeriesStreamUrl(string streamId, string extension)
        {
            if (_credentials == null) throw new InvalidOperationException("Credentials not set");
            return _credentials.GetSeriesStreamUrl(streamId, extension);
        }

        // Catchup / Timeshift
        public string GetCatchupUrl(int streamId, string start, string duration, string extension = "ts")
        {
            if (_credentials == null) throw new InvalidOperationException("Credentials not set");
            return $"{_credentials.BaseUrl}/timeshift/{Uri.EscapeDataString(_credentials.Username)}/{Uri.EscapeDataString(_credentials.Password)}/{duration}/{start}/{streamId}.{extension}";
        }

        public void Dispose()
        {
            _httpClient.Dispose();
        }
    }
}
