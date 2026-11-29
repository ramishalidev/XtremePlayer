using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using XtremePlayer.Models;

namespace XtremePlayer.Services
{
    public sealed class M3uParseResult
    {
        public List<Category> LiveCategories { get; init; } = new();
        public List<Channel> LiveChannels { get; init; } = new();
        public List<Category> VodCategories { get; init; } = new();
        public List<VodInfo> VodItems { get; init; } = new();
        public string? EpgUrl { get; init; }
    }

    /// <summary>
    /// Parses M3U / M3U8 playlists (and single-stream HLS .m3u8 URLs) into channels and VOD items.
    /// </summary>
    public static partial class M3uParser
    {
        private static readonly string[] VodExtensions = [".mp4", ".mkv", ".avi", ".mov", ".m4v", ".wmv", ".flv", ".webm"];

        [GeneratedRegex(@"([A-Za-z0-9\-_]+)\s*=\s*""([^""]*)""", RegexOptions.Compiled)]
        private static partial Regex AttributeRegex();

        public static M3uParseResult Parse(string content, string? sourceNameOrUrl = null)
        {
            if (string.IsNullOrWhiteSpace(content))
                return new M3uParseResult();

            var lines = content.Replace("\r\n", "\n").Replace('\r', '\n').Split('\n');

            // Detect direct HLS media/master stream (.m3u8) rather than an IPTV channel list
            if (IsDirectHlsPlaylist(lines) && !string.IsNullOrWhiteSpace(sourceNameOrUrl))
            {
                return BuildSingleStreamResult(sourceNameOrUrl);
            }

            string? epgUrl = null;
            var liveChannels = new List<Channel>();
            var vodItems = new List<VodInfo>();
            var liveCategoryCounts = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            var vodCategoryCounts = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);

            string? pendingName = null;
            string? pendingLogo = null;
            string? pendingTvgId = null;
            string? pendingGroup = null;
            int index = 0;

            foreach (var rawLine in lines)
            {
                var line = rawLine.Trim();
                if (string.IsNullOrEmpty(line)) continue;

                if (line.StartsWith("#EXTM3U", StringComparison.OrdinalIgnoreCase))
                {
                    var attrs = ParseAttributes(line);
                    epgUrl ??= attrs.GetValueOrDefault("url-tvg") ?? attrs.GetValueOrDefault("x-tvg-url");
                    continue;
                }

                if (line.StartsWith("#EXTINF:", StringComparison.OrdinalIgnoreCase))
                {
                    var attrs = ParseAttributes(line);
                    pendingTvgId = attrs.GetValueOrDefault("tvg-id");
                    pendingLogo = attrs.GetValueOrDefault("tvg-logo");
                    pendingGroup = attrs.GetValueOrDefault("group-title");
                    pendingName = ExtractDisplayName(line, attrs.GetValueOrDefault("tvg-name"));
                    continue;
                }

                if (line.StartsWith("#EXTGRP:", StringComparison.OrdinalIgnoreCase))
                {
                    var grp = line.Substring(8).Trim();
                    if (!string.IsNullOrEmpty(grp))
                        pendingGroup = grp;
                    continue;
                }

                if (line.StartsWith('#'))
                {
                    // Skip #EXTVLCOPT, #KODIPROP, comments, etc.
                    continue;
                }

                // Stream URL or file path
                var streamUrl = ResolveStreamUrl(line, sourceNameOrUrl);
                if (string.IsNullOrWhiteSpace(streamUrl))
                {
                    pendingName = pendingLogo = pendingTvgId = pendingGroup = null;
                    continue;
                }

                index++;
                var groupName = string.IsNullOrWhiteSpace(pendingGroup) ? "Uncategorized" : pendingGroup.Trim();
                var itemName = string.IsNullOrWhiteSpace(pendingName) ? $"Channel {index}" : pendingName.Trim();
                var stableId = ComputeStableId(streamUrl);
                var ext = TryGetFileExtension(streamUrl);

                if (IsVodExtension(ext))
                {
                    vodItems.Add(new VodInfo
                    {
                        Num = index,
                        StreamId = stableId,
                        Name = itemName,
                        StreamIcon = pendingLogo ?? string.Empty,
                        CategoryId = groupName,
                        ContainerExtension = ext.TrimStart('.'),
                        DirectSource = streamUrl,
                        StreamType = "movie"
                    });
                    vodCategoryCounts[groupName] = vodCategoryCounts.GetValueOrDefault(groupName) + 1;
                }
                else
                {
                    liveChannels.Add(new Channel
                    {
                        Num = index,
                        StreamId = stableId,
                        Name = itemName,
                        StreamIcon = pendingLogo ?? string.Empty,
                        EpgChannelId = pendingTvgId,
                        CategoryId = groupName,
                        DirectSource = streamUrl,
                        StreamType = "live"
                    });
                    liveCategoryCounts[groupName] = liveCategoryCounts.GetValueOrDefault(groupName) + 1;
                }

                pendingName = pendingLogo = pendingTvgId = pendingGroup = null;
            }

