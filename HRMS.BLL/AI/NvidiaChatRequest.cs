using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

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

        [JsonProperty("chat_template_kwargs", NullValueHandling = NullValueHandling.Ignore)]
        public NvidiaChatTemplateKwargs? ChatTemplateKwargs { get; set; }

        [JsonProperty("reasoning_budget", NullValueHandling = NullValueHandling.Ignore)]
        public int? ReasoningBudget { get; set; }

        [JsonProperty("tools", NullValueHandling = NullValueHandling.Ignore)]
        public List<NvidiaToolDefinition>? Tools { get; set; }

        [JsonProperty("tool_choice", NullValueHandling = NullValueHandling.Ignore)]
        public string? ToolChoice { get; set; }

        [JsonProperty("stream")]
        public bool Stream { get; set; } = false;
    }

    public class NvidiaChatMessage
    {
        [JsonProperty("role")]
        public string Role { get; set; } = "user";

        [JsonProperty("content", NullValueHandling = NullValueHandling.Ignore)]
        public string? Content { get; set; }

        [JsonProperty("tool_calls", NullValueHandling = NullValueHandling.Ignore)]
        public List<NvidiaToolCall>? ToolCalls { get; set; }

        [JsonProperty("tool_call_id", NullValueHandling = NullValueHandling.Ignore)]
        public string? ToolCallId { get; set; }

        [JsonProperty("name", NullValueHandling = NullValueHandling.Ignore)]
        public string? Name { get; set; }
    }

    public class NvidiaChatTemplateKwargs
    {
        [JsonProperty("enable_thinking")]
        public bool EnableThinking { get; set; } = true;
    }

    public class NvidiaToolDefinition
    {
        [JsonProperty("type")]
        public string Type { get; set; } = "function";

        [JsonProperty("function")]
        public NvidiaFunctionDefinition Function { get; set; } = new();
    }

    public class NvidiaFunctionDefinition
    {
        [JsonProperty("name")]
        public string Name { get; set; } = string.Empty;

        [JsonProperty("description", NullValueHandling = NullValueHandling.Ignore)]
        public string? Description { get; set; }

        [JsonProperty("parameters")]
        public JToken Parameters { get; set; } = new JObject();
    }

    public class NvidiaToolCall
    {
        [JsonProperty("id")]
        public string Id { get; set; } = string.Empty;

        [JsonProperty("type")]
        public string Type { get; set; } = "function";

        [JsonProperty("function")]
        public NvidiaFunctionCall Function { get; set; } = new();
    }

    public class NvidiaFunctionCall
    {
        [JsonProperty("name")]
        public string Name { get; set; } = string.Empty;

        [JsonProperty("arguments")]
        public string Arguments { get; set; } = "{}";
    }
}
