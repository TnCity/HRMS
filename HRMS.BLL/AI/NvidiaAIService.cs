using System.IO.Pipelines;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using HRMS.BLL.MCP;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;
using ModelContextProtocol.Server;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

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
        private const int MaxToolCallRounds = 5;

        private readonly HttpClient _httpClient;
        private readonly NvidiaAISettings _settings;
        private readonly IServiceProvider _serviceProvider;
        private readonly IOptions<McpServerOptions> _mcpServerOptions;
        private readonly IMcpExecutionContext _executionContext;
        private readonly ILoggerFactory _loggerFactory;

        public NvidiaAIService(
            HttpClient httpClient,
            IOptions<NvidiaAISettings> options,
            IServiceProvider serviceProvider,
            IOptions<McpServerOptions> mcpServerOptions,
            IMcpExecutionContext executionContext,
            ILoggerFactory loggerFactory)
        {
            _httpClient = httpClient;
            _settings = options.Value;
            _serviceProvider = serviceProvider;
            _mcpServerOptions = mcpServerOptions;
            _executionContext = executionContext;
            _loggerFactory = loggerFactory;
        }

        public Task<string> AskAsync(string prompt, CancellationToken cancellationToken = default)
        {
            var apiKey = GetApiKey();
            return SendMcpChatAsync(prompt, apiKey, cancellationToken);
        }

        public Task<string> AskAsync(
            string systemPrompt,
            string userPrompt,
            bool? enableThinking = null,
            double? temperature = null,
            CancellationToken cancellationToken = default)
        {
            var apiKey = GetApiKey();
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

            return SendDirectChatAsync(messages, apiKey, enableThinking, temperature, cancellationToken);
        }

        private string GetApiKey()
        {
            var apiKey = !string.IsNullOrWhiteSpace(_settings.ApiKey)
                ? _settings.ApiKey
                : Environment.GetEnvironmentVariable("NVIDIA_API_KEY");

            if (string.IsNullOrWhiteSpace(apiKey))
            {
                throw new InvalidOperationException(
                    "NVIDIA API key is not configured. Set NvidiaAISettings:ApiKey in appsettings or the NVIDIA_API_KEY environment variable.");
            }

            return apiKey;
        }

        private NvidiaChatRequest BuildChatRequest(
            List<NvidiaChatMessage> messages,
            bool? enableThinking,
            double? temperature,
            bool stream,
            List<NvidiaToolDefinition>? tools = null)
        {
            var useThinking = enableThinking ?? _settings.EnableThinking;
            return new NvidiaChatRequest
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
                Tools = tools != null && tools.Count > 0 ? tools : null,
                ToolChoice = tools != null && tools.Count > 0 ? "auto" : null,
                Stream = stream
            };
        }

        private async Task<string> SendDirectChatAsync(
            List<NvidiaChatMessage> messages,
            string apiKey,
            bool? enableThinking,
            double? temperature,
            CancellationToken cancellationToken)
        {
            var endpoint = $"{_settings.BaseUrl.TrimEnd('/')}/chat/completions";
            var requestPayload = BuildChatRequest(messages, enableThinking, temperature, stream: true);
            var responseMessage = await SendChatCompletionAsync(endpoint, apiKey, requestPayload, cancellationToken);
            return responseMessage?.Content
                ?? responseMessage?.ReasoningContent
                ?? string.Empty;
        }

        private async Task<string> SendMcpChatAsync(
            string prompt,
            string apiKey,
            CancellationToken cancellationToken)
        {
            var clientToServer = new Pipe();
            var serverToClient = new Pipe();
            using var serverCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);

            await using var serverTransport = new StreamServerTransport(
                clientToServer.Reader.AsStream(),
                serverToClient.Writer.AsStream(),
                "hrms-inproc",
                _loggerFactory);

            await using var mcpServer = McpServer.Create(
                serverTransport,
                _mcpServerOptions.Value,
                _loggerFactory,
                _serviceProvider);

            var serverTask = mcpServer.RunAsync(serverCts.Token);

            var clientTransport = new StreamClientTransport(
                clientToServer.Writer.AsStream(),
                serverToClient.Reader.AsStream(),
                _loggerFactory);

            McpClient? mcpClient = null;
            try
            {
                mcpClient = await McpClient.CreateAsync(
                    clientTransport,
                    loggerFactory: _loggerFactory,
                    cancellationToken: cancellationToken);

                var mcpTools = await mcpClient.ListToolsAsync(cancellationToken: cancellationToken);
                var toolDefinitions = mcpTools
                    .Select(t => new NvidiaToolDefinition
                    {
                        Type = "function",
                        Function = new NvidiaFunctionDefinition
                        {
                            Name = t.Name,
                            Description = t.Description,
                            Parameters = JToken.Parse(t.JsonSchema.GetRawText())
                        }
                    })
                    .ToList();

                var scopeDescription = _executionContext.IsAdmin
                    ? "Admin (full organization access)"
                    : _executionContext.EmployeeId.HasValue
                        ? $"Employee ID {_executionContext.EmployeeId.Value} (self-scoped for personal records)"
                        : "Guest / unauthenticated";

                var messages = new List<NvidiaChatMessage>
                {
                    new NvidiaChatMessage
                    {
                        Role = "system",
                        Content =
                            "You are the HRMS AI Assistant. Use the available HRMS MCP tools whenever the user asks about employees, departments, attendance, leave requests, holidays, open jobs, tasks, or scheduled meetings. Never invent database numbers or records. If a tool returns an authorization error, explain clearly what role or login is required. Current caller scope: " +
                            scopeDescription
                    },
                    new NvidiaChatMessage
                    {
                        Role = "user",
                        Content = prompt
                    }
                };

                var endpoint = $"{_settings.BaseUrl.TrimEnd('/')}/chat/completions";

                for (var round = 0; round < MaxToolCallRounds; round++)
                {
                    var requestPayload = BuildChatRequest(
                        messages,
                        enableThinking: null,
                        temperature: null,
                        stream: false,
                        tools: toolDefinitions);

                    var responseMessage = await SendChatCompletionAsync(
                        endpoint,
                        apiKey,
                        requestPayload,
                        cancellationToken);

                    if (responseMessage?.ToolCalls == null || responseMessage.ToolCalls.Count == 0)
                    {
                        return responseMessage?.Content
                            ?? responseMessage?.ReasoningContent
                            ?? string.Empty;
                    }

                    messages.Add(new NvidiaChatMessage
                    {
                        Role = "assistant",
                        Content = responseMessage.Content,
                        ToolCalls = responseMessage.ToolCalls
                    });

                    foreach (var toolCall in responseMessage.ToolCalls)
                    {
                        var toolOutput = await InvokeMcpToolAsync(mcpClient, toolCall, cancellationToken);
                        messages.Add(new NvidiaChatMessage
                        {
                            Role = "tool",
                            ToolCallId = toolCall.Id,
                            Name = toolCall.Function.Name,
                            Content = toolOutput
                        });
                    }
                }

                // Final pass without tools if max tool rounds were reached
                var finalPayload = BuildChatRequest(messages, enableThinking: null, temperature: null, stream: false);
                var finalMessage = await SendChatCompletionAsync(endpoint, apiKey, finalPayload, cancellationToken);
                return finalMessage?.Content ?? finalMessage?.ReasoningContent ?? string.Empty;
            }
            finally
            {
                if (mcpClient != null)
                {
                    await mcpClient.DisposeAsync();
                }

                await clientToServer.Writer.CompleteAsync();
                await serverToClient.Writer.CompleteAsync();
                serverCts.Cancel();

                try
                {
                    await serverTask;
                }
                catch (OperationCanceledException)
                {
                    // Expected on shutdown of in-memory MCP server
                }
            }
        }

        private async Task<NvidiaChatDelta?> SendChatCompletionAsync(
            string endpoint,
            string apiKey,
            NvidiaChatRequest requestPayload,
            CancellationToken cancellationToken)
        {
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
            if (!requestPayload.Stream ||
                string.Equals(mediaType, "application/json", StringComparison.OrdinalIgnoreCase))
            {
                var rawJson = await response.Content.ReadAsStringAsync(cancellationToken);
                var singleResponse = JsonConvert.DeserializeObject<NvidiaChatStreamChunk>(rawJson);
                return singleResponse?.Choices?.FirstOrDefault()?.Message;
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

            return new NvidiaChatDelta
            {
                Content = contentBuilder.Length > 0 ? contentBuilder.ToString() : null,
                ReasoningContent = reasoningBuilder.Length > 0 ? reasoningBuilder.ToString() : null
            };
        }

        private static async Task<string> InvokeMcpToolAsync(
            McpClient mcpClient,
            NvidiaToolCall toolCall,
            CancellationToken cancellationToken)
        {
            Dictionary<string, object?>? args = null;
            if (!string.IsNullOrWhiteSpace(toolCall.Function.Arguments))
            {
                try
                {
                    args = System.Text.Json.JsonSerializer.Deserialize<Dictionary<string, object?>>(
                        toolCall.Function.Arguments);
                }
                catch (System.Text.Json.JsonException ex)
                {
                    return $"{{\"error\": \"Invalid tool arguments JSON: {ex.Message}\"}}";
                }
            }

            try
            {
                var result = await mcpClient.CallToolAsync(
                    toolCall.Function.Name,
                    args,
                    cancellationToken: cancellationToken);

                var texts = result.Content
                    .OfType<TextContentBlock>()
                    .Select(b => b.Text)
                    .Where(t => !string.IsNullOrEmpty(t));

                var joined = string.Join("\n", texts);
                return string.IsNullOrEmpty(joined) ? "{}" : joined;
            }
            catch (Exception ex)
            {
                return $"{{\"error\": \"{ex.Message.Replace("\"", "'")}\"}}";
            }
        }
    }
}
