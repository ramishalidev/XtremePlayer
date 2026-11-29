using System.Collections.Concurrent;
using System.IO;
using System.Net.Http;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace XtremePlayer.Converters
{
    /// <summary>
    /// Attached property helper for bounded, downscaled, cached async image loading in virtualized lists.
    /// </summary>
    public static class ImageHelper
    {
        private const int MaxCacheEntries = 600;
        private static readonly SemaphoreSlim DownloadGate = new(8);
        private static readonly ConcurrentDictionary<string, BitmapSource> Cache = new();
        private static readonly ConcurrentQueue<string> CacheOrder = new();
        private static readonly HttpClient HttpClient = CreateHttpClient();

        public static readonly DependencyProperty SourceUrlProperty =
            DependencyProperty.RegisterAttached(
                "SourceUrl",
                typeof(string),
                typeof(ImageHelper),
                new PropertyMetadata(null, OnSourceUrlChanged));

        public static readonly DependencyProperty DecodeWidthProperty =
            DependencyProperty.RegisterAttached(
                "DecodeWidth",
                typeof(int),
                typeof(ImageHelper),
                new PropertyMetadata(200));

        public static string? GetSourceUrl(DependencyObject obj) => (string?)obj.GetValue(SourceUrlProperty);
        public static void SetSourceUrl(DependencyObject obj, string? value) => obj.SetValue(SourceUrlProperty, value);

        public static int GetDecodeWidth(DependencyObject obj) => (int)obj.GetValue(DecodeWidthProperty);
        public static void SetDecodeWidth(DependencyObject obj, int value) => obj.SetValue(DecodeWidthProperty, value);

        public static bool AllowInsecureSsl { get; set; }

        private static HttpClient CreateHttpClient()
        {
            var handler = new HttpClientHandler
            {
                ServerCertificateCustomValidationCallback = (_, _, _, errors) =>
                    errors == System.Net.Security.SslPolicyErrors.None || AllowInsecureSsl
            };
            var client = new HttpClient(handler) { Timeout = TimeSpan.FromSeconds(10) };
            client.DefaultRequestHeaders.Add("User-Agent", "XtremePlayer/1.0");
            return client;
        }

        private static void OnSourceUrlChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            if (d is not Image image) return;

            var url = e.NewValue as string;
            if (string.IsNullOrWhiteSpace(url) ||
                !Uri.TryCreate(url, UriKind.Absolute, out var uri) ||
                (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps))
            {
                image.Source = null;
                return;
            }

            int decodeWidth = GetDecodeWidth(image);
            string cacheKey = $"{decodeWidth}:{url}";

            if (Cache.TryGetValue(cacheKey, out var cached))
            {
                image.Source = cached;
                return;
            }

            // Clear stale recycled image immediately while loading
            image.Source = null;
            _ = LoadImageAsync(image, url, uri, decodeWidth, cacheKey);
        }

        private static async Task LoadImageAsync(Image image, string rawUrl, Uri uri, int decodeWidth, string cacheKey)
        {
            await DownloadGate.WaitAsync().ConfigureAwait(false);
            try
            {
                // Skip network fetch if container already recycled to a different URL
                string? currentUrl = await image.Dispatcher.InvokeAsync(() => GetSourceUrl(image));
                if (!string.Equals(currentUrl, rawUrl, StringComparison.Ordinal))
                    return;

                if (Cache.TryGetValue(cacheKey, out var alreadyCached))
                {
                    await image.Dispatcher.InvokeAsync(() =>
                    {
                        if (string.Equals(GetSourceUrl(image), rawUrl, StringComparison.Ordinal))
                            image.Source = alreadyCached;
                    });
                    return;
                }

                var bytes = await HttpClient.GetByteArrayAsync(uri).ConfigureAwait(false);
                if (bytes.Length == 0) return;

                var bitmap = new BitmapImage();
                using (var ms = new MemoryStream(bytes))
                {
                    bitmap.BeginInit();
                    bitmap.StreamSource = ms;
                    bitmap.CacheOption = BitmapCacheOption.OnLoad;
                    bitmap.DecodePixelWidth = decodeWidth;
                    bitmap.EndInit();
                }
                bitmap.Freeze();

                AddToCache(cacheKey, bitmap);

                await image.Dispatcher.InvokeAsync(() =>
                {
                    if (string.Equals(GetSourceUrl(image), rawUrl, StringComparison.Ordinal))
                        image.Source = bitmap;
                });
            }
            catch
            {
                // Keep placeholder visible on failed image loads
            }
            finally
            {
                DownloadGate.Release();
            }
        }

        private static void AddToCache(string key, BitmapSource bitmap)
        {
            if (Cache.TryAdd(key, bitmap))
            {
                CacheOrder.Enqueue(key);
                while (Cache.Count > MaxCacheEntries && CacheOrder.TryDequeue(out var oldest))
                {
                    Cache.TryRemove(oldest, out _);
                }
            }
        }
    }
}
