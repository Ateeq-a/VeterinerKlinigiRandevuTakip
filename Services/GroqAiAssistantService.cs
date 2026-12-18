
using System.Globalization;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

namespace VeterinerKlinigiRandevuTakip.Services
{
    public class GroqAiAssistantService : IAiAssistantService
    {
        private const int MaxToolRounds = 7;
        private const int MaxToolExecutions = 7;

        private readonly HttpClient _httpClient;
        private readonly IConfiguration _configuration;
        private readonly ILogger<GroqAiAssistantService> _logger;

        public GroqAiAssistantService(
            HttpClient httpClient,
            IConfiguration configuration,
            ILogger<GroqAiAssistantService> logger)
        {
            _httpClient = httpClient;
            _configuration = configuration;
            _logger = logger;
        }

        public async Task<string> GenerateAnswerAsync(
            string question,
            string userDataJson,
            string userId,
            CancellationToken cancellationToken = default)
        {
            var groqApiKey = _configuration["Groq:ApiKey"];
            var mcpApiKey = _configuration["Mcp:ApiKey"];

            if (string.IsNullOrWhiteSpace(groqApiKey))
                throw new InvalidOperationException(
                    "Groq API key is not configured.");

            if (string.IsNullOrWhiteSpace(mcpApiKey))
                throw new InvalidOperationException(
                    "MCP API key is not configured.");

            var model = _configuration["Groq:Model"]
                ?? "openai/gpt-oss-120b";

            var mcpUrl = _configuration["Mcp:ServerUrl"]
                ?? "http://localhost:5130/mcp";

            if (!Uri.TryCreate(
                    mcpUrl,
                    UriKind.Absolute,
                    out var mcpEndpoint))
            {
                throw new InvalidOperationException(
                    "Invalid MCP server URL.");
            }

            var mcpHeaders = CreateMcpHeaders(
                userId,
                mcpApiKey);

            var transport = new HttpClientTransport(
                new HttpClientTransportOptions
                {
                    Endpoint = mcpEndpoint,
                    TransportMode =
                        HttpTransportMode.StreamableHttp,
                    ConnectionTimeout =
                        TimeSpan.FromSeconds(20),
                    AdditionalHeaders = mcpHeaders
                });

            await using var mcpClient =
                await McpClient.CreateAsync(
                    transport,
                    cancellationToken: cancellationToken);

            var mcpTools = await mcpClient.ListToolsAsync(
                cancellationToken: cancellationToken);

            if (mcpTools.Count == 0)
            {
                throw new InvalidOperationException(
                    "No MCP tools were discovered.");
            }

            _logger.LogInformation(
                "Connected to MCP. Discovered {Count} tools.",
                mcpTools.Count);

            var toolMap = mcpTools.ToDictionary(
                tool => tool.Name,
                StringComparer.Ordinal);

            var toolDefinitions = mcpTools
                .Select(tool => (object)new
                {
                    type = "function",
                    function = new
                    {
                        name = tool.Name,
                        description = tool.Description,
                        parameters = tool.JsonSchema
                    }
                })
                .ToArray();

            var systemPrompt =
                AiAssistantPromptBuilder.Build()
                + """

                MCP TOOL INSTRUCTIONS:

                1. Use get_vaccination_schedule for vaccination
                   history and upcoming doses.

                2. Use get_available_slots for actual appointment
                   availability.

                3. IMPORTANT:
                   The get_available_slots tool accepts one date
                   per call when its schema contains a date field.

                   If the user requests a date range, call the tool
                   for each date in the requested range.
                   Do not check only one date.

                4. Use the actual service ID and pet ID.
                   Never invent IDs.

                5. Use create_appointment only after the user
                   explicitly confirms the exact appointment details.

                6. Never create an appointment more than once
                   during the same request.

                7. Never claim an appointment was booked unless
                   the MCP tool confirms the result.

                8. Never repeat an identical tool call when its
                   result is already available.

                9. Always use the user's language.

                10. If a tool fails, explain the problem honestly.

                11. Never invent availability, prices, or
                    veterinarian information.
                """;

            var userMessage = $"""
                User question:
                {question}

                Verified records belonging to this user:
                {userDataJson}

                Use MCP tools when necessary.
                Answer using verified information.
                Do not invent missing information.
                Respond in the same language as the user's question.
                """;

            var messages = new List<object>
            {
                new
                {
                    role = "system",
                    content = systemPrompt
                },
                new
                {
                    role = "user",
                    content = userMessage
                }
            };

            var toolResultCache =
                new Dictionary<string, string>(
                    StringComparer.Ordinal);

            var executedToolCount = 0;
            var appointmentCreationAttempted = false;
            var appointmentCreationCompleted = false;

            try
            {
                // Keep MCP tools enabled in EVERY Groq request.
                // This fixes the previous HTTP 400 error.

                for (var iteration = 0;
                     iteration <= MaxToolRounds;
                     iteration++)
                {
                    using var responseJson =
                        await SendGroqRequestAsync(
                            groqApiKey,
                            model,
                            messages,
                            toolDefinitions,
                            cancellationToken);

                    var root = responseJson.RootElement;

                    if (!root.TryGetProperty(
                            "choices",
                            out var choices) ||
                        choices.ValueKind != JsonValueKind.Array ||
                        choices.GetArrayLength() == 0)
                    {
                        throw new InvalidOperationException(
                            "Groq returned an empty response.");
                    }

                    var assistantMessage =
                        choices[0].GetProperty("message");

                    var answerText =
                        GetMessageContent(assistantMessage);

                    if (!assistantMessage.TryGetProperty(
                            "tool_calls",
                            out var toolCalls) ||
                        toolCalls.ValueKind != JsonValueKind.Array ||
                        toolCalls.GetArrayLength() == 0)
                    {
                        return answerText.Trim();
                    }

                    var pendingCalls =
                        new List<(string Id, string Name, string Arguments)>();

                    var assistantToolCalls =
                        new List<object>();

                    foreach (var toolCall in toolCalls.EnumerateArray())
                    {
                        if (!toolCall.TryGetProperty(
                                "id",
                                out var idElement) ||
                            !toolCall.TryGetProperty(
                                "function",
                                out var function))
                        {
                            continue;
                        }

                        var callId = idElement.GetString();

                        if (!function.TryGetProperty(
                                "name",
                                out var nameElement))
                        {
                            continue;
                        }

                        var toolName = nameElement.GetString();

                        var arguments =
                            function.TryGetProperty(
                                "arguments",
                                out var argumentsElement)
                                ? argumentsElement.GetString() ?? "{}"
                                : "{}";

                        if (string.IsNullOrWhiteSpace(callId) ||
                            string.IsNullOrWhiteSpace(toolName))
                        {
                            continue;
                        }

                        pendingCalls.Add((
                            callId,
                            toolName,
                            arguments));

                        assistantToolCalls.Add(new
                        {
                            id = callId,
                            type = "function",
                            function = new
                            {
                                name = toolName,
                                arguments
                            }
                        });
                    }

                    if (pendingCalls.Count == 0)
                    {
                        return answerText.Trim();
                    }

                    // Stop if Groq keeps requesting more tools.
                    // Never send a request without tool definitions.

                    if (iteration == MaxToolRounds)
                    {
                        _logger.LogWarning(
                            "Maximum MCP tool rounds reached.");

                        return GetToolLimitMessage(question);
                    }

                    messages.Add(new
                    {
                        role = "assistant",
                        content = string.IsNullOrWhiteSpace(answerText)
                            ? null
                            : answerText,
                        tool_calls = assistantToolCalls
                    });

                    foreach (var call in pendingCalls)
                    {
                        string toolOutput;

                        if (!toolMap.ContainsKey(call.Name))
                        {
                            toolOutput =
                                "The requested MCP tool is unavailable.";
                        }
                        else
                        {
                            string? cacheKey = null;

                            try
                            {
                                var arguments =
                                    ParseToolArguments(call.Arguments);

                                cacheKey = call.Name + ":" +
                                    JsonSerializer.Serialize(arguments);

                                if (toolResultCache.TryGetValue(
                                        cacheKey,
                                        out var cachedOutput))
                                {
                                    _logger.LogInformation(
                                        "Using cached MCP result for {ToolName}.",
                                        call.Name);

                                    toolOutput = cachedOutput;
                                }
                                else if (
                                    call.Name == "create_appointment" &&
                                    appointmentCreationAttempted)
                                {
                                    toolOutput =
                                        "Appointment creation was already attempted. " +
                                        "Do not submit another booking.";
                                }
                                else if (
                                    executedToolCount >= MaxToolExecutions)
                                {
                                    toolOutput =
                                        "MCP execution limit reached. " +
                                        "Explain this to the user.";
                                }
                                else
                                {
                                    if (call.Name == "create_appointment")
                                    {
                                        appointmentCreationAttempted = true;
                                    }

                                    executedToolCount++;

                                    _logger.LogInformation(
                                        "Executing MCP tool {ToolName}. " +
                                        "Execution {Count}/{Maximum}.",
                                        call.Name,
                                        executedToolCount,
                                        MaxToolExecutions);

                                    var result =
                                        await mcpClient.CallToolAsync(
                                            call.Name,
                                            arguments,
                                            cancellationToken:
                                                cancellationToken);

                                    toolOutput = string.Join(
                                        Environment.NewLine,
                                        result.Content
                                            .OfType<TextContentBlock>()
                                            .Select(item => item.Text));

                                    if (string.IsNullOrWhiteSpace(
                                            toolOutput))
                                    {
                                        toolOutput =
                                            JsonSerializer.Serialize(result);
                                    }

                                    if (call.Name == "create_appointment")
                                    {
                                        appointmentCreationCompleted = true;
                                    }

                                    toolResultCache[cacheKey] =
                                        toolOutput;
                                }
                            }
                            catch (Exception ex) when (
                                ex is not OperationCanceledException)
                            {
                                _logger.LogError(
                                    ex,
                                    "MCP tool {ToolName} failed.",
                                    call.Name);

                                toolOutput =
                                    "The MCP operation failed. " +
                                    "The requested action was not confirmed. " +
                                    "Do not repeat an appointment creation request.";

                                if (cacheKey != null)
                                {
                                    toolResultCache[cacheKey] =
                                        toolOutput;
                                }
                            }
                        }

                        messages.Add(new
                        {
                            role = "tool",
                            tool_call_id = call.Id,
                            name = call.Name,
                            content = toolOutput
                        });
                    }
                }
            }
            catch (GroqRateLimitException)
            {
                _logger.LogWarning(
                    "Groq rate limit reached.");

                if (appointmentCreationAttempted)
                {
                    return GetAppointmentRateLimitMessage(
                        question,
                        appointmentCreationCompleted);
                }

                return GetRateLimitMessage(question);
            }
            catch (OperationCanceledException)
                when (cancellationToken.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "AI assistant request failed for user {UserId}.",
                    userId);

                return GetRequestFailureMessage(
                    question,
                    appointmentCreationAttempted);
            }

