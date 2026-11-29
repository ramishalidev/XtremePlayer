using System.Text.RegularExpressions;

namespace XtremePlayer.Services
{
    public static partial class MediaSortHelper
    {
        public static readonly IReadOnlyList<string> SortOptions = new[]
        {
            "Recently Added",
            "Name (A–Z)",
            "Rating",
            "Year (Newest)"
        };

        [GeneratedRegex(@"\((\d{4})\)\s*$")]
        private static partial Regex TrailingYearRegex();

        [GeneratedRegex(@"\b(19\d{2}|20\d{2})\b")]
        private static partial Regex AnyYearRegex();

        public static int ExtractYear(string? name, string? releaseDate = null)
        {
            if (!string.IsNullOrWhiteSpace(releaseDate))
            {
                var dateMatch = AnyYearRegex().Match(releaseDate);
                if (dateMatch.Success && int.TryParse(dateMatch.Value, out var rdYear))
                    return rdYear;
            }

            if (!string.IsNullOrWhiteSpace(name))
            {
                var endMatch = TrailingYearRegex().Match(name.Trim());
                if (endMatch.Success && int.TryParse(endMatch.Groups[1].Value, out var endYear))
                    return endYear;

                var anyMatch = AnyYearRegex().Match(name);
                if (anyMatch.Success && int.TryParse(anyMatch.Value, out var nameYear))
                    return nameYear;
            }

            return 0;
        }

        public static double ExtractRating(double rating5Based, string? ratingText)
        {
            if (rating5Based > 0) return rating5Based;
            if (!string.IsNullOrWhiteSpace(ratingText) &&
                double.TryParse(ratingText.Trim(), System.Globalization.NumberStyles.Float,
                    System.Globalization.CultureInfo.InvariantCulture, out var parsed))
            {
                return parsed > 5 ? parsed / 2.0 : parsed;
            }
            return 0;
        }

        public static string BuildMetadataSubtitle(string? name, string? releaseDate, string? rating)
        {
            int year = ExtractYear(name, releaseDate);
            var cleanRating = rating?.Trim();
            bool hasRating = !string.IsNullOrEmpty(cleanRating) &&
                             cleanRating != "0" &&
                             cleanRating != "0.0" &&
                             !cleanRating.Equals("N/A", StringComparison.OrdinalIgnoreCase);

            if (year > 0 && hasRating) return $"{year}  ·  ★ {cleanRating}";
            if (year > 0) return year.ToString();
            if (hasRating) return $"★ {cleanRating}";
            return string.Empty;
        }

        public static IEnumerable<T> ApplySort<T>(
            IEnumerable<T> source,
            string? sortOption,
            Func<T, string> nameSelector,
            Func<T, string?> addedSelector,
            Func<T, double> rating5Selector,
            Func<T, string?> ratingTextSelector,
            Func<T, string?> releaseDateSelector)
        {
            return sortOption switch
            {
                "Name (A–Z)" => source.OrderBy(x => nameSelector(x), StringComparer.OrdinalIgnoreCase),
                "Rating" => source.OrderByDescending(x => ExtractRating(rating5Selector(x), ratingTextSelector(x)))
                                  .ThenBy(x => nameSelector(x), StringComparer.OrdinalIgnoreCase),
                "Year (Newest)" => source.OrderByDescending(x => ExtractYear(nameSelector(x), releaseDateSelector(x)))
                                         .ThenBy(x => nameSelector(x), StringComparer.OrdinalIgnoreCase),
                "Recently Added" => source.OrderByDescending(x =>
                    long.TryParse(addedSelector(x), out var ts) ? ts : 0L),
                _ => source
            };
        }
    }
}
