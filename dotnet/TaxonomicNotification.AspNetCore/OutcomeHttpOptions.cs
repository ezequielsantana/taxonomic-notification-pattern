using Microsoft.Extensions.Hosting;

namespace TaxonomicNotification.AspNetCore;

/// <summary>
/// Configuration options controlling HTTP status mapping, exception disclosure, and tracing for <see cref="OutcomeEnvelope"/> responses.
/// </summary>
public sealed class OutcomeHttpOptions
{
    private readonly Dictionary<TaxonomyItem, int> _customStatusMappings = new();

    /// <summary>
    /// Gets the set of host environment names allowed to receive unredacted <see cref="TaxonomicNotification.Content.ExceptionContent"/>
    /// in HTTP responses. Defaults to <see cref="Environments.Development"/> only (fail-closed).
    /// </summary>
    public ISet<string> AllowedExceptionDisclosureEnvironments { get; } =
        new HashSet<string>(StringComparer.OrdinalIgnoreCase) { Environments.Development };

    /// <summary>
    /// Gets or sets whether <see cref="OutcomeEnvelopeLoggingMiddleware"/> tags <see cref="System.Diagnostics.Activity.Current"/>
    /// with low-cardinality outcome attributes (<c>outcome.taxonomy</c>, <c>outcome.canonical</c>, <c>outcome.bounded_context</c>).
    /// Defaults to <see langword="true"/>.
    /// </summary>
    public bool EnableActivityTagging { get; set; } = true;

    /// <summary>
    /// Gets custom taxonomy-to-HTTP-status mappings evaluated before built-in rules.
    /// When multiple custom rules match a taxonomy path, the most specific (longest <see cref="TaxonomyItem.TaxonomyPath"/>) rule wins.
    /// </summary>
    public IReadOnlyDictionary<TaxonomyItem, int> CustomStatusMappings => _customStatusMappings;

    /// <summary>
    /// Registers a custom HTTP status code mapping for the specified taxonomy item and its descendants.
    /// </summary>
    /// <param name="taxonomy">The taxonomy classification to match.</param>
    /// <param name="statusCode">The HTTP status code (100–599).</param>
    /// <returns>This <see cref="OutcomeHttpOptions"/> instance for fluent chaining.</returns>
    public OutcomeHttpOptions Map(TaxonomyItem taxonomy, int statusCode)
    {
        ArgumentNullException.ThrowIfNull(taxonomy);

        if (statusCode is < 100 or > 599)
        {
            throw new ArgumentOutOfRangeException(nameof(statusCode), statusCode, "HTTP status code must be between 100 and 599.");
        }

        _customStatusMappings[taxonomy] = statusCode;
        return this;
    }

    /// <summary>
    /// Adds an environment name to <see cref="AllowedExceptionDisclosureEnvironments"/>.
    /// </summary>
    /// <param name="environmentName">The host environment name to allow.</param>
    /// <returns>This <see cref="OutcomeHttpOptions"/> instance for fluent chaining.</returns>
    public OutcomeHttpOptions AllowExceptionDisclosureIn(string environmentName)
    {
        if (string.IsNullOrWhiteSpace(environmentName))
        {
            throw new ArgumentException("Environment name must be non-empty.", nameof(environmentName));
        }

        AllowedExceptionDisclosureEnvironments.Add(environmentName);
        return this;
    }
}
