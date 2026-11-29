using CommunityToolkit.Mvvm.ComponentModel;
using Newtonsoft.Json;

namespace XtremePlayer.Models
{
    public partial class Category : ObservableObject
    {
        [JsonProperty("category_id")]
        public string CategoryId { get; set; } = string.Empty;

        [JsonProperty("category_name")]
        public string CategoryName { get; set; } = string.Empty;

        [JsonProperty("parent_id")]
        public int ParentId { get; set; }

        [JsonIgnore]
        [ObservableProperty]
        private int _streamCount;

        [JsonIgnore]
        public bool HasCount => StreamCount > 0;

        [JsonIgnore]
        public bool IsFavoritesCategory => CategoryId == "favorites";

        partial void OnStreamCountChanged(int value)
        {
            OnPropertyChanged(nameof(HasCount));
        }

        public static void NormalizeAndPopulateCounts<T>(
            IEnumerable<Category> categories,
            IReadOnlyCollection<T> allItems,
            Func<T, string> categoryIdSelector,
            int favoritesCount)
        {
            var counts = allItems
                .GroupBy(item => categoryIdSelector(item) ?? string.Empty)
                .ToDictionary(g => g.Key, g => g.Count());

            foreach (var cat in categories)
            {
                cat.CategoryName = cat.CategoryName.Trim();
                if (cat.CategoryId == "")
                    cat.StreamCount = allItems.Count;
                else if (cat.CategoryId == "favorites")
                    cat.StreamCount = favoritesCount;
                else if (counts.TryGetValue(cat.CategoryId, out var cnt))
                    cat.StreamCount = cnt;
            }
        }
    }
}
