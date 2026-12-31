using Microsoft.Extensions.DependencyInjection;

namespace TaxonomicNotification.AspNetCore.Extensions;

/// <summary>
/// Dependency injection registration extensions for <see cref="OutcomeHttpOptions"/>.
/// </summary>
public static class ServiceCollectionExtensions
{
    /// <summary>
    /// Registers <see cref="OutcomeHttpOptions"/> for <see cref="OutcomeEnvelope"/> HTTP mapping,
    /// fail-closed disclosure control, and logging middleware configuration.
    /// </summary>
    /// <param name="services">The service collection.</param>
    /// <param name="configure">Optional callback to customize <see cref="OutcomeHttpOptions"/>.</param>
    /// <returns>The <paramref name="services"/> collection for chaining.</returns>
    public static IServiceCollection AddTaxonomicNotification(
        this IServiceCollection services,
        Action<OutcomeHttpOptions>? configure = null)
    {
        ArgumentNullException.ThrowIfNull(services);

        var builder = services.AddOptions<OutcomeHttpOptions>();
        if (configure is not null)
        {
            builder.Configure(configure);
        }

        return services;
    }
}
