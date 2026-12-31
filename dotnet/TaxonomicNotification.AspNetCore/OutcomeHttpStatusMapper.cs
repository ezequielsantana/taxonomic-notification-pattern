using Microsoft.AspNetCore.Http;

namespace TaxonomicNotification.AspNetCore;

/// <summary>
/// Maps <see cref="OutcomeEnvelope"/> taxonomy classifications to HTTP status codes consistently across MVC and Minimal APIs.
/// </summary>
public static class OutcomeHttpStatusMapper
{
    /// <summary>
    /// Resolves the HTTP status code for the specified <see cref="OutcomeEnvelope"/>.
    /// </summary>
    /// <param name="envelope">The outcome envelope to classify.</param>
    /// <param name="options">Optional custom HTTP mapping options.</param>
    /// <returns>The resolved HTTP status code.</returns>
    public static int MapStatusCode(OutcomeEnvelope envelope, OutcomeHttpOptions? options = null)
    {
        ArgumentNullException.ThrowIfNull(envelope);
        return MapStatusCode(envelope.Message.TaxonomyPath, options);
    }

    /// <summary>
    /// Resolves the HTTP status code for the specified taxonomy path using custom rules (most-specific match first)
    /// followed by built-in taxonomy defaults:
    /// <list type="bullet">
    ///   <item><description><see cref="TaxonomicClassification.RecordNotFound"/> → 404 Not Found</description></item>
    ///   <item><description><see cref="TaxonomicClassification.ConcurrencyError"/> → 409 Conflict</description></item>
    ///   <item><description><see cref="TaxonomicClassification.Unauthorized"/> → 401 Unauthorized</description></item>
    ///   <item><description><see cref="TaxonomicClassification.Forbidden"/> → 403 Forbidden</description></item>
    ///   <item><description><see cref="TaxonomicClassification.TimeoutError"/> → 504 Gateway Timeout</description></item>
    ///   <item><description><see cref="TaxonomicClassification.UnexpectedError"/> → 500 Internal Server Error</description></item>
    ///   <item><description><see cref="TaxonomicClassification.Success"/> / <see cref="TaxonomicClassification.Warning"/> → 200 OK</description></item>
    ///   <item><description>Any other <see cref="TaxonomicClassification.Error"/> or fallback → 422 Unprocessable Entity</description></item>
    /// </list>
    /// </summary>
    /// <param name="taxonomyPath">The slash-delimited taxonomy path.</param>
    /// <param name="options">Optional custom HTTP mapping options.</param>
    /// <returns>The resolved HTTP status code.</returns>
    public static int MapStatusCode(string? taxonomyPath, OutcomeHttpOptions? options = null)
    {
        if (options is not null && options.CustomStatusMappings.Count > 0 && !string.IsNullOrEmpty(taxonomyPath))
        {
            var bestMatchLength = -1;
            int? bestStatusCode = null;

            foreach (var (taxonomy, statusCode) in options.CustomStatusMappings)
            {
                if (taxonomy.IsOrDescendantOf(taxonomyPath) && taxonomy.TaxonomyPath.Length > bestMatchLength)
                {
                    bestMatchLength = taxonomy.TaxonomyPath.Length;
                    bestStatusCode = statusCode;
                }
            }

            if (bestStatusCode.HasValue)
            {
                return bestStatusCode.Value;
            }
        }

        if (TaxonomicClassification.RecordNotFound.IsOrDescendantOf(taxonomyPath))
        {
            return StatusCodes.Status404NotFound;
        }

        if (TaxonomicClassification.ConcurrencyError.IsOrDescendantOf(taxonomyPath))
        {
            return StatusCodes.Status409Conflict;
        }

        if (TaxonomicClassification.Unauthorized.IsOrDescendantOf(taxonomyPath))
        {
            return StatusCodes.Status401Unauthorized;
        }

        if (TaxonomicClassification.Forbidden.IsOrDescendantOf(taxonomyPath))
        {
            return StatusCodes.Status403Forbidden;
        }

        if (TaxonomicClassification.TimeoutError.IsOrDescendantOf(taxonomyPath))
        {
            return StatusCodes.Status504GatewayTimeout;
        }

        if (TaxonomicClassification.UnexpectedError.IsOrDescendantOf(taxonomyPath))
        {
            return StatusCodes.Status500InternalServerError;
        }

        if (TaxonomicClassification.Success.IsOrDescendantOf(taxonomyPath)
            || TaxonomicClassification.Warning.IsOrDescendantOf(taxonomyPath))
        {
            return StatusCodes.Status200OK;
        }

        return StatusCodes.Status422UnprocessableEntity;
    }
}
