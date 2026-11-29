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
        [InlineData("Active", 0x4C, 0xAF, 0x50)]
        [InlineData("Expired", 0xF4, 0x43, 0x36)]
        [InlineData("Banned", 0xF4, 0x43, 0x36)]
        [InlineData("Trial", 0xFF, 0xC1, 0x07)]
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
    }
}
