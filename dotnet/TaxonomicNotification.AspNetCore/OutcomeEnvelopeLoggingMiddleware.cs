using System.Diagnostics;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using TaxonomicNotification.Content;

namespace TaxonomicNotification.AspNetCore;

/// <summary>
/// Zero-buffering middleware that reads the pre-redaction <see cref="OutcomeEnvelope"/> recorded in
/// <see cref="HttpContext.Items"/> by <c>ToActionResult</c> or <c>ToResult</c>, enriching structured logs
/// (including unredacted <see cref="ExceptionContent"/> at <see cref="LogLevel.Error"/>) and optionally
/// tagging <see cref="Activity.Current"/> with low-cardinality taxonomy metadata.
/// </summary>
public sealed class OutcomeEnvelopeLoggingMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<OutcomeEnvelopeLoggingMiddleware> _logger;
    private readonly OutcomeHttpOptions _options;

    /// <summary>
    /// Initializes a new instance of <see cref="OutcomeEnvelopeLoggingMiddleware"/>.
    /// </summary>
    /// <param name="next">The next middleware in the pipeline.</param>
    /// <param name="logger">The structured logger.</param>
    /// <param name="options">Optional HTTP/telemetry configuration.</param>
    public OutcomeEnvelopeLoggingMiddleware(
        RequestDelegate next,
        ILogger<OutcomeEnvelopeLoggingMiddleware> logger,
        IOptions<OutcomeHttpOptions>? options = null)
    {
        _next = next ?? throw new ArgumentNullException(nameof(next));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        _options = options?.Value ?? new OutcomeHttpOptions();
    }

    /// <summary>
    /// Invokes the middleware without buffering the HTTP response stream.
    /// </summary>
    /// <param name="context">The current HTTP context.</param>
    public async Task InvokeAsync(HttpContext context)
    {
        await _next(context);

        if (!context.TryGetOutcomeEnvelope(out var envelope))
        {
            return;
        }

        if (_options.EnableActivityTagging && Activity.Current is { } activity)
        {
            activity.SetTag("outcome.taxonomy", envelope.Message.TaxonomyPath);
            activity.SetTag("outcome.canonical", envelope.Message.Canonical);

            if (!string.IsNullOrEmpty(envelope.Message.BoundedContext))
            {
                activity.SetTag("outcome.bounded_context", envelope.Message.BoundedContext);
            }
        }

        var scopeState = new Dictionary<string, object?>
        {
            ["OutcomeEnvelope.Canonical"] = envelope.Canonical,
            ["OutcomeEnvelope.TaxonomyPath"] = envelope.Message.TaxonomyPath,
            ["OutcomeEnvelope.MessageCanonical"] = envelope.Message.Canonical,
            ["OutcomeEnvelope.BoundedContext"] = envelope.Message.BoundedContext ?? string.Empty,
            ["OutcomeEnvelope.ContentCanonical"] = envelope.ContentCanonical ?? string.Empty,
            ["OutcomeEnvelope.SecondaryMessageCount"] = envelope.SecondaryMessages.Count,
        };

        using (_logger.BeginScope(scopeState))
        {
            if (envelope.TryGetContent<ExceptionContent>(out var exceptionContent))
            {
                _logger.LogError(
                    "Outcome envelope exception: {TaxonomyPath} — {MessageCanonical} | {ExceptionType}: {ExceptionMessage} | InnerException: {InnerException} | StackTrace: {StackTrace}",
                    envelope.Message.TaxonomyPath,
                    envelope.Message.Canonical,
                    exceptionContent.ExceptionType,
                    exceptionContent.ExceptionMessage,
                    exceptionContent.InnerException,
                    exceptionContent.StackTrace);
                return;
            }

            if (TaxonomicClassification.UnexpectedError.IsOrDescendantOf(envelope.Message.TaxonomyPath))
            {
                _logger.LogError(
                    "Outcome envelope unexpected error: {TaxonomyPath} — {MessageCanonical} (SecondaryMessages: {SecondaryMessageCount})",
                    envelope.Message.TaxonomyPath,
                    envelope.Message.Canonical,
                    envelope.SecondaryMessages.Count);
                return;
            }

            if (TaxonomicClassification.Warning.IsOrDescendantOf(envelope.Message.TaxonomyPath))
            {
                _logger.LogWarning(
                    "Outcome envelope warning: {TaxonomyPath} — {MessageCanonical} (SecondaryMessages: {SecondaryMessageCount})",
                    envelope.Message.TaxonomyPath,
                    envelope.Message.Canonical,
                    envelope.SecondaryMessages.Count);
                return;
            }

            _logger.LogInformation(
                "Outcome envelope: {TaxonomyPath} — {MessageCanonical} (SecondaryMessages: {SecondaryMessageCount})",
                envelope.Message.TaxonomyPath,
                envelope.Message.Canonical,
                envelope.SecondaryMessages.Count);
        }
    }
}
