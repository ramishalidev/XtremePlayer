using Newtonsoft.Json;

namespace XtremePlayer.Models
{
    public class ServerInfo
    {
        [JsonProperty("url")]
        public string Url { get; set; } = string.Empty;

        [JsonProperty("port")]
        public string Port { get; set; } = string.Empty;

        [JsonProperty("https_port")]
        public string HttpsPort { get; set; } = string.Empty;

        [JsonProperty("server_protocol")]
        public string ServerProtocol { get; set; } = string.Empty;

        [JsonProperty("rtmp_port")]
        public string RtmpPort { get; set; } = string.Empty;

        [JsonProperty("timezone")]
        public string Timezone { get; set; } = string.Empty;

        [JsonProperty("timestamp_now")]
        public long TimestampNow { get; set; }

        [JsonProperty("time_now")]
        public string TimeNow { get; set; } = string.Empty;
    }

    public class UserInfo
    {
        [JsonProperty("username")]
        public string Username { get; set; } = string.Empty;

        [JsonProperty("password")]
        public string Password { get; set; } = string.Empty;

        [JsonProperty("message")]
        public string Message { get; set; } = string.Empty;

        [JsonProperty("auth")]
        public int Auth { get; set; }

        [JsonProperty("status")]
        public string Status { get; set; } = string.Empty;

        [JsonProperty("exp_date")]
        public string? ExpDate { get; set; }

        [JsonProperty("is_trial")]
        public string IsTrial { get; set; } = string.Empty;

        [JsonProperty("active_cons")]
        public string ActiveCons { get; set; } = string.Empty;

        [JsonProperty("created_at")]
        public string CreatedAt { get; set; } = string.Empty;

        [JsonProperty("max_connections")]
        public string MaxConnections { get; set; } = string.Empty;

        [JsonProperty("allowed_output_formats")]
        public List<string> AllowedOutputFormats { get; set; } = new();
    }

    public class AuthenticationResponse
    {
        [JsonProperty("user_info")]
        public UserInfo? UserInfo { get; set; }

        [JsonProperty("server_info")]
        public ServerInfo? ServerInfo { get; set; }
    }
}
