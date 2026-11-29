using System.Collections.Concurrent;
using System.Net.Http;
using System.Net.Security;
using System.Text;
using Newtonsoft.Json;
using XtremePlayer.Models;

namespace XtremePlayer.Services
{
    public class XtreamApiService : IDisposable
    {
        private static readonly UTF8Encoding StrictUtf8 = new(encoderShouldEmitUTF8Identifier: false, throwOnInvalidBytes: true);

        internal static readonly JsonSerializerSettings JsonSettings = new()
        {
            NullValueHandling = NullValueHandling.Ignore,
            Converters = new List<JsonConverter>
            {
                new TolerantIntConverter(),
                new TolerantLongConverter(),
                new TolerantDoubleConverter(),
                new FlexibleStringListConverter(),
                new FlexibleDictionaryConverter<List<EpisodeInfo>>()
            }
        };

        private readonly HttpClient _httpClient;
        private readonly ConcurrentDictionary<string, object> _responseCache = new();
        private XtreamCredentials? _credentials;
        private bool _allowInsecureSsl;
        private bool _disposed;

        public XtreamApiService()
        {
            var handler = new HttpClientHandler
            {
                ServerCertificateCustomValidationCallback = (_, _, _, errors) =>
                    errors == SslPolicyErrors.None || _allowInsecureSsl
            };
            _httpClient = new HttpClient(handler)
            {
                Timeout = TimeSpan.FromSeconds(30)
            };
            _httpClient.DefaultRequestHeaders.Add("User-Agent", "XtremePlayer/1.0");
        }

        public void SetAllowInsecureSsl(bool allow)
        {
            _allowInsecureSsl = allow;
        }

        public void SetCredentials(XtreamCredentials credentials)
        {
            if (_credentials == null ||
                !string.Equals(_credentials.BaseUrl, credentials.BaseUrl, StringComparison.OrdinalIgnoreCase) ||
                !string.Equals(_credentials.Username, credentials.Username, StringComparison.Ordinal))
            {
                ClearCache();
            }
            _credentials = credentials;
        }

        public void ClearCache()
        {
            _responseCache.Clear();
        }

        private async Task<T?> GetAsync<T>(string url, CancellationToken cancellationToken = default)
        {
            using var response = await _httpClient.GetAsync(url, cancellationToken).ConfigureAwait(false);
            response.EnsureSuccessStatusCode();
            var json = await response.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);
            return JsonConvert.DeserializeObject<T>(json, JsonSettings);
        }

        private async Task<List<T>> GetCachedListAsync<T>(string cacheKey, string url, CancellationToken cancellationToken)
        {
            if (_responseCache.TryGetValue(cacheKey, out var cachedObj) && cachedObj is List<T> cached)
                return cached;

            var result = await GetAsync<List<T>>(url, cancellationToken).ConfigureAwait(false) ?? new List<T>();
            _responseCache[cacheKey] = result;
            return result;
        }

        private XtreamCredentials RequireCredentials() =>
            _credentials ?? throw new InvalidOperationException("Credentials not set");

        public async Task<AuthenticationResponse?> AuthenticateAsync(CancellationToken cancellationToken = default)
        {
            var creds = RequireCredentials();
            return await GetAsync<AuthenticationResponse>(creds.GetApiUrl(string.Empty), cancellationToken).ConfigureAwait(false);
        }

        // Live TV
        public async Task<List<Category>> GetLiveCategoriesAsync(CancellationToken cancellationToken = default)
        {
            var creds = RequireCredentials();
            return await GetCachedListAsync<Category>("live_cats", creds.GetApiUrl("get_live_categories"), cancellationToken).ConfigureAwait(false);
        }

        public async Task<List<Channel>> GetLiveStreamsAsync(string? categoryId = null, CancellationToken cancellationToken = default)
        {
            var creds = RequireCredentials();
            var url = creds.GetApiUrl("get_live_streams");
            if (!string.IsNullOrEmpty(categoryId))
                url += $"&category_id={Uri.EscapeDataString(categoryId)}";
            return await GetCachedListAsync<Channel>($"live_streams:{categoryId ?? "all"}", url, cancellationToken).ConfigureAwait(false);
        }

        // VOD / Movies
        public async Task<List<Category>> GetVodCategoriesAsync(CancellationToken cancellationToken = default)
        {
            var creds = RequireCredentials();
            return await GetCachedListAsync<Category>("vod_cats", creds.GetApiUrl("get_vod_categories"), cancellationToken).ConfigureAwait(false);
        }

        public async Task<List<VodInfo>> GetVodStreamsAsync(string? categoryId = null, CancellationToken cancellationToken = default)
        {
            var creds = RequireCredentials();
            var url = creds.GetApiUrl("get_vod_streams");
            if (!string.IsNullOrEmpty(categoryId))
                url += $"&category_id={Uri.EscapeDataString(categoryId)}";
            return await GetCachedListAsync<VodInfo>($"vod_streams:{categoryId ?? "all"}", url, cancellationToken).ConfigureAwait(false);
        }

