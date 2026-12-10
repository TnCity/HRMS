using Newtonsoft.Json;

namespace HRMS.BLL.AI
{
    public class NvidiaChatRequest
    {
        [JsonProperty("model")]
        public string Model { get; set; } = string.Empty;

        [JsonProperty("messages")]
        public List<NvidiaChatMessage> Messages { get; set; } = new();

        [JsonProperty("temperature")]
        public double Temperature { get; set; } = 1.0;

        [JsonProperty("top_p")]
        public double TopP { get; set; } = 0.95;

        [JsonProperty("max_tokens")]
        public int MaxTokens { get; set; } = 8192;

        [JsonProperty("chat_template_kwargs")]
        public NvidiaChatTemplateKwargs? ChatTemplateKwargs { get; set; }

        [JsonProperty("reasoning_budget")]
        public int? ReasoningBudget { get; set; }

        [JsonProperty("stream")]
        public bool Stream { get; set; } = true;
    }

    public class NvidiaChatMessage
    {
        [JsonProperty("role")]
        public string Role { get; set; } = "user";

        [JsonProperty("content")]
        public string Content { get; set; } = string.Empty;
    }

    public class NvidiaChatTemplateKwargs
    {
        [JsonProperty("enable_thinking")]
        public bool EnableThinking { get; set; } = true;
    }
}

