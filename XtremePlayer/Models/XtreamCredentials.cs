using Newtonsoft.Json;

namespace XtremePlayer.Models
{
    public class XtreamCredentials
    {
        public string Name { get; set; } = string.Empty;
        public string Server { get; set; } = string.Empty;
        public string Username { get; set; } = string.Empty;
        public string Password { get; set; } = string.Empty;

        public string BaseUrl
        {
            get
            {
                var trimmed = Server.Trim().TrimEnd('/');
                if (string.IsNullOrEmpty(trimmed)) return string.Empty;
                if (!trimmed.StartsWith("http://", StringComparison.OrdinalIgnoreCase) &&
                    !trimmed.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
                {
                    trimmed = "http://" + trimmed;
                }
                return trimmed;
            }
        }

        public string GetApiUrl(string action)
        {
            var url = $"{BaseUrl}/player_api.php?username={Uri.EscapeDataString(Username)}&password={Uri.EscapeDataString(Password)}";
            if (!string.IsNullOrEmpty(action))
                url += $"&action={Uri.EscapeDataString(action)}";
            return url;
        }

        public string GetStreamUrl(string streamId, string extension) =>
            $"{BaseUrl}/live/{Uri.EscapeDataString(Username)}/{Uri.EscapeDataString(Password)}/{streamId}.{extension}";

        public string GetSeriesStreamUrl(string streamId, string extension) =>
            $"{BaseUrl}/series/{Uri.EscapeDataString(Username)}/{Uri.EscapeDataString(Password)}/{streamId}.{(string.IsNullOrWhiteSpace(extension) ? "mp4" : extension)}";
    }
}