            return new M3uParseResult
            {
                EpgUrl = epgUrl,
                LiveChannels = liveChannels,
                VodItems = vodItems,
                LiveCategories = liveCategoryCounts
                    .Select(kvp => new Category { CategoryId = kvp.Key, CategoryName = kvp.Key, StreamCount = kvp.Value })
                    .ToList(),
                VodCategories = vodCategoryCounts
                    .Select(kvp => new Category { CategoryId = kvp.Key, CategoryName = kvp.Key, StreamCount = kvp.Value })
                    .ToList()
            };
        }

        private static bool IsDirectHlsPlaylist(string[] lines)
        {
            bool hasHlsTag = false;
            bool hasChannelMetadata = false;

            foreach (var raw in lines)
            {
                var line = raw.Trim();
                if (line.StartsWith("#EXT-X-TARGETDURATION", StringComparison.OrdinalIgnoreCase) ||
                    line.StartsWith("#EXT-X-MEDIA-SEQUENCE", StringComparison.OrdinalIgnoreCase) ||
                    line.StartsWith("#EXT-X-STREAM-INF", StringComparison.OrdinalIgnoreCase))
                {
                    hasHlsTag = true;
                }
                else if (line.StartsWith("#EXTINF:-1", StringComparison.OrdinalIgnoreCase) ||
                         line.Contains("tvg-", StringComparison.OrdinalIgnoreCase) ||
                         line.Contains("group-title", StringComparison.OrdinalIgnoreCase))
                {
                    hasChannelMetadata = true;
                }
            }

            return hasHlsTag && !hasChannelMetadata;
        }

        private static M3uParseResult BuildSingleStreamResult(string sourceUrl)
        {
            var name = "Live Stream";
            if (Uri.TryCreate(sourceUrl, UriKind.Absolute, out var uri))
            {
                var file = Path.GetFileNameWithoutExtension(uri.AbsolutePath);
                if (!string.IsNullOrWhiteSpace(file))
                    name = file;
            }

            var channel = new Channel
            {
                Num = 1,
                StreamId = ComputeStableId(sourceUrl),
                Name = name,
                CategoryId = "Streams",
                DirectSource = sourceUrl,
                StreamType = "live"
            };

            return new M3uParseResult
            {
                LiveCategories = [new Category { CategoryId = "Streams", CategoryName = "Streams", StreamCount = 1 }],
                LiveChannels = [channel]
            };
        }

        private static Dictionary<string, string> ParseAttributes(string line)
        {
            var dict = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            foreach (Match m in AttributeRegex().Matches(line))
            {
                dict[m.Groups[1].Value] = m.Groups[2].Value;
            }
            return dict;
        }

        private static string ExtractDisplayName(string extInfLine, string? fallbackTvgName)
        {
            // Title starts after the first comma outside quoted attributes
            bool inQuotes = false;
            int commaIndex = -1;
            for (int i = 0; i < extInfLine.Length; i++)
            {
                if (extInfLine[i] == '"')
                    inQuotes = !inQuotes;
                else if (extInfLine[i] == ',' && !inQuotes)
                {
                    commaIndex = i;
                    break;
                }
            }

            if (commaIndex >= 0 && commaIndex + 1 < extInfLine.Length)
            {
                var title = extInfLine[(commaIndex + 1)..].Trim();
                if (!string.IsNullOrEmpty(title))
                    return title;
            }

            return fallbackTvgName ?? string.Empty;
        }

        private static string ResolveStreamUrl(string line, string? baseSource)
        {
            if (Uri.TryCreate(line, UriKind.Absolute, out _))
                return line;

            if (!string.IsNullOrWhiteSpace(baseSource) &&
                Uri.TryCreate(baseSource, UriKind.Absolute, out var baseUri) &&
                (baseUri.Scheme == Uri.UriSchemeHttp || baseUri.Scheme == Uri.UriSchemeHttps) &&
                Uri.TryCreate(baseUri, line, out var resolved))
            {
                return resolved.ToString();
            }

            if (!string.IsNullOrWhiteSpace(baseSource) && File.Exists(baseSource))
            {
                var dir = Path.GetDirectoryName(baseSource);
                if (!string.IsNullOrEmpty(dir))
                {
                    var combined = Path.GetFullPath(Path.Combine(dir, line));
                    if (File.Exists(combined))
                        return new Uri(combined).AbsoluteUri;
                }
            }

            return line;
        }

        private static string TryGetFileExtension(string url)
        {
            if (Uri.TryCreate(url, UriKind.Absolute, out var uri))
                return Path.GetExtension(uri.AbsolutePath).ToLowerInvariant();
            return Path.GetExtension(url).ToLowerInvariant();
        }

        private static bool IsVodExtension(string ext) =>
            !string.IsNullOrEmpty(ext) && Array.Exists(VodExtensions, e => e == ext);

        internal static int ComputeStableId(string value)
        {
            unchecked
            {
                uint hash = 2166136261;
                foreach (var b in Encoding.UTF8.GetBytes(value))
                {
                    hash ^= b;
                    hash *= 16777619;
                }
                int id = (int)(hash & 0x7FFFFFFF);
                return id == 0 ? 1 : id;
            }
        }
    }
}
