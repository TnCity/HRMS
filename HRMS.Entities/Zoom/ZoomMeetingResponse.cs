using System.Text.Json.Serialization;

namespace HRMS.Entities
{
    public class ZoomMeetingResponse
    {
        [JsonPropertyName("id")]
        public long Id { get; set; }

        [JsonPropertyName("topic")]
        public string? Topic { get; set; }

        [JsonPropertyName("join_url")]
        public string? JoinUrl { get; set; }

        [JsonPropertyName("start_url")]
        public string? StartUrl { get; set; }

        [JsonPropertyName("password")]
        public string? Password { get; set; }

        [JsonPropertyName("host_email")]
        public string? HostEmail { get; set; }
    }
}