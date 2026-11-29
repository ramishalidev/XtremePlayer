using System.Collections.Concurrent;
using System.IO;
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
        private readonly Dictionary<int, string> _m3uChannelUrls = new();
        private readonly Dictionary<int, string> _m3uVodUrls = new();
        private XtreamCredentials? _credentials;
        private string? _m3uSource;
        private M3uParseResult? _m3uPlaylist;
        private bool _allowInsecureSsl;
        private bool _disposed;

        public bool IsM3uMode => !string.IsNullOrWhiteSpace(_m3uSource);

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
                IsM3uMode ||
                !string.Equals(_credentials.BaseUrl, credentials.BaseUrl, StringComparison.OrdinalIgnoreCase) ||
                !string.Equals(_credentials.Username, credentials.Username, StringComparison.Ordinal))
            {
                ClearCache();
            }
            _m3uSource = null;
            _m3uPlaylist = null;
            _m3uChannelUrls.Clear();
            _m3uVodUrls.Clear();
            _credentials = credentials;
        }

        public void SetM3uSource(string source)
        {
            var normalized = source.Trim();
            if (!string.Equals(_m3uSource, normalized, StringComparison.Ordinal))
            {
                ClearCache();
                _m3uChannelUrls.Clear();
                _m3uVodUrls.Clear();
            }
            _credentials = null;
            _m3uSource = normalized;
        }

        public void ClearCache()
        {
            _responseCache.Clear();
            _m3uPlaylist = null;
        }

        private async Task<M3uParseResult> LoadM3uPlaylistAsync(CancellationToken cancellationToken)
        {
            if (_m3uPlaylist != null)
                return _m3uPlaylist;

            var source = _m3uSource ?? throw new InvalidOperationException("M3U source not set");
            string content;
            string effectiveSource = source;

            if (File.Exists(source))
            {
                content = await File.ReadAllTextAsync(source, cancellationToken).ConfigureAwait(false);
            }
            else
            {
                if (!effectiveSource.StartsWith("http://", StringComparison.OrdinalIgnoreCase) &&
                    !effectiveSource.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
                {
                    effectiveSource = "http://" + effectiveSource;
                }

                using var response = await _httpClient.GetAsync(effectiveSource, cancellationToken).ConfigureAwait(false);
                response.EnsureSuccessStatusCode();
                content = await response.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);
            }

            var parsed = M3uParser.Parse(content, effectiveSource);
            if (parsed.LiveChannels.Count == 0 && parsed.VodItems.Count == 0)
                throw new InvalidDataException("No playable streams were found in the M3U/M3U8 playlist.");

            _m3uChannelUrls.Clear();
            foreach (var ch in parsed.LiveChannels)
                _m3uChannelUrls[ch.StreamId] = ch.DirectSource;

            _m3uVodUrls.Clear();
            foreach (var vod in parsed.VodItems)
                _m3uVodUrls[vod.StreamId] = vod.DirectSource;

            _m3uPlaylist = parsed;
            return parsed;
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
            if (IsM3uMode)
            {
                await LoadM3uPlaylistAsync(cancellationToken).ConfigureAwait(false);
                return new AuthenticationResponse
                {
                    UserInfo = new UserInfo
                    {
                        Auth = 1,
                        Status = "Active",
                        Username = "M3U",
                        ActiveCons = "0",
                        MaxConnections = "1",
                        IsTrial = "0"
                    },
                    ServerInfo = new ServerInfo { Url = _m3uSource ?? string.Empty }
                };
            }

            var creds = RequireCredentials();
            return await GetAsync<AuthenticationResponse>(creds.GetApiUrl(string.Empty), cancellationToken).ConfigureAwait(false);
        }

        // Live TV
        public async Task<List<Category>> GetLiveCategoriesAsync(CancellationToken cancellationToken = default)
        {
            if (IsM3uMode)
                return (await LoadM3uPlaylistAsync(cancellationToken).ConfigureAwait(false)).LiveCategories;

            var creds = RequireCredentials();
            return await GetCachedListAsync<Category>("live_cats", creds.GetApiUrl("get_live_categories"), cancellationToken).ConfigureAwait(false);
        }

        public async Task<List<Channel>> GetLiveStreamsAsync(string? categoryId = null, CancellationToken cancellationToken = default)
        {
            if (IsM3uMode)
            {
                var channels = (await LoadM3uPlaylistAsync(cancellationToken).ConfigureAwait(false)).LiveChannels;
                return string.IsNullOrEmpty(categoryId)
                    ? channels
                    : channels.Where(c => string.Equals(c.CategoryId, categoryId, StringComparison.OrdinalIgnoreCase)).ToList();
            }

            var creds = RequireCredentials();
            var url = creds.GetApiUrl("get_live_streams");
            if (!string.IsNullOrEmpty(categoryId))
                url += $"&category_id={Uri.EscapeDataString(categoryId)}";
            return await GetCachedListAsync<Channel>($"live_streams:{categoryId ?? "all"}", url, cancellationToken).ConfigureAwait(false);
        }

        // VOD / Movies
        public async Task<List<Category>> GetVodCategoriesAsync(CancellationToken cancellationToken = default)
        {
            if (IsM3uMode)
                return (await LoadM3uPlaylistAsync(cancellationToken).ConfigureAwait(false)).VodCategories;

            var creds = RequireCredentials();
            return await GetCachedListAsync<Category>("vod_cats", creds.GetApiUrl("get_vod_categories"), cancellationToken).ConfigureAwait(false);
        }

        public async Task<List<VodInfo>> GetVodStreamsAsync(string? categoryId = null, CancellationToken cancellationToken = default)
        {
            if (IsM3uMode)
            {
                var movies = (await LoadM3uPlaylistAsync(cancellationToken).ConfigureAwait(false)).VodItems;
                return string.IsNullOrEmpty(categoryId)
                    ? movies
                    : movies.Where(m => string.Equals(m.CategoryId, categoryId, StringComparison.OrdinalIgnoreCase)).ToList();
            }

            var creds = RequireCredentials();
            var url = creds.GetApiUrl("get_vod_streams");
            if (!string.IsNullOrEmpty(categoryId))
                url += $"&category_id={Uri.EscapeDataString(categoryId)}";
            return await GetCachedListAsync<VodInfo>($"vod_streams:{categoryId ?? "all"}", url, cancellationToken).ConfigureAwait(false);
        }

        public async Task<VodDetailInfo?> GetVodInfoAsync(int vodId, CancellationToken cancellationToken = default)
        {
            if (IsM3uMode)
            {
                var vod = (await LoadM3uPlaylistAsync(cancellationToken).ConfigureAwait(false)).VodItems
                    .FirstOrDefault(v => v.StreamId == vodId);
                return vod == null
                    ? null
                    : new VodDetailInfo
                    {
                        Info = new VodMovieData { MovieImage = vod.StreamIcon, Genre = vod.CategoryId },
                        MovieData = new VodStreamData { StreamId = vod.StreamId, Name = vod.Name, ContainerExtension = vod.ContainerExtension }
                    };
            }

            var creds = RequireCredentials();
            var url = creds.GetApiUrl("get_vod_info") + $"&vod_id={vodId}";
            return await GetAsync<VodDetailInfo>(url, cancellationToken).ConfigureAwait(false);
        }

        // Series
        public async Task<List<Category>> GetSeriesCategoriesAsync(CancellationToken cancellationToken = default)
        {
            if (IsM3uMode) return new List<Category>();

            var creds = RequireCredentials();
            return await GetCachedListAsync<Category>("series_cats", creds.GetApiUrl("get_series_categories"), cancellationToken).ConfigureAwait(false);
        }

        public async Task<List<SeriesInfo>> GetSeriesAsync(string? categoryId = null, CancellationToken cancellationToken = default)
        {
            if (IsM3uMode) return new List<SeriesInfo>();

            var creds = RequireCredentials();
            var url = creds.GetApiUrl("get_series");
            if (!string.IsNullOrEmpty(categoryId))
                url += $"&category_id={Uri.EscapeDataString(categoryId)}";
            return await GetCachedListAsync<SeriesInfo>($"series_streams:{categoryId ?? "all"}", url, cancellationToken).ConfigureAwait(false);
        }

        public async Task<SeriesDetailInfo?> GetSeriesInfoAsync(int seriesId, CancellationToken cancellationToken = default)
        {
            if (IsM3uMode) return null;

            var creds = RequireCredentials();
            var url = creds.GetApiUrl("get_series_info") + $"&series_id={seriesId}";
            return await GetAsync<SeriesDetailInfo>(url, cancellationToken).ConfigureAwait(false);
        }

        // EPG
        public async Task<EpgListings?> GetEpgAsync(int streamId, int limit = 10, CancellationToken cancellationToken = default)
        {
            if (IsM3uMode) return null;

            var creds = RequireCredentials();
            var url = creds.GetApiUrl("get_short_epg") + $"&stream_id={streamId}&limit={limit}";
            var epg = await GetAsync<EpgListings>(url, cancellationToken).ConfigureAwait(false);
            return DecodeEpgListings(epg);
        }

        public async Task<EpgListings?> GetFullEpgAsync(int streamId, CancellationToken cancellationToken = default)
        {
            if (IsM3uMode) return null;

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
            if (IsM3uMode && _m3uChannelUrls.TryGetValue(streamId, out var directUrl))
                return directUrl;

            var creds = RequireCredentials();
            var ext = string.IsNullOrWhiteSpace(extension) ? "ts" : extension;
            return creds.GetStreamUrl(streamId.ToString(), ext);
        }

        public string GetVodStreamUrl(int streamId, string extension)
        {
            if (IsM3uMode && _m3uVodUrls.TryGetValue(streamId, out var directUrl))
                return directUrl;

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
