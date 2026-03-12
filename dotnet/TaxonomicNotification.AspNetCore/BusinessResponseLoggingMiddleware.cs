using System.Text.Json;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;

namespace TaxonomicNotification.AspNetCore;

public class BusinessResponseLoggingMiddleware
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
    };

    private readonly RequestDelegate _next;
    private readonly ILogger<BusinessResponseLoggingMiddleware> _logger;

    public BusinessResponseLoggingMiddleware(RequestDelegate next, ILogger<BusinessResponseLoggingMiddleware> logger)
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
                var response = await JsonSerializer.DeserializeAsync<BusinessResponseDto>(memoryStream, JsonOptions);

                if (response?.Canonical is not null && response.Message?.TaxonomyPath is not null)
                {
                    using (_logger.BeginScope(new Dictionary<string, object>
                    {
                        ["BusinessResponse.Canonical"] = response.Canonical,
                        ["BusinessResponse.TaxonomyPath"] = response.Message.TaxonomyPath,
                        ["BusinessResponse.MessageCanonical"] = response.Message.Canonical ?? "",
                    }))
                    {
                        _logger.LogInformation(
                            "Business response: {TaxonomyPath} — {MessageCanonical}",
                            response.Message.TaxonomyPath,
                            response.Message.Canonical);
                    }
                }
            }
            catch (JsonException)
            {
                // Response body is not a BusinessResponse — no enrichment needed
            }

            memoryStream.Seek(0, SeekOrigin.Begin);
        }

        await memoryStream.CopyToAsync(originalBodyStream);
    }

    private sealed class BusinessResponseDto
    {
        public string? Canonical { get; set; }
        public BusinessMessageDto? Message { get; set; }
    }

    private sealed class BusinessMessageDto
    {
        public string? Canonical { get; set; }
        public string? TaxonomyPath { get; set; }
    }
}
