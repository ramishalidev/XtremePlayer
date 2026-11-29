using Newtonsoft.Json;

namespace XtremePlayer.Models
{
    public class EpgListing
    {
        [JsonProperty("id")]
        public string Id { get; set; } = string.Empty;

        [JsonProperty("epg_id")]
        public string EpgId { get; set; } = string.Empty;

        [JsonProperty("title")]
        public string Title { get; set; } = string.Empty;

        [JsonProperty("lang")]
        public string Lang { get; set; } = string.Empty;

        [JsonProperty("start")]
        public string Start { get; set; } = string.Empty;

        [JsonProperty("end")]
        public string End { get; set; } = string.Empty;

        [JsonProperty("description")]
        public string Description { get; set; } = string.Empty;

        [JsonProperty("channel_id")]
        public string ChannelId { get; set; } = string.Empty;

        [JsonProperty("start_timestamp")]
        public long StartTimestamp { get; set; }

        [JsonProperty("stop_timestamp")]
        public long StopTimestamp { get; set; }

        [JsonProperty("now_playing")]
        public int NowPlaying { get; set; }

        [JsonProperty("has_archive")]
        public int HasArchive { get; set; }

        [JsonIgnore]
        public int TimeshiftHours { get; set; }

        public DateTime StartTime => DateTimeOffset.FromUnixTimeSeconds(StartTimestamp).LocalDateTime.AddHours(TimeshiftHours);
        public DateTime EndTime => DateTimeOffset.FromUnixTimeSeconds(StopTimestamp).LocalDateTime.AddHours(TimeshiftHours);

        public bool IsCurrentlyPlaying =>
            DateTime.Now >= StartTime && DateTime.Now <= EndTime;

        public double Progress
        {
            get
            {
                if (!IsCurrentlyPlaying) return 0;
                var total = (EndTime - StartTime).TotalSeconds;
                var elapsed = (DateTime.Now - StartTime).TotalSeconds;
                return total > 0 ? Math.Min(elapsed / total * 100, 100) : 0;
            }
        }
    }

    public class EpgListings
    {
        [JsonProperty("epg_listings")]
        public List<EpgListing> Listings { get; set; } = new();
    }
}
