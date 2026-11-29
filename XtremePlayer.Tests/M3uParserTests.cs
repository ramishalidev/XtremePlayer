using XtremePlayer.Services;
using Xunit;

namespace XtremePlayer.Tests
{
    public class M3uParserTests
    {
        [Fact]
        public void Parse_ExtractsLiveChannelsCategoriesLogosAndTitlesWithCommas()
        {
            const string m3u = """
                #EXTM3U url-tvg="https://epg.test/guide.xml"
                #EXTINF:-1 tvg-id="espn.us" tvg-logo="https://img.test/espn.png" group-title="Sports",ESPN HD
                #EXTVLCOPT:http-user-agent=VLC
                http://stream.test/espn.m3u8
                #EXTINF:-1 tvg-id="news1" group-title="News",News, Sports & Weather
                http://stream.test/news.ts
                #EXTINF:-1,Ungrouped Channel
                http://stream.test/ungrouped.m3u8
                """;

            var result = M3uParser.Parse(m3u, "https://playlist.test/list.m3u8");

            Assert.Equal("https://epg.test/guide.xml", result.EpgUrl);
            Assert.Equal(3, result.LiveChannels.Count);
            Assert.Equal(3, result.LiveCategories.Count);

            var ch1 = result.LiveChannels[0];
            Assert.Equal("ESPN HD", ch1.Name);
            Assert.Equal("Sports", ch1.CategoryId);
            Assert.Equal("espn.us", ch1.EpgChannelId);
            Assert.Equal("https://img.test/espn.png", ch1.StreamIcon);
            Assert.Equal("http://stream.test/espn.m3u8", ch1.DirectSource);
            Assert.True(ch1.StreamId > 0);

            var ch2 = result.LiveChannels[1];
            Assert.Equal("News, Sports & Weather", ch2.Name);
            Assert.Equal("News", ch2.CategoryId);

            var ch3 = result.LiveChannels[2];
            Assert.Equal("Ungrouped Channel", ch3.Name);
            Assert.Equal("Uncategorized", ch3.CategoryId);
        }

        [Fact]
        public void Parse_SupportsExtGrpAndVodExtensions()
        {
            const string m3u = """
                #EXTM3U
                #EXTINF:-1,Action Movie
                #EXTGRP:Action
                https://cdn.test/movies/action_hero.mp4
                #EXTINF:-1 group-title="Documentary",Space Doc
                https://cdn.test/docs/space.mkv
                """;

            var result = M3uParser.Parse(m3u);

            Assert.Empty(result.LiveChannels);
            Assert.Equal(2, result.VodItems.Count);
            Assert.Equal("Action", result.VodItems[0].CategoryId);
            Assert.Equal("mp4", result.VodItems[0].ContainerExtension);
            Assert.Equal("Documentary", result.VodItems[1].CategoryId);
            Assert.Equal("mkv", result.VodItems[1].ContainerExtension);
        }

        [Fact]
        public void Parse_TreatsDirectHlsMediaPlaylistAsSinglePlayableStream()
        {
            const string hlsMedia = """
                #EXTM3U
                #EXT-X-VERSION:3
                #EXT-X-TARGETDURATION:6
                #EXT-X-MEDIA-SEQUENCE:100
                #EXTINF:6.0,
                segment100.ts
                #EXTINF:6.0,
                segment101.ts
                """;

            var result = M3uParser.Parse(hlsMedia, "https://cdn.test/live/mychannel.m3u8");

            Assert.Single(result.LiveChannels);
            Assert.Equal("mychannel", result.LiveChannels[0].Name);
            Assert.Equal("https://cdn.test/live/mychannel.m3u8", result.LiveChannels[0].DirectSource);
        }

        [Fact]
        public void ComputeStableId_IsDeterministicAndPositive()
        {
            int id1 = M3uParser.ComputeStableId("http://stream.test/ch1.m3u8");
            int id2 = M3uParser.ComputeStableId("http://stream.test/ch1.m3u8");
            int id3 = M3uParser.ComputeStableId("http://stream.test/ch2.m3u8");

            Assert.Equal(id1, id2);
            Assert.NotEqual(id1, id3);
            Assert.True(id1 > 0);
            Assert.True(id3 > 0);
        }
    }
}
