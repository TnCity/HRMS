using System.Net.Http.Headers;
using System.Text;
using Microsoft.Extensions.Options;
using Newtonsoft.Json;

namespace HRMS.BLL.AI
{
    public interface INvidiaAIService
    {
        Task<string> AskAsync(string prompt, CancellationToken cancellationToken = default);

        Task<string> AskAsync(
            string systemPrompt,
            string userPrompt,
            bool? enableThinking = null,
            double? temperature = null,
            CancellationToken cancellationToken = default);
    }

    public class NvidiaAIService : INvidiaAIService
    {
        private readonly HttpClient _httpClient;
        private readonly NvidiaAISettings _settings;

        public NvidiaAIService(HttpClient httpClient, IOptions<NvidiaAISettings> options)
        {
            _httpClient = httpClient;
            _settings = options.Value;
        }

        public Task<string> AskAsync(string prompt, CancellationToken cancellationToken = default)
        {
            var messages = new List<NvidiaChatMessage>
            {
                new NvidiaChatMessage
                {
                    Role = "user",
                    Content = prompt
                }
            };

            return SendChatAsync(messages, enableThinking: null, temperature: null, cancellationToken);
        }

        public Task<string> AskAsync(
            string systemPrompt,
            string userPrompt,
            bool? enableThinking = null,
            double? temperature = null,
            CancellationToken cancellationToken = default)
        {
            var messages = new List<NvidiaChatMessage>
            {
                new NvidiaChatMessage
                {
                    Role = "system",
                    Content = systemPrompt
                },
                new NvidiaChatMessage
                {
                    Role = "user",
                    Content = userPrompt
                }
            };

            return SendChatAsync(messages, enableThinking, temperature, cancellationToken);
        }

        private async Task<string> SendChatAsync(
            List<NvidiaChatMessage> messages,
            bool? enableThinking,
            double? temperature,
            CancellationToken cancellationToken)
        {
            var apiKey = !string.IsNullOrWhiteSpace(_settings.ApiKey)
                ? _settings.ApiKey
                : Environment.GetEnvironmentVariable("NVIDIA_API_KEY");

            if (string.IsNullOrWhiteSpace(apiKey))
            {
                throw new InvalidOperationException(
                    "NVIDIA API key is not configured. Set NvidiaAISettings:ApiKey in appsettings or the NVIDIA_API_KEY environment variable.");
            }

            var endpoint = $"{_settings.BaseUrl.TrimEnd('/')}/chat/completions";
            var useThinking = enableThinking ?? _settings.EnableThinking;

            var requestPayload = new NvidiaChatRequest
            {
                Model = _settings.Model,
                Messages = messages,
                Temperature = temperature ?? _settings.Temperature,
                TopP = _settings.TopP,
                MaxTokens = _settings.MaxTokens,
                ChatTemplateKwargs = new NvidiaChatTemplateKwargs
                {
                    EnableThinking = useThinking
                },
                ReasoningBudget = useThinking ? _settings.ReasoningBudget : null,
                Stream = true
            };

            var json = JsonConvert.SerializeObject(requestPayload);

            using var requestMessage = new HttpRequestMessage(HttpMethod.Post, endpoint)
            {
                Content = new StringContent(json, Encoding.UTF8, "application/json")
            };
            requestMessage.Headers.Authorization = new AuthenticationHeaderValue("Bearer", apiKey);

            using var response = await _httpClient.SendAsync(
                requestMessage,
                HttpCompletionOption.ResponseHeadersRead,
                cancellationToken);

            if (!response.IsSuccessStatusCode)
            {
                var errorBody = await response.Content.ReadAsStringAsync(cancellationToken);
                throw new HttpRequestException(
                    $"NVIDIA API request failed with status {(int)response.StatusCode} ({response.ReasonPhrase}): {errorBody}");
            }

            var mediaType = response.Content.Headers.ContentType?.MediaType;
            if (string.Equals(mediaType, "application/json", StringComparison.OrdinalIgnoreCase))
            {
                var rawJson = await response.Content.ReadAsStringAsync(cancellationToken);
                var singleResponse = JsonConvert.DeserializeObject<NvidiaChatStreamChunk>(rawJson);
                var msg = singleResponse?.Choices?.FirstOrDefault()?.Message;
                return msg?.Content ?? msg?.ReasoningContent ?? string.Empty;
            }

            var contentBuilder = new StringBuilder();
            var reasoningBuilder = new StringBuilder();

            await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
            using var reader = new StreamReader(stream);

            string? line;
            while ((line = await reader.ReadLineAsync(cancellationToken)) != null)
            {
                if (string.IsNullOrWhiteSpace(line) || !line.StartsWith("data:", StringComparison.Ordinal))
                {
                    continue;
                }

                var data = line.Substring("data:".Length).Trim();
                if (data == "[DONE]")
                {
                    break;
                }

                var chunk = JsonConvert.DeserializeObject<NvidiaChatStreamChunk>(data);
                var delta = chunk?.Choices?.FirstOrDefault()?.Delta;
                if (delta == null)
                {
                    continue;
                }

                if (!string.IsNullOrEmpty(delta.ReasoningContent))
                {
                    reasoningBuilder.Append(delta.ReasoningContent);
                }

                if (!string.IsNullOrEmpty(delta.Content))
                {
                    contentBuilder.Append(delta.Content);
                }
            }

            return contentBuilder.Length > 0
                ? contentBuilder.ToString()
                : reasoningBuilder.ToString();
        }
    }
}

