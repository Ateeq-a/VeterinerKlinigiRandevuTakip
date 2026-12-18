
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;

namespace VeterinerKlinigiRandevuTakip.Services
{
    public class GroqAiAssistantService : IAiAssistantService
    {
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
            CancellationToken cancellationToken = default)
        {
            var apiKey = _configuration["Groq:ApiKey"];

            if (string.IsNullOrWhiteSpace(apiKey))
            {
                throw new InvalidOperationException(
                    "Groq API key is not configured.");
            }

            var model = _configuration["Groq:Model"]
                ?? "openai/gpt-oss-120b";

            var userMessage = $"""
                User question:
                {question}

                Verified records belonging to this user:
                {userDataJson}

                Answer using the supplied records.
                Do not invent missing information.
                Detect the language of the user's question
                and respond in the same language.
                """;

            var requestBody = new
            {
                model,
                messages = new[]
                {
                    new
                    {
                        role = "system",
                        content = AiAssistantPromptBuilder.Build()
                    },
                    new
                    {
                        role = "user",
                        content = userMessage
                    }
                }
            };

            using var request = new HttpRequestMessage(
                HttpMethod.Post,
                "https://api.groq.com/openai/v1/chat/completions");

            request.Headers.Authorization =
                new AuthenticationHeaderValue("Bearer", apiKey);

            request.Content = JsonContent.Create(requestBody);

            using var response = await _httpClient.SendAsync(
                request,
                cancellationToken);

            if (!response.IsSuccessStatusCode)
            {
                _logger.LogError(
                    "Groq request failed. Status: {StatusCode}",
                    (int)response.StatusCode);

                throw new InvalidOperationException(
                    $"AI provider error: {(int)response.StatusCode}");
            }

            var responseContent =
                await response.Content.ReadAsStringAsync(
                    cancellationToken);

            using var json = JsonDocument.Parse(responseContent);

            var choices = json.RootElement.GetProperty("choices");

            if (choices.GetArrayLength() == 0)
            {
                throw new InvalidOperationException(
                    "The AI provider returned an empty response.");
            }

            var answer = choices[0]
                .GetProperty("message")
                .GetProperty("content")
                .GetString();

            if (string.IsNullOrWhiteSpace(answer))
            {
                throw new InvalidOperationException(
                    "The AI provider returned no answer.");
            }

            return answer.Trim();
        }
    }
}
