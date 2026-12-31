using System.Diagnostics.CodeAnalysis;
using Microsoft.AspNetCore.Http;

namespace TaxonomicNotification.AspNetCore;

/// <summary>
/// Helpers for accessing the pre-redaction <see cref="OutcomeEnvelope"/> associated with an <see cref="HttpContext"/>.
/// </summary>
public static class OutcomeEnvelopeHttpContextExtensions
{
    private static readonly object EnvelopeItemKey = new();

    internal static void SetOutcomeEnvelope(this HttpContext? httpContext, OutcomeEnvelope envelope)
    {
        if (httpContext is not null)
        {
            httpContext.Items[EnvelopeItemKey] = envelope;
        }
    }

    /// <summary>
    /// Attempts to retrieve the pre-redaction <see cref="OutcomeEnvelope"/> stashed on <paramref name="httpContext"/>
    /// by <c>ToActionResult</c> or <c>ToResult</c>.
    /// </summary>
    /// <param name="httpContext">The HTTP context.</param>
    /// <param name="envelope">The stashed outcome envelope if present.</param>
    /// <returns><see langword="true"/> if an envelope was recorded for this request; otherwise, <see langword="false"/>.</returns>
    public static bool TryGetOutcomeEnvelope(
        this HttpContext? httpContext,
        [NotNullWhen(true)] out OutcomeEnvelope? envelope)
    {
        if (httpContext is not null
            && httpContext.Items.TryGetValue(EnvelopeItemKey, out var value)
            && value is OutcomeEnvelope typed)
        {
            envelope = typed;
            return true;
        }

        envelope = null;
        return false;
    }
}