        public async Task<VodDetailInfo?> GetVodInfoAsync(int vodId, CancellationToken cancellationToken = default)
        {
            var creds = RequireCredentials();
            var url = creds.GetApiUrl("get_vod_info") + $"&vod_id={vodId}";
            return await GetAsync<VodDetailInfo>(url, cancellationToken).ConfigureAwait(false);
        }

        // Series
        public async Task<List<Category>> GetSeriesCategoriesAsync(CancellationToken cancellationToken = default)
        {
            var creds = RequireCredentials();
            return await GetCachedListAsync<Category>("series_cats", creds.GetApiUrl("get_series_categories"), cancellationToken).ConfigureAwait(false);
        }

        public async Task<List<SeriesInfo>> GetSeriesAsync(string? categoryId = null, CancellationToken cancellationToken = default)
        {
            var creds = RequireCredentials();
            var url = creds.GetApiUrl("get_series");
            if (!string.IsNullOrEmpty(categoryId))
                url += $"&category_id={Uri.EscapeDataString(categoryId)}";
            return await GetCachedListAsync<SeriesInfo>($"series_streams:{categoryId ?? "all"}", url, cancellationToken).ConfigureAwait(false);
        }

        public async Task<SeriesDetailInfo?> GetSeriesInfoAsync(int seriesId, CancellationToken cancellationToken = default)
        {
            var creds = RequireCredentials();
            var url = creds.GetApiUrl("get_series_info") + $"&series_id={seriesId}";
            return await GetAsync<SeriesDetailInfo>(url, cancellationToken).ConfigureAwait(false);
        }

        // EPG
        public async Task<EpgListings?> GetEpgAsync(int streamId, int limit = 10, CancellationToken cancellationToken = default)
        {
            var creds = RequireCredentials();
            var url = creds.GetApiUrl("get_short_epg") + $"&stream_id={streamId}&limit={limit}";
            var epg = await GetAsync<EpgListings>(url, cancellationToken).ConfigureAwait(false);
            return DecodeEpgListings(epg);
        }

        public async Task<EpgListings?> GetFullEpgAsync(int streamId, CancellationToken cancellationToken = default)
        {
            var creds = RequireCredentials();
            var url = creds.GetApiUrl("get_simple_data_table") + $"&stream_id={streamId}";
            var epg = await GetAsync<EpgListings>(url, cancellationToken).ConfigureAwait(false);
            return DecodeEpgListings(epg);
        }

        private static EpgListings? DecodeEpgListings(EpgListings? epg)
        {
            if (epg?.Listings == null) return epg;

            foreach (var item in epg.Listings)
            {
                item.Title = DecodeBase64OrOriginal(item.Title);
                item.Description = DecodeBase64OrOriginal(item.Description);
            }
            return epg;
        }

        internal static string DecodeBase64OrOriginal(string? value)
        {
            if (string.IsNullOrWhiteSpace(value)) return string.Empty;

            var trimmed = value.Trim();
            if (trimmed.Length % 4 != 0) return value;

            var buffer = new byte[trimmed.Length];
            if (!Convert.TryFromBase64String(trimmed, buffer, out var bytesWritten) || bytesWritten == 0)
                return value;

            try
            {
                var decoded = StrictUtf8.GetString(buffer, 0, bytesWritten);
                foreach (var c in decoded)
                {
                    if ((char.IsControl(c) && c is not '\r' and not '\n' and not '\t') || char.IsSurrogate(c))
                        return value;
                }
                return decoded;
            }
            catch
            {
                return value;
            }
        }

        // Stream URLs
        public string GetLiveStreamUrl(int streamId, string extension = "ts")
        {
            var creds = RequireCredentials();
            var ext = string.IsNullOrWhiteSpace(extension) ? "ts" : extension;
            return creds.GetStreamUrl(streamId.ToString(), ext);
        }

        public string GetVodStreamUrl(int streamId, string extension)
        {
            var creds = RequireCredentials();
            var ext = string.IsNullOrWhiteSpace(extension) ? "mp4" : extension;
            return $"{creds.BaseUrl}/movie/{Uri.EscapeDataString(creds.Username)}/{Uri.EscapeDataString(creds.Password)}/{streamId}.{ext}";
        }

        public string GetSeriesStreamUrl(string streamId, string extension)
        {
            var creds = RequireCredentials();
            return creds.GetSeriesStreamUrl(streamId, extension);
        }

        // Catchup / Timeshift
        public string GetCatchupUrl(int streamId, string start, string duration, string extension = "ts")
        {
            var creds = RequireCredentials();
            var ext = string.IsNullOrWhiteSpace(extension) ? "ts" : extension;
            return $"{creds.BaseUrl}/timeshift/{Uri.EscapeDataString(creds.Username)}/{Uri.EscapeDataString(creds.Password)}/{duration}/{start}/{streamId}.{ext}";
        }

        public void Dispose()
        {
            if (_disposed) return;
            _disposed = true;
            _httpClient.Dispose();
        }
    }
}
