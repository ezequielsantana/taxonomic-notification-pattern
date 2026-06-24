using System.Text.Json;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;

namespace TaxonomicNotification.AspNetCore;

public class OutcomeEnvelopeLoggingMiddleware
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
    };

    private readonly RequestDelegate _next;
    private readonly ILogger<OutcomeEnvelopeLoggingMiddleware> _logger;

    public OutcomeEnvelopeLoggingMiddleware(RequestDelegate next, ILogger<OutcomeEnvelopeLoggingMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        var originalBodyStream = context.Response.Body;

        using var memoryStream = new MemoryStream();
        context.Response.Body = memoryStream;

        await _next(context);

        memoryStream.Seek(0, SeekOrigin.Begin);

        if (context.Response.ContentType?.Contains("application/json", StringComparison.OrdinalIgnoreCase) == true)
        {
            try
            {
                var response = await JsonSerializer.DeserializeAsync<OutcomeEnvelopeDto>(memoryStream, JsonOptions);

                if (response?.Canonical is not null && response.Message?.TaxonomyPath is not null)
                {
                    using (_logger.BeginScope(new Dictionary<string, object>
                    {
                        ["OutcomeEnvelope.Canonical"] = response.Canonical,
                        ["OutcomeEnvelope.TaxonomyPath"] = response.Message.TaxonomyPath,
                        ["OutcomeEnvelope.MessageCanonical"] = response.Message.Canonical ?? "",
                    }))
                    {
                        _logger.LogInformation(
                            "Outcome envelope: {TaxonomyPath} — {MessageCanonical}",
                            response.Message.TaxonomyPath,
                            response.Message.Canonical);
                    }
                }
            }
            catch (JsonException)
            {
                // Response body is not an OutcomeEnvelope — no enrichment needed
            }

            memoryStream.Seek(0, SeekOrigin.Begin);
        }

        await memoryStream.CopyToAsync(originalBodyStream);
    }

    private sealed class OutcomeEnvelopeDto
    {
        public string? Canonical { get; set; }
        public OutcomeMessageDto? Message { get; set; }
    }

    private sealed class OutcomeMessageDto
    {
        public string? Canonical { get; set; }
        public string? TaxonomyPath { get; set; }
    }
}
