using CommunityToolkit.Mvvm.ComponentModel;
using Newtonsoft.Json;

namespace XtremePlayer.Models
{
    public partial class SeriesInfo : ObservableObject
    {
        [JsonProperty("num")]
        public int Num { get; set; }

        [JsonProperty("name")]
        public string Name { get; set; } = string.Empty;

        [JsonProperty("series_id")]
        public int SeriesId { get; set; }

        [JsonProperty("cover")]
        public string Cover { get; set; } = string.Empty;

        [JsonProperty("plot")]
        public string Plot { get; set; } = string.Empty;

        [JsonProperty("cast")]
        public string Cast { get; set; } = string.Empty;

        [JsonProperty("director")]
        public string Director { get; set; } = string.Empty;

        [JsonProperty("genre")]
        public string Genre { get; set; } = string.Empty;

        [JsonProperty("releaseDate")]
        public string ReleaseDate { get; set; } = string.Empty;

        [JsonProperty("last_modified")]
        public string? LastModified { get; set; }

        [JsonProperty("rating")]
        public string Rating { get; set; } = string.Empty;

        [JsonProperty("rating_5based")]
        public double Rating5Based { get; set; }

        [JsonProperty("backdrop_path")]
        public List<string> BackdropPath { get; set; } = new();

        [JsonProperty("youtube_trailer")]
        public string? YoutubeTrailer { get; set; }

        [JsonProperty("episode_run_time")]
        public string? EpisodeRunTime { get; set; }

        [JsonProperty("category_id")]
        public string CategoryId { get; set; } = string.Empty;

        [JsonIgnore]
        [ObservableProperty]
        private bool _isFavorite;

        [JsonIgnore]
        public string MetaLine => Services.MediaSortHelper.BuildMetadataSubtitle(Name, ReleaseDate, Rating);

        [JsonIgnore]
        public string Initials => VodInfo.BuildInitials(Name);
    }

    public class SeriesDetailInfo
    {
        [JsonProperty("seasons")]
        public List<SeasonInfo> Seasons { get; set; } = new();

        [JsonProperty("info")]
        public SeriesInfoDetail? Info { get; set; }

        [JsonProperty("episodes")]
        public Dictionary<string, List<EpisodeInfo>> Episodes { get; set; } = new();
    }

    public class SeriesInfoDetail
    {
        [JsonProperty("name")]
        public string Name { get; set; } = string.Empty;

        [JsonProperty("cover")]
        public string Cover { get; set; } = string.Empty;

        [JsonProperty("plot")]
        public string Plot { get; set; } = string.Empty;

        [JsonProperty("cast")]
        public string Cast { get; set; } = string.Empty;

        [JsonProperty("director")]
        public string Director { get; set; } = string.Empty;

        [JsonProperty("genre")]
        public string Genre { get; set; } = string.Empty;

        [JsonProperty("releaseDate")]
        public string ReleaseDate { get; set; } = string.Empty;

        [JsonProperty("rating")]
        public string Rating { get; set; } = string.Empty;

        [JsonProperty("backdrop_path")]
        public List<string> BackdropPath { get; set; } = new();
    }

    public class SeasonInfo
    {
        [JsonProperty("air_date")]
        public string? AirDate { get; set; }

        [JsonProperty("episode_count")]
        public int EpisodeCount { get; set; }

        [JsonProperty("id")]
        public int Id { get; set; }

        [JsonProperty("name")]
        public string Name { get; set; } = string.Empty;

        [JsonProperty("overview")]
        public string Overview { get; set; } = string.Empty;

        [JsonProperty("season_number")]
        public int SeasonNumber { get; set; }

        [JsonProperty("cover")]
        public string Cover { get; set; } = string.Empty;
    }

    public class EpisodeInfo
    {
        [JsonProperty("id")]
        public string Id { get; set; } = string.Empty;

        [JsonProperty("episode_num")]
        public int EpisodeNum { get; set; }

        [JsonProperty("title")]
        public string Title { get; set; } = string.Empty;

        [JsonProperty("container_extension")]
        public string ContainerExtension { get; set; } = string.Empty;

        [JsonProperty("info")]
        public EpisodeDetailInfo? Info { get; set; }

        [JsonProperty("season")]
        public int Season { get; set; }

        [JsonProperty("direct_source")]
        public string DirectSource { get; set; } = string.Empty;
    }

    public class EpisodeDetailInfo
    {
        [JsonProperty("movie_image")]
        public string MovieImage { get; set; } = string.Empty;

        [JsonProperty("plot")]
        public string Plot { get; set; } = string.Empty;

        [JsonProperty("releasedate")]
        public string ReleaseDate { get; set; } = string.Empty;

        [JsonProperty("rating")]
        public double Rating { get; set; }

        [JsonProperty("duration_secs")]
        public int DurationSecs { get; set; }

        [JsonProperty("duration")]
        public string Duration { get; set; } = string.Empty;
    }
}
