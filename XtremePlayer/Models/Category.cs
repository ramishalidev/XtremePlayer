using Newtonsoft.Json;

namespace XtremePlayer.Models
{
    public class Category
    {
        [JsonProperty("category_id")]
        public string CategoryId { get; set; } = string.Empty;

        [JsonProperty("category_name")]
        public string CategoryName { get; set; } = string.Empty;

        [JsonProperty("parent_id")]
        public int ParentId { get; set; }

        public int StreamCount { get; set; }
    }
}
