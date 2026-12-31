using Microsoft.AspNetCore.Builder;

namespace TaxonomicNotification.AspNetCore.Extensions;

/// <summary>
/// Middleware registration extensions for <see cref="OutcomeEnvelopeLoggingMiddleware"/>.
/// </summary>
public static class ApplicationBuilderExtensions
{
    /// <summary>
    /// Adds zero-buffering middleware that enriches structured logs and optional <see cref="System.Diagnostics.Activity"/> tags
    /// using the pre-redaction <see cref="OutcomeEnvelope"/> recorded by <c>ToActionResult</c> or <c>ToResult</c>.
    /// </summary>
    /// <param name="app">The application builder.</param>
    /// <returns>The <paramref name="app"/> builder for chaining.</returns>
    public static IApplicationBuilder UseOutcomeEnvelopeLogging(this IApplicationBuilder app)
    {
        ArgumentNullException.ThrowIfNull(app);
        return app.UseMiddleware<OutcomeEnvelopeLoggingMiddleware>();
    }
}
