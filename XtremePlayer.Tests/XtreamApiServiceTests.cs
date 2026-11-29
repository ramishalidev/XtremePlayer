using Newtonsoft.Json;
using XtremePlayer.Models;
using XtremePlayer.Services;
using Xunit;

namespace XtremePlayer.Tests
{
    public class XtreamApiServiceTests
    {
        [Theory]
        [InlineData("SGVsbG8gV29ybGQ=", "Hello World")]
        [InlineData("Q2FmZSBHcmFuZGUgw6k=", "Cafe Grande é")]
        [InlineData("News", "News")]
        [InlineData("Live", "Live")]
        [InlineData("Morning Show", "Morning Show")]
        [InlineData("", "")]
        [InlineData(null, "")]
        public void DecodeBase64OrOriginal_DecodesBase64AndPreservesPlainText(string? input, string expected)
        {
            var actual = XtreamApiService.DecodeBase64OrOriginal(input);
            Assert.Equal(expected, actual);
        }

        [Fact]
        public void JsonSettings_HandlesEmptyStringNumbersAndEmptyEpisodeArrays()
        {
            const string json = """
                {
                  "seasons": [],
                  "info": {
                    "name": "Sample Show",
                    "backdrop_path": "https://cdn.test/bg.jpg"
                  },
                  "episodes": []
                }
                """;

            var detail = JsonConvert.DeserializeObject<SeriesDetailInfo>(json, XtreamApiService.JsonSettings);

            Assert.NotNull(detail);
            Assert.Empty(detail!.Seasons);
            Assert.Empty(detail.Episodes);
            Assert.NotNull(detail.Info);
            Assert.Single(detail.Info!.BackdropPath);
            Assert.Equal("https://cdn.test/bg.jpg", detail.Info.BackdropPath[0]);
        }

        [Fact]
        public void JsonSettings_HandlesEmptyRatingAndDurationStrings()
        {
            const string json = """
                {
                  "num": "",
                  "name": "Test Movie",
                  "stream_id": "42",
                  "rating_5based": "",
                  "container_extension": null
                }
                """;

            var vod = JsonConvert.DeserializeObject<VodInfo>(json, XtreamApiService.JsonSettings);

            Assert.NotNull(vod);
            Assert.Equal(0, vod!.Num);
            Assert.Equal(42, vod.StreamId);
            Assert.Equal(0d, vod.Rating5Based);
            Assert.Equal(string.Empty, vod.ContainerExtension);
        }

        [Fact]
        public void GetVodStreamUrl_DefaultsEmptyExtensionToMp4()
        {
            using var api = new XtreamApiService();
            api.SetCredentials(new XtreamCredentials
            {
                Server = "https://stream.test/",
                Username = "u1",
                Password = "p1"
            });

            Assert.Equal("https://stream.test/movie/u1/p1/55.mp4", api.GetVodStreamUrl(55, ""));
            Assert.Equal("https://stream.test/movie/u1/p1/55.mkv", api.GetVodStreamUrl(55, "mkv"));
        }
    }
}