            return GetToolLimitMessage(question);
        }

        private async Task<JsonDocument> SendGroqRequestAsync(
            string apiKey,
            string model,
            List<object> messages,
            object[] toolDefinitions,
            CancellationToken cancellationToken)
        {
            var requestBody = new Dictionary<string, object?>
            {
                ["model"] = model,
                ["messages"] = messages,

                // Always provide tools.
                ["tools"] = toolDefinitions,
                ["tool_choice"] = "auto"
            };

            using var request = new HttpRequestMessage(
                HttpMethod.Post,
                "https://api.groq.com/openai/v1/chat/completions");

            request.Headers.Authorization =
                new AuthenticationHeaderValue(
                    "Bearer",
                    apiKey);

            request.Content = JsonContent.Create(requestBody);

            using var response = await _httpClient.SendAsync(
                request,
                cancellationToken);

            var responseContent =
                await response.Content.ReadAsStringAsync(
                    cancellationToken);

            if (response.StatusCode ==
                HttpStatusCode.TooManyRequests)
            {
                _logger.LogWarning(
                    "Groq returned HTTP 429.");

                throw new GroqRateLimitException();
            }

            if (!response.IsSuccessStatusCode)
            {
                var errorDetails =
                    responseContent.Length > 3000
                        ? responseContent[..3000]
                        : responseContent;

                _logger.LogError(
                    "Groq request failed. Status: {StatusCode}. " +
                    "Response: {ResponseBody}",
                    (int)response.StatusCode,
                    errorDetails);

                throw new InvalidOperationException(
                    $"Groq API error: {(int)response.StatusCode}. " +
                    errorDetails);
            }

            return JsonDocument.Parse(responseContent);
        }

