using Newtonsoft.Json;

namespace XtremePlayer.Models
{
    public class XtreamCredentials
    {
        public string Name { get; set; } = string.Empty;
        public string Server { get; set; } = string.Empty;
        public string Username { get; set; } = string.Empty;
        public string Password { get; set; } = string.Empty;

        public string BaseUrl => Server.TrimEnd('/');

        public string GetApiUrl(string action) =>
            $"{BaseUrl}/player_api.php?username={Uri.EscapeDataString(Username)}&password={Uri.EscapeDataString(Password)}&action={action}";

        public string GetStreamUrl(string streamId, string extension) =>
            $"{BaseUrl}/{Uri.EscapeDataString(Username)}/{Uri.EscapeDataString(Password)}/{streamId}.{extension}";

        public string GetSeriesStreamUrl(string streamId, string extension) =>
            $"{BaseUrl}/series/{Uri.EscapeDataString(Username)}/{Uri.EscapeDataString(Password)}/{streamId}.{extension}";
    }
}
