namespace HRMS.Entities
{
    public class ZoomSettings
    {
        public string AccountId { get; set; } = string.Empty;

        public string ClientId { get; set; } = string.Empty;

        public string ClientSecret { get; set; } = string.Empty;

        // Meeting SDK Credentials
        public string SdkKey { get; set; } = string.Empty;

        public string SdkSecret { get; set; } = string.Empty;

        
        public string WebhookSecretToken { get; set; } = string.Empty;
    }
}