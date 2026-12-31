using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using TaxonomicNotification.Content;

namespace TaxonomicNotification.AspNetCore;

/// <summary>
/// Applies immutable, fail-closed disclosure control to <see cref="OutcomeEnvelope"/> instances before HTTP serialization.
/// </summary>
public static class OutcomeDisclosureControl
{
    private static readonly OutcomeHttpOptions DefaultOptions = new();

    /// <summary>
    /// Returns a redacted copy of <paramref name="envelope"/> without <see cref="ExceptionContent"/> unless
    /// <paramref name="environment"/> is present and explicitly listed in
    /// <see cref="OutcomeHttpOptions.AllowedExceptionDisclosureEnvironments"/>.
    /// Never mutates <paramref name="envelope"/>.
    /// </summary>
    /// <param name="envelope">The source envelope.</param>
    /// <param name="environment">The current host environment, or <see langword="null"/> if unavailable (fail-closed).</param>
    /// <param name="options">Optional disclosure configuration; defaults to allowing <see cref="Environments.Development"/> only.</param>
    /// <returns>Either the original envelope (when allowed or not exception content) or a new redacted copy.</returns>
    public static OutcomeEnvelope Apply(
        OutcomeEnvelope envelope,
        IHostEnvironment? environment,
        OutcomeHttpOptions? options = null)
    {
        ArgumentNullException.ThrowIfNull(envelope);

        if (!IsExceptionContent(envelope))
        {
            return envelope;
        }

        var effectiveOptions = options ?? DefaultOptions;

        if (environment is not null
            && !string.IsNullOrWhiteSpace(environment.EnvironmentName)
            && effectiveOptions.AllowedExceptionDisclosureEnvironments.Contains(environment.EnvironmentName))
        {
            return envelope;
        }

        return envelope.WithoutContent();
    }

    /// <summary>
    /// Applies fail-closed disclosure control by safely resolving <see cref="IHostEnvironment"/> and
    /// <see cref="OutcomeHttpOptions"/> from <paramref name="serviceProvider"/> without throwing if either is absent.
    /// </summary>
    /// <param name="envelope">The source envelope.</param>
    /// <param name="serviceProvider">Optional request service provider.</param>
    /// <param name="options">Optional explicit options override.</param>
    /// <returns>Either the original envelope or a new redacted copy.</returns>
    public static OutcomeEnvelope Apply(
        OutcomeEnvelope envelope,
        IServiceProvider? serviceProvider,
        OutcomeHttpOptions? options = null)
    {
        ArgumentNullException.ThrowIfNull(envelope);

        var environment = serviceProvider?.GetService<IHostEnvironment>();
        var effectiveOptions = options ?? serviceProvider?.GetService<IOptions<OutcomeHttpOptions>>()?.Value;

        return Apply(envelope, environment, effectiveOptions);
    }

    internal static bool IsExceptionContent(OutcomeEnvelope envelope)
    {
        if (envelope.Content is ExceptionContent)
        {
            return true;
        }

        var contentCanonical = envelope.ContentCanonical;
        if (string.IsNullOrEmpty(contentCanonical))
        {
            return false;
        }

        return string.Equals(contentCanonical, ExceptionContent.Canonical, StringComparison.Ordinal)
            || string.Equals(contentCanonical, ExceptionContent.CanonicalSuffix, StringComparison.Ordinal)
            || contentCanonical.EndsWith("/" + ExceptionContent.CanonicalSuffix, StringComparison.Ordinal);
    }
}
