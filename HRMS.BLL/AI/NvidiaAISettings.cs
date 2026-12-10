namespace HRMS.BLL.AI
{
    public class NvidiaAISettings
    {
        public string BaseUrl { get; set; } = "https://integrate.api.nvidia.com/v1";
        public string ApiKey { get; set; } = string.Empty;
        public string Model { get; set; } = "nvidia/nemotron-3.5-lightning-30b-a3b";
        public double Temperature { get; set; } = 1.0;
        public double TopP { get; set; } = 0.95;
        public int MaxTokens { get; set; } = 8192;
        public bool EnableThinking { get; set; } = true;
        public int ReasoningBudget { get; set; } = 16384;
    }
}

