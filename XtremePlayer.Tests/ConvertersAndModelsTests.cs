using System.Globalization;
using System.Windows;
using System.Windows.Media;
using XtremePlayer.Converters;
using XtremePlayer.Models;
using XtremePlayer.Services;
using Xunit;

namespace XtremePlayer.Tests
{
    public class ConvertersAndModelsTests
    {
        [Theory]
        [InlineData(true, null, Visibility.Visible)]
        [InlineData(false, null, Visibility.Collapsed)]
        [InlineData(true, "Inverse", Visibility.Collapsed)]
        [InlineData(false, "Inverse", Visibility.Visible)]
        public void BoolToVisibilityConverter_ConvertsCorrectly(bool input, string? param, Visibility expected)
        {
            var converter = new BoolToVisibilityConverter();
            var result = converter.Convert(input, typeof(Visibility), param!, CultureInfo.InvariantCulture);
            Assert.Equal(expected, result);
        }

        [Theory]
        [InlineData(null, Visibility.Collapsed)]
        [InlineData("", Visibility.Collapsed)]
        [InlineData("hello", Visibility.Visible)]
        [InlineData(0, Visibility.Collapsed)]
        [InlineData(3, Visibility.Visible)]
        public void NullToVisibilityConverter_HandlesStringsAndInts(object? input, Visibility expected)
        {
            var converter = new NullToVisibilityConverter();
            var result = converter.Convert(input!, typeof(Visibility), null!, CultureInfo.InvariantCulture);
            Assert.Equal(expected, result);
        }

        [Theory]
        [InlineData(-3.0, "☆☆☆☆☆")]
        [InlineData(0.0, "☆☆☆☆☆")]
        [InlineData(3.6, "★★★★☆")]
        [InlineData(10.0, "★★★★★")]
        public void RatingToStarsConverter_ClampsOutOfRangeValues(double rating, string expected)
        {
            var converter = new RatingToStarsConverter();
            var result = converter.Convert(rating, typeof(string), null!, CultureInfo.InvariantCulture);
            Assert.Equal(expected, result);
        }

        [Theory]
        [InlineData("", Visibility.Collapsed)]
        [InlineData("0", Visibility.Collapsed)]
        [InlineData("0.0", Visibility.Collapsed)]
        [InlineData("N/A", Visibility.Collapsed)]
        [InlineData("7.8", Visibility.Visible)]
        public void RatingVisibilityConverter_HidesEmptyOrZeroRatings(string rating, Visibility expected)
        {
            var converter = new RatingVisibilityConverter();
            var result = converter.Convert(rating, typeof(Visibility), null!, CultureInfo.InvariantCulture);
            Assert.Equal(expected, result);
        }

        [Theory]
        [InlineData("Active", 0x22, 0xC5, 0x5E)]
        [InlineData("Expired", 0xEF, 0x44, 0x44)]
        [InlineData("Banned", 0xEF, 0x44, 0x44)]
        [InlineData("Trial", 0xF5, 0x9E, 0x0B)]
        public void StatusToBrushConverter_MapsAccountStatuses(string status, byte r, byte g, byte b)
        {
            var converter = new StatusToBrushConverter();
            var brush = Assert.IsType<SolidColorBrush>(converter.Convert(status, typeof(Brush), null!, CultureInfo.InvariantCulture));
            Assert.Equal(Color.FromRgb(r, g, b), brush.Color);
        }

        [Fact]
        public void TimeSpanFormatConverter_FormatsMinutesAndHours()
        {
            var converter = new TimeSpanFormatConverter();
            Assert.Equal("05:09", converter.Convert(new TimeSpan(0, 5, 9), typeof(string), null!, CultureInfo.InvariantCulture));
            Assert.Equal("01:02:03", converter.Convert(new TimeSpan(1, 2, 3), typeof(string), null!, CultureInfo.InvariantCulture));
        }

        [Fact]
        public void EpgListing_AppliesTimeshiftHours()
        {
            var baseTs = 1700000000L;
            var epg = new EpgListing
            {
                StartTimestamp = baseTs,
                StopTimestamp = baseTs + 3600,
                TimeshiftHours = 2
            };

            var expectedStart = DateTimeOffset.FromUnixTimeSeconds(baseTs).LocalDateTime.AddHours(2);
            var expectedEnd = DateTimeOffset.FromUnixTimeSeconds(baseTs + 3600).LocalDateTime.AddHours(2);

            Assert.Equal(expectedStart, epg.StartTime);
            Assert.Equal(expectedEnd, epg.EndTime);
        }

        [Fact]
        public void DpapiHelper_RoundTripsAndPreservesLegacyPlaintext()
        {
            const string secret = "my-secret-iptv-password!";
            var protectedValue = DpapiHelper.Protect(secret);

            Assert.StartsWith("dpapi:", protectedValue, StringComparison.Ordinal);
            Assert.NotEqual(secret, protectedValue);
            Assert.Equal(protectedValue, DpapiHelper.Protect(protectedValue));
            Assert.Equal(secret, DpapiHelper.Unprotect(protectedValue));
            Assert.Equal("legacyPlain", DpapiHelper.Unprotect("legacyPlain"));
            Assert.Equal(string.Empty, DpapiHelper.Protect(string.Empty));
        }

        [Fact]
        public void MediaSortHelper_ExtractsYearRatingAndSubtitle()
        {
            Assert.Equal(2026, MediaSortHelper.ExtractYear("Delhi 2021 (2026)"));
            Assert.Equal(2024, MediaSortHelper.ExtractYear("Some Show", "2024-05-12"));
            Assert.Equal(4.2, MediaSortHelper.ExtractRating(0, "8.4"));
            Assert.Equal("2025  ·  ★ 7.9", MediaSortHelper.BuildMetadataSubtitle("Film (2025)", null, "7.9"));
            Assert.Equal("2025", MediaSortHelper.BuildMetadataSubtitle("Film (2025)", null, "0"));
        }

        [Fact]
        public void Category_NormalizeAndPopulateCounts_TrimsAndCounts()
        {
            var cats = new List<Category>
            {
                new() { CategoryId = "", CategoryName = "All Channels" },
                new() { CategoryId = "favorites", CategoryName = "Favorites" },
                new() { CategoryId = "10", CategoryName = "  ISLAMIC  " },
                new() { CategoryId = "20", CategoryName = "CRICKET" }
            };
            var channels = new List<Channel>
            {
                new() { StreamId = 1, CategoryId = "10" },
                new() { StreamId = 2, CategoryId = "10" },
                new() { StreamId = 3, CategoryId = "20" }
            };

            Category.NormalizeAndPopulateCounts(cats, channels, c => c.CategoryId, favoritesCount: 2);

            Assert.Equal(3, cats[0].StreamCount);
            Assert.Equal(2, cats[1].StreamCount);
            Assert.Equal("ISLAMIC", cats[2].CategoryName);
            Assert.Equal(2, cats[2].StreamCount);
            Assert.Equal(1, cats[3].StreamCount);
        }

        [Fact]
        public void RoundedClipConverter_ReturnsFrozenGeometry()
        {
            var converter = new RoundedClipConverter();
            var geom = Assert.IsAssignableFrom<Geometry>(
                converter.Convert(new object[] { 180.0, 220.0 }, typeof(Geometry), "10,10,0,0", CultureInfo.InvariantCulture));
            Assert.True(geom.IsFrozen);
            Assert.Null(converter.Convert(new object[] { 0.0, 220.0 }, typeof(Geometry), "10", CultureInfo.InvariantCulture));
        }
    }
}
