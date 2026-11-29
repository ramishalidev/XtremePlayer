using Newtonsoft.Json;

namespace XtremePlayer.Models
{
    public class UserAccount
    {
        public string Id { get; set; } = Guid.NewGuid().ToString();
        public string Name { get; set; } = string.Empty;
        public string PlaylistType { get; set; } = "Xtream"; // "Xtream" or "M3U"
        public string M3uSource { get; set; } = string.Empty;
        public XtreamCredentials Credentials { get; set; } = new();
        public DateTime CreatedAt { get; set; } = DateTime.Now;
        public DateTime? LastLoginAt { get; set; }
        public UserInfo? UserInfo { get; set; }
        public ServerInfo? ServerInfo { get; set; }

        [JsonIgnore]
        public bool IsM3u => string.Equals(PlaylistType, "M3U", StringComparison.OrdinalIgnoreCase);

        [JsonIgnore]
        public string DisplaySubtitle => IsM3u
            ? $"M3U/M3U8 · {UserInfo?.Status ?? "Ready"}"
            : $"{Credentials.Username} · {UserInfo?.Status ?? "Saved"}";
    }

    public class AppSettings
    {
        public string SelectedAccountId { get; set; } = string.Empty;
        public List<UserAccount> Accounts { get; set; } = new();
        public List<FavoriteItem> Favorites { get; set; } = new();
        public List<WatchHistoryItem> WatchHistory { get; set; } = new();
        public string DefaultVideoFormat { get; set; } = "ts";
        public bool AutoPlayNext { get; set; } = true;
        public double Volume { get; set; } = 80;
        public string SubtitleLanguage { get; set; } = "eng";
        public bool HardwareAcceleration { get; set; } = true;
        public string Theme { get; set; } = "Dark";
        public string EpgTimeshiftHours { get; set; } = "0";
        public bool ShowEpg { get; set; } = true;
        public bool AllowInsecureSsl { get; set; } = false;
        public bool SidebarCollapsed { get; set; } = false;
    }

    public class FavoriteItem
    {
        public string AccountId { get; set; } = string.Empty;
        public int StreamId { get; set; }
        public string Name { get; set; } = string.Empty;
        public string StreamIcon { get; set; } = string.Empty;
        public string Type { get; set; } = string.Empty; // "live", "vod", "series"
        public string ContainerExtension { get; set; } = string.Empty;
        public DateTime AddedAt { get; set; } = DateTime.Now;
    }

    public class WatchHistoryItem
    {
        public string AccountId { get; set; } = string.Empty;
        public int StreamId { get; set; }
        public string EpisodeId { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public string Subtitle { get; set; } = string.Empty;
        public string StreamIcon { get; set; } = string.Empty;
        public string Type { get; set; } = string.Empty; // "live", "vod", "series"
        public string StreamUrl { get; set; } = string.Empty;
        public string Extension { get; set; } = string.Empty;
        public DateTime WatchedAt { get; set; } = DateTime.Now;
    }
}
