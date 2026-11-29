using XtremePlayer.Models;
using Xunit;

namespace XtremePlayer.Tests
{
    public class XtreamCredentialsTests
    {
        [Theory]
        [InlineData("iptv.example.com:8080/", "http://iptv.example.com:8080")]
        [InlineData("http://iptv.example.com/", "http://iptv.example.com")]
        [InlineData("https://iptv.example.com:8443///", "https://iptv.example.com:8443")]
        [InlineData("  https://iptv.example.com  ", "https://iptv.example.com")]
        [InlineData("", "")]
        public void BaseUrl_NormalizesSchemeAndTrailingSlash(string server, string expected)
        {
            var creds = new XtreamCredentials { Server = server };
            Assert.Equal(expected, creds.BaseUrl);
        }

        [Fact]
        public void GetApiUrl_EscapesCredentialsAndOmitsEmptyAction()
        {
            var creds = new XtreamCredentials
            {
                Server = "https://panel.test/",
                Username = "user name",
                Password = "p@ss&word"
            };

            var authUrl = creds.GetApiUrl(string.Empty);
            Assert.Equal("https://panel.test/player_api.php?username=user%20name&password=p%40ss%26word", authUrl);

            var catsUrl = creds.GetApiUrl("get_live_categories");
            Assert.Equal("https://panel.test/player_api.php?username=user%20name&password=p%40ss%26word&action=get_live_categories", catsUrl);
        }

        [Fact]
        public void GetStreamUrl_UsesLivePath()
        {
            var creds = new XtreamCredentials
            {
                Server = "http://panel.test",
                Username = "alice",
                Password = "secret"
            };

            Assert.Equal("http://panel.test/live/alice/secret/1234.ts", creds.GetStreamUrl("1234", "ts"));
        }

        [Fact]
        public void GetSeriesStreamUrl_DefaultsEmptyExtensionToMp4()
        {
            var creds = new XtreamCredentials
            {
                Server = "http://panel.test",
                Username = "alice",
                Password = "secret"
            };

            Assert.Equal("http://panel.test/series/alice/secret/999.mp4", creds.GetSeriesStreamUrl("999", ""));
            Assert.Equal("http://panel.test/series/alice/secret/999.mkv", creds.GetSeriesStreamUrl("999", "mkv"));
        }
    }
}
