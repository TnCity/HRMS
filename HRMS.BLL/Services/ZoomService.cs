using HRMS.Entities;
using Microsoft.Extensions.Options;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;

namespace HRMS.BLL.Services
{
    public class ZoomService : IZoomService
    {
        private readonly HttpClient _httpClient;
        private readonly ZoomSettings _settings;

        public ZoomService(HttpClient httpClient,
                           IOptions<ZoomSettings> options)
        {
            _httpClient = httpClient;
            _settings = options.Value;
        }

        //-----------------------------------------------------
        // Get Server-to-Server OAuth Access Token
        //-----------------------------------------------------
        public async Task<string> GetAccessTokenAsync()
        {
            var credentials = Convert.ToBase64String(
                Encoding.UTF8.GetBytes(
                    $"{_settings.ClientId}:{_settings.ClientSecret}"));

            _httpClient.DefaultRequestHeaders.Authorization =
                new AuthenticationHeaderValue("Basic", credentials);

            var form = new FormUrlEncodedContent(new[]
            {
                new KeyValuePair<string,string>("grant_type","account_credentials"),
                new KeyValuePair<string,string>("account_id",_settings.AccountId)
            });

            var response = await _httpClient.PostAsync(
                "https://zoom.us/oauth/token",
                form);

            response.EnsureSuccessStatusCode();

            var token =
                await response.Content.ReadFromJsonAsync<ZoomTokenResponse>();

            return token!.AccessToken;
        }

        //-----------------------------------------------------
        // Create Zoom Meeting
        //-----------------------------------------------------
        public async Task<ZoomMeetingResponse> CreateMeetingAsync(
            CreateMeetingRequest request)
        {
            var accessToken = await GetAccessTokenAsync();

            _httpClient.DefaultRequestHeaders.Authorization =
                new AuthenticationHeaderValue("Bearer", accessToken);

            var body = new
            {
                topic = request.Topic,
                type = 2,

                start_time = request.StartTime
                    .ToUniversalTime()
                    .ToString("yyyy-MM-ddTHH:mm:ssZ"),

                duration = request.DurationMinutes,

                timezone = request.TimeZone,

                settings = new
                {
                    host_video = true,
                    participant_video = true,
                    join_before_host = true,
                    waiting_room = false
                }
            };

            var response =
                await _httpClient.PostAsJsonAsync(
                    "https://api.zoom.us/v2/users/me/meetings",
                    body);

            response.EnsureSuccessStatusCode();

            return await response.Content
                .ReadFromJsonAsync<ZoomMeetingResponse>()
                ?? new ZoomMeetingResponse();
        }

        //-----------------------------------------------------
        // SDK Signature
        //-----------------------------------------------------
        public Task<string> GenerateSdkSignatureAsync(
            long meetingNumber,
            int role)
        {
            // Will implement after Meeting SDK
            return Task.FromResult(string.Empty);
        }
    }
}