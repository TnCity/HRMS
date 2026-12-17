using Newtonsoft.Json;

namespace HRMS.BLL.AI
{
    public class NvidiaChatStreamChunk
    {
        [JsonProperty("choices")]
        public List<NvidiaChatChoice>? Choices { get; set; }
    }

    public class NvidiaChatChoice
    {
        [JsonProperty("delta")]
        public NvidiaChatDelta? Delta { get; set; }

        [JsonProperty("message")]
        public NvidiaChatDelta? Message { get; set; }

        [JsonProperty("finish_reason")]
        public string? FinishReason { get; set; }
    }

    public class NvidiaChatDelta
    {
        [JsonProperty("content")]
        public string? Content { get; set; }

        [JsonProperty("reasoning_content")]
        public string? ReasoningContent { get; set; }

        [JsonProperty("tool_calls")]
        public List<NvidiaToolCall>? ToolCalls { get; set; }
    }
}
