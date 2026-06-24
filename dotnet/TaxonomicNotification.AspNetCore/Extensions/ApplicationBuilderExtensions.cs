using Microsoft.AspNetCore.Builder;

namespace TaxonomicNotification.AspNetCore.Extensions;

public static class ApplicationBuilderExtensions
{
    /// <summary>
    /// Adds middleware that enriches structured logs with taxonomy metadata
    /// from OutcomeEnvelope payloads in the response body.
    /// </summary>
    public static IApplicationBuilder UseOutcomeEnvelopeLogging(this IApplicationBuilder app)
    {
        return app.UseMiddleware<OutcomeEnvelopeLoggingMiddleware>();
    }
}
