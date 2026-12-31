using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace TaxonomicNotification.AspNetCore.Extensions;

/// <summary>
/// Minimal API result extensions for <see cref="OutcomeEnvelope"/>.
/// </summary>
public static class OutcomeEnvelopeResultExtensions
{
    /// <summary>
    /// Converts an <see cref="OutcomeEnvelope"/> into an ASP.NET Core Minimal API <see cref="IResult"/>.
    /// On execution, automatically resolves <see cref="OutcomeHttpOptions"/> and <see cref="Microsoft.Extensions.Hosting.IHostEnvironment"/>
    /// from <see cref="HttpContext.RequestServices"/>, stashes the pre-redaction envelope in <see cref="HttpContext.Items"/>
    /// for <see cref="OutcomeEnvelopeLoggingMiddleware"/>, applies fail-closed disclosure control, and maps the HTTP status code.
    /// </summary>
    /// <param name="envelope">The outcome envelope to return.</param>
    /// <returns>An <see cref="IResult"/> that writes the HTTP response.</returns>
    public static IResult ToResult(this OutcomeEnvelope envelope)
    {
        ArgumentNullException.ThrowIfNull(envelope);
        return new OutcomeEnvelopeHttpResult(envelope);
    }

    private sealed class OutcomeEnvelopeHttpResult : IResult
    {
        private readonly OutcomeEnvelope _envelope;

        public OutcomeEnvelopeHttpResult(OutcomeEnvelope envelope)
        {
            _envelope = envelope;
        }

        public Task ExecuteAsync(HttpContext httpContext)
        {
            ArgumentNullException.ThrowIfNull(httpContext);

            httpContext.SetOutcomeEnvelope(_envelope);

            var services = httpContext.RequestServices;
            var options = services?.GetService<IOptions<OutcomeHttpOptions>>()?.Value;
            var wireEnvelope = OutcomeDisclosureControl.Apply(_envelope, services, options);
            var statusCode = OutcomeHttpStatusMapper.MapStatusCode(_envelope, options);

            return Results.Json(wireEnvelope, statusCode: statusCode).ExecuteAsync(httpContext);
        }
    }
}
