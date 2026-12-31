using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace TaxonomicNotification.AspNetCore.Extensions;

/// <summary>
/// ASP.NET Core MVC controller extensions for mapping <see cref="OutcomeEnvelope"/> responses.
/// </summary>
public static class ControllerBaseExtensions
{
    /// <summary>
    /// Maps an <see cref="OutcomeEnvelope"/> to an <see cref="IActionResult"/> using
    /// <see cref="OutcomeHttpStatusMapper"/> and fail-closed <see cref="OutcomeDisclosureControl"/>.
    /// Automatically resolves <see cref="OutcomeHttpOptions"/> and <see cref="Microsoft.Extensions.Hosting.IHostEnvironment"/>
    /// from <see cref="ControllerBase.HttpContext"/> when available, and stashes the pre-redaction envelope in
    /// <see cref="Microsoft.AspNetCore.Http.HttpContext.Items"/> for <see cref="OutcomeEnvelopeLoggingMiddleware"/>.
    /// </summary>
    /// <param name="controller">The MVC controller.</param>
    /// <param name="response">The outcome envelope to return.</param>
    /// <returns>An <see cref="IActionResult"/> with the mapped HTTP status code and wire-safe envelope.</returns>
    public static IActionResult ToActionResult(this ControllerBase controller, OutcomeEnvelope response)
    {
        ArgumentNullException.ThrowIfNull(controller);
        ArgumentNullException.ThrowIfNull(response);

        return ToActionResultCore(controller, response, controller.HttpContext?.RequestServices);
    }

    /// <summary>
    /// Maps an <see cref="OutcomeEnvelope"/> to an <see cref="IActionResult"/> using an explicit
    /// <see cref="IServiceProvider"/> for resolving <see cref="OutcomeHttpOptions"/> and
    /// <see cref="Microsoft.Extensions.Hosting.IHostEnvironment"/>.
    /// </summary>
    /// <param name="controller">The MVC controller.</param>
    /// <param name="response">The outcome envelope to return.</param>
    /// <param name="serviceProvider">Optional service provider used for disclosure control and custom HTTP mapping options.</param>
    /// <returns>An <see cref="IActionResult"/> with the mapped HTTP status code and wire-safe envelope.</returns>
    public static IActionResult ToActionResult(
        this ControllerBase controller,
        OutcomeEnvelope response,
        IServiceProvider? serviceProvider)
    {
        ArgumentNullException.ThrowIfNull(controller);
        ArgumentNullException.ThrowIfNull(response);

        return ToActionResultCore(controller, response, serviceProvider ?? controller.HttpContext?.RequestServices);
    }

    private static IActionResult ToActionResultCore(
        ControllerBase controller,
        OutcomeEnvelope response,
        IServiceProvider? serviceProvider)
    {
        controller.HttpContext.SetOutcomeEnvelope(response);

        var options = serviceProvider?.GetService<IOptions<OutcomeHttpOptions>>()?.Value;
        var wireEnvelope = OutcomeDisclosureControl.Apply(response, serviceProvider, options);
        var statusCode = OutcomeHttpStatusMapper.MapStatusCode(response, options);

        return new ObjectResult(wireEnvelope)
        {
            StatusCode = statusCode,
        };
    }
}