        private static string GetMessageContent(
            JsonElement message)
        {
            if (!message.TryGetProperty(
                    "content",
                    out var content) ||
                content.ValueKind == JsonValueKind.Null)
            {
                return string.Empty;
            }

            return content.ValueKind == JsonValueKind.String
                ? content.GetString() ?? string.Empty
                : content.ToString();
        }

        private static IReadOnlyDictionary<string, object?>
            ParseToolArguments(string json)
        {
            using var document = JsonDocument.Parse(
                string.IsNullOrWhiteSpace(json) ? "{}" : json);

            if (document.RootElement.ValueKind !=
                JsonValueKind.Object)
            {
                throw new InvalidOperationException(
                    "Invalid MCP tool arguments.");
            }

            var arguments =
                new Dictionary<string, object?>(
                    StringComparer.Ordinal);

            foreach (var property in
                     document.RootElement.EnumerateObject())
            {
                arguments[property.Name] =
                    property.Value.Clone();
            }

            return arguments;
        }

        private static string GetToolLimitMessage(
            string question)
        {
            if (ContainsArabic(question))
            {
                return "وصل البحث إلى الحد الأقصى لعمليات MCP. " +
                       "يرجى تضييق الفترة الزمنية والمحاولة مرة أخرى.";
            }

            if (ContainsTurkish(question))
            {
                return "MCP işlem sınırına ulaşıldı. " +
                       "Lütfen tarih aralığını daraltıp tekrar deneyin.";
            }

            return "The MCP operation limit was reached. " +
                   "Please narrow the date range and try again.";
        }

