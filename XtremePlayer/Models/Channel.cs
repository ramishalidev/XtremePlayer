using CommunityToolkit.Mvvm.ComponentModel;
using Newtonsoft.Json;

namespace XtremePlayer.Models
{
    public partial class Channel : ObservableObject
    {
        [JsonProperty("num")]
        public int Num { get; set; }

        [JsonProperty("name")]
        public string Name { get; set; } = string.Empty;

        [JsonProperty("stream_type")]
        public string StreamType { get; set; } = string.Empty;

        [JsonProperty("stream_id")]
        public int StreamId { get; set; }

        [JsonProperty("stream_icon")]
        public string StreamIcon { get; set; } = string.Empty;

        [JsonProperty("epg_channel_id")]
        public string? EpgChannelId { get; set; }

        [JsonProperty("added")]
        public string? Added { get; set; }

        [JsonProperty("category_id")]
        public string CategoryId { get; set; } = string.Empty;

        [JsonProperty("custom_sid")]
        public string? CustomSid { get; set; }

        [JsonProperty("tv_archive")]
        public int TvArchive { get; set; }

        [JsonProperty("direct_source")]
        public string DirectSource { get; set; } = string.Empty;

        [JsonProperty("tv_archive_duration")]
        public int TvArchiveDuration { get; set; }

        [JsonIgnore]
        [ObservableProperty]
        private bool _isFavorite;
    }
}
