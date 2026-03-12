using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace TaxonomicNotification.AspNetCore.Extensions;

public static class ControllerBaseExtensions
{
    /// <summary>
    /// Maps a <see cref="BusinessResponse"/> to an appropriate <see cref="IActionResult"/>
    /// using default taxonomy-to-HTTP-status mappings:
    /// <list type="bullet">
    ///   <item><description>RecordNotFound → 404 NotFound</description></item>
    ///   <item><description>ConcurrencyError → 409 Conflict</description></item>
    ///   <item><description>Success → 200 OK</description></item>
    ///   <item><description>Error (fallback) → 422 UnprocessableEntity</description></item>
    /// </list>
    /// </summary>
    public static IActionResult ToActionResult(this ControllerBase controller, BusinessResponse response)
    {
        var taxonomyPath = response.Message.TaxonomyPath;

        if (TaxonomicClassification.RecordNotFound.IsOrDescendantOf(taxonomyPath))
            return controller.NotFound(response);

        if (TaxonomicClassification.ConcurrencyError.IsOrDescendantOf(taxonomyPath))
            return controller.Conflict(response);

        if (TaxonomicClassification.Success.IsOrDescendantOf(taxonomyPath))
            return controller.Ok(response);

        return controller.UnprocessableEntity(response);
    }

    /// <summary>
    /// Maps a <see cref="BusinessResponse"/> to an appropriate <see cref="IActionResult"/>,
    /// applying environment-aware disclosure control: development/test environments receive
    /// full diagnostic details, production environments receive only information safe for callers.
    /// </summary>
    /// <remarks>
    /// Follows OWASP Error Handling Principles: error responses must not expose infrastructure
    /// internals (database names, stack traces, configuration) in production, but should provide
    /// rich debugging information in non-production environments.
    ///
    /// Exception content (ContentCanonical = "com.company/business-response/content/exception") is stripped
    /// from production HTTP responses. Full details remain available in logs via ILogger/middleware.
    /// </remarks>
    public static IActionResult ToActionResult(
        this ControllerBase controller,
        BusinessResponse response,
        IServiceProvider serviceProvider)
    {
        var environment = serviceProvider.GetRequiredService<IHostEnvironment>();

        // In production, apply disclosure control: strip exception details from HTTP response
        if (environment.IsProduction())
        {
            ApplyDisclosureControl(response);
        }

        var taxonomyPath = response.Message.TaxonomyPath;

        if (TaxonomicClassification.RecordNotFound.IsOrDescendantOf(taxonomyPath))
            return controller.NotFound(response);

        if (TaxonomicClassification.ConcurrencyError.IsOrDescendantOf(taxonomyPath))
            return controller.Conflict(response);

        if (TaxonomicClassification.Success.IsOrDescendantOf(taxonomyPath))
            return controller.Ok(response);

        return controller.UnprocessableEntity(response);
    }

    /// <summary>
    /// Applies disclosure control to a <see cref="BusinessResponse"/> for production.
    /// Removes exception details (Content and ContentCanonical) from HTTP responses
    /// when the content represents exception diagnostics.
    /// Full details remain available in structured logs via ILogger/middleware.
    /// </summary>
    private static void ApplyDisclosureControl(BusinessResponse response)
    {
        if (response.ContentCanonical == BusinessResponse.ExceptionContent.Canonical)
        {
            response.Content = null;
            response.ContentCanonical = null;
        }
    }
}
