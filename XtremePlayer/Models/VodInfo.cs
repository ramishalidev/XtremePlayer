using CommunityToolkit.Mvvm.ComponentModel;
using Newtonsoft.Json;

namespace XtremePlayer.Models
{
    public partial class VodInfo : ObservableObject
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

        [JsonProperty("rating")]
        public string Rating { get; set; } = string.Empty;

        [JsonProperty("rating_5based")]
        public double Rating5Based { get; set; }

        [JsonProperty("added")]
        public string? Added { get; set; }

        [JsonProperty("category_id")]
        public string CategoryId { get; set; } = string.Empty;

        [JsonProperty("container_extension")]
        public string ContainerExtension { get; set; } = string.Empty;

        [JsonProperty("custom_sid")]
        public string? CustomSid { get; set; }

        [JsonProperty("direct_source")]
        public string DirectSource { get; set; } = string.Empty;

        [JsonIgnore]
        [ObservableProperty]
        private bool _isFavorite;

        [JsonIgnore]
        public string MetaLine => Services.MediaSortHelper.BuildMetadataSubtitle(Name, null, Rating);

        [JsonIgnore]
        public string Initials => BuildInitials(Name);

        internal static string BuildInitials(string? title)
        {
            if (string.IsNullOrWhiteSpace(title)) return "?";
            var words = title.Trim().Split(' ', StringSplitOptions.RemoveEmptyEntries);
            if (words.Length == 1) return words[0][0].ToString().ToUpperInvariant();
            return $"{char.ToUpperInvariant(words[0][0])}{char.ToUpperInvariant(words[1][0])}";
        }
    }

    public class VodDetailInfo
    {
        [JsonProperty("info")]
        public VodMovieData? Info { get; set; }

        [JsonProperty("movie_data")]
        public VodStreamData? MovieData { get; set; }
    }

    public class VodMovieData
    {
        [JsonProperty("movie_image")]
        public string MovieImage { get; set; } = string.Empty;

        [JsonProperty("plot")]
        public string Plot { get; set; } = string.Empty;

        [JsonProperty("cast")]
        public string Cast { get; set; } = string.Empty;

        [JsonProperty("director")]
        public string Director { get; set; } = string.Empty;

        [JsonProperty("genre")]
        public string Genre { get; set; } = string.Empty;

        [JsonProperty("releasedate")]
        public string ReleaseDate { get; set; } = string.Empty;

        [JsonProperty("duration")]
        public string Duration { get; set; } = string.Empty;

        [JsonProperty("duration_secs")]
        public int DurationSecs { get; set; }

        [JsonProperty("rating")]
        public string Rating { get; set; } = string.Empty;
    }

    public class VodStreamData
    {
        [JsonProperty("stream_id")]
        public int StreamId { get; set; }

        [JsonProperty("name")]
        public string Name { get; set; } = string.Empty;

        [JsonProperty("added")]
        public string? Added { get; set; }

        [JsonProperty("container_extension")]
        public string ContainerExtension { get; set; } = string.Empty;
    }
}