        private static string GetRequestFailureMessage(
            string question,
            bool appointmentCreationAttempted)
        {
            if (ContainsArabic(question))
            {
                return appointmentCreationAttempted
                    ? "تعذر تأكيد نتيجة محاولة الحجز. تحقق من قائمة مواعيدك قبل إعادة المحاولة."
                    : "تعذر إكمال الطلب بسبب مشكلة في خدمة الذكاء الاصطناعي أو الاتصال. حاول مرة أخرى.";
            }

            if (ContainsTurkish(question))
            {
                return appointmentCreationAttempted
                    ? "Randevu oluşturma girişiminin sonucu doğrulanamadı. Yeniden denemeden önce randevularınızı kontrol edin."
                    : "Yapay zekâ hizmetinde veya bağlantıda bir sorun oluştu. Lütfen tekrar deneyin.";
            }

            return appointmentCreationAttempted
                ? "The booking attempt could not be confirmed. Check your appointments before trying again."
                : "The AI service or connection encountered a problem. Please try again.";
        }

        private static string GetRateLimitMessage(
            string question)
        {
            if (ContainsArabic(question))
            {
                return "وصلت خدمة الذكاء الاصطناعي إلى حد الطلبات مؤقتًا. انتظر قليلًا ثم حاول مجددًا.";
            }

            if (ContainsTurkish(question))
            {
                return "Yapay zekâ hizmeti geçici olarak istek sınırına ulaştı. Lütfen biraz bekleyin.";
            }

            return "The AI service has temporarily reached its request limit. Please wait and try again.";
        }

        private static string GetAppointmentRateLimitMessage(
            string question,
            bool appointmentCreationCompleted)
        {
            if (ContainsArabic(question))
            {
                return appointmentCreationCompleted
                    ? "تم إرسال طلب الحجز إلى نظام المواعيد، لكن تعذر تأكيد النتيجة النهائية. تحقق من قائمة مواعيدك."
                    : "تعذر تأكيد نتيجة محاولة الحجز. تحقق من قائمة مواعيدك قبل إعادة المحاولة.";
            }

            if (ContainsTurkish(question))
            {
                return "Randevu işleminin sonucu doğrulanamadı. Lütfen randevularınızı kontrol edin.";
            }

            return "The booking result could not be confirmed. Please check your appointments.";
        }

        private static bool ContainsArabic(string value)
        {
            return value.Any(character =>
                character >= '\u0600' &&
                character <= '\u06FF');
        }

        private static bool ContainsTurkish(string value)
        {
            var lower = value.ToLowerInvariant();

            return lower.Contains("randevu") ||
                   lower.Contains("veteriner") ||
                   lower.Contains("müsait") ||
                   lower.Contains("musait") ||
                   lower.Contains("aşı") ||
                   lower.Contains("asi") ||
                   lower.Contains("merhaba");
        }

        private static Dictionary<string, string>
            CreateMcpHeaders(
                string userId,
                string apiKey)
        {
            var timestamp =
                DateTimeOffset.UtcNow
                    .ToUnixTimeSeconds()
                    .ToString(
                        CultureInfo.InvariantCulture);

            var payload = $"{userId}.{timestamp}";

            using var hmac = new HMACSHA256(
                Encoding.UTF8.GetBytes(apiKey));

            var signature = Convert.ToHexString(
                hmac.ComputeHash(
                    Encoding.UTF8.GetBytes(payload)));

            return new Dictionary<string, string>
            {
                ["X-VetCare-UserId"] = userId,
                ["X-VetCare-Timestamp"] = timestamp,
                ["X-VetCare-Signature"] = signature
            };
        }

        private sealed class GroqRateLimitException
            : Exception
        {
            public GroqRateLimitException()
                : base("Groq rate limit was reached.")
            {
            }
        }
    }
}
