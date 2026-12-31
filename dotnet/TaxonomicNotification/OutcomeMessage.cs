using System.Text.Json.Serialization;
using System.Text.RegularExpressions;

namespace TaxonomicNotification;

/// <summary>
/// Represents an immutable classified notification message with a stable canonical identifier.
/// </summary>
public sealed partial class OutcomeMessage : IEquatable<OutcomeMessage>
{
    /// <summary>
    /// Gets the globally unique canonical identifier for this outcome message
    /// (e.g., <c>com.company/error/record-not-found/payroll/employee-not-found</c>).
    /// </summary>
    public string Canonical { get; }

    /// <summary>
    /// Gets the default English text describing the outcome.
    /// </summary>
    public string Text { get; }

    /// <summary>
    /// Gets the slash-delimited taxonomy classification path (e.g., <c>error/record-not-found</c>).
    /// </summary>
    public string TaxonomyPath { get; }

    /// <summary>
    /// Gets the bounded context that owns this message (e.g., <c>payroll</c> or <c>core</c>),
    /// or <see langword="null"/> when constructed from a raw canonical without a bounded context.
    /// </summary>
    public string? BoundedContext { get; }

    /// <summary>
    /// Initializes a new instance of <see cref="OutcomeMessage"/>.
    /// </summary>
    /// <param name="canonical">The globally unique canonical identifier.</param>
    /// <param name="text">The default English message text.</param>
    /// <param name="taxonomyPath">The slash-delimited taxonomy path.</param>
    /// <param name="boundedContext">The optional bounded context metadata.</param>
    [JsonConstructor]
    public OutcomeMessage(string canonical, string text, string taxonomyPath, string? boundedContext = null)
    {
        if (string.IsNullOrWhiteSpace(canonical))
        {
            throw new ArgumentException("Canonical identifier must be non-empty.", nameof(canonical));
        }

        if (string.IsNullOrWhiteSpace(text))
        {
            throw new ArgumentException("Message text must be non-empty.", nameof(text));
        }

        TaxonomyItem.ValidateTaxonomyPath(taxonomyPath, nameof(taxonomyPath));

        if (boundedContext is not null && string.IsNullOrWhiteSpace(boundedContext))
        {
            throw new ArgumentException("Bounded context cannot be empty or whitespace when provided.", nameof(boundedContext));
        }

        Canonical = canonical;
        Text = text;
        TaxonomyPath = taxonomyPath;
        BoundedContext = boundedContext;
    }

    /// <summary>
    /// Creates an <see cref="OutcomeMessage"/> with an explicit raw canonical identifier.
    /// </summary>
    /// <param name="taxonomy">The taxonomy classification for the message.</param>
    /// <param name="canonical">The full canonical identifier.</param>
    /// <param name="englishText">The default English message text.</param>
    /// <returns>A new immutable <see cref="OutcomeMessage"/>.</returns>
    public static OutcomeMessage From(
        TaxonomyItem taxonomy,
        string canonical,
        string englishText)
    {
        ArgumentNullException.ThrowIfNull(taxonomy);
        return new OutcomeMessage(canonical, englishText, taxonomy.TaxonomyPath, boundedContext: null);
    }

    /// <summary>
    /// Creates an <see cref="OutcomeMessage"/> using taxonomy-first canonical ordering:
    /// <c>{organizationPrefix}/{taxonomyPath}/{boundedContext}/{canonicalSuffix}</c>.
    /// </summary>
    /// <param name="taxonomy">The taxonomy classification for the message.</param>
    /// <param name="englishText">The default English message text.</param>
    /// <param name="boundedContext">The bounded-context segment in kebab-case (e.g., <c>"payroll"</c>).</param>
    /// <param name="canonicalSuffix">The message-specific suffix (optionally converted from PascalCase to kebab-case).</param>
    /// <param name="convertCanonicalSuffixToKebabCase">Whether to convert <paramref name="canonicalSuffix"/> from PascalCase to kebab-case.</param>
    /// <param name="organizationPrefix">Optional per-call override for the organization prefix; defaults to <see cref="CanonicalConfiguration.OrganizationPrefix"/>.</param>
    /// <returns>A new immutable <see cref="OutcomeMessage"/>.</returns>
    public static OutcomeMessage From(
        TaxonomyItem taxonomy,
        string englishText,
        string boundedContext,
        string canonicalSuffix,
        bool convertCanonicalSuffixToKebabCase = true,
        string? organizationPrefix = null)
    {
        ArgumentNullException.ThrowIfNull(taxonomy);

        TaxonomyItem.ValidateTaxonomyPath(boundedContext, nameof(boundedContext));

        if (string.IsNullOrWhiteSpace(canonicalSuffix))
        {
            throw new ArgumentException("Canonical suffix must be provided.", nameof(canonicalSuffix));
        }

        var suffix = convertCanonicalSuffixToKebabCase
            ? PascalToKebabCase(canonicalSuffix)
            : canonicalSuffix;

        TaxonomyItem.ValidateTaxonomyPath(suffix, nameof(canonicalSuffix));

        var orgPrefix = organizationPrefix ?? CanonicalConfiguration.OrganizationPrefix;
        CanonicalConfiguration.ValidateOrganizationPrefix(orgPrefix, nameof(organizationPrefix));

        var canonical = $"{orgPrefix}/{taxonomy.TaxonomyPath}/{boundedContext}/{suffix}";

        return new OutcomeMessage(canonical, englishText, taxonomy.TaxonomyPath, boundedContext);
    }

    /// <summary>
    /// Creates an <see cref="OutcomeMessage"/> classified under <see cref="TaxonomicClassification.Error"/>.
    /// </summary>
    public static OutcomeMessage Error(
        string englishText,
        string boundedContext,
        string canonicalSuffix,
        bool convertCanonicalSuffixToKebabCase = true,
        string? organizationPrefix = null)
    {
        return From(
            TaxonomicClassification.Error,
            englishText,
            boundedContext,
            canonicalSuffix,
            convertCanonicalSuffixToKebabCase,
            organizationPrefix);
    }

    /// <summary>
    /// Creates an <see cref="OutcomeMessage"/> classified under <see cref="TaxonomicClassification.Warning"/>.
    /// </summary>
    public static OutcomeMessage Warning(
        string englishText,
        string boundedContext,
        string canonicalSuffix,
        bool convertCanonicalSuffixToKebabCase = true,
        string? organizationPrefix = null)
    {
        return From(
            TaxonomicClassification.Warning,
            englishText,
            boundedContext,
            canonicalSuffix,
            convertCanonicalSuffixToKebabCase,
            organizationPrefix);
    }

    /// <summary>
    /// Creates an <see cref="OutcomeMessage"/> classified under <see cref="TaxonomicClassification.Success"/>.
    /// </summary>
    public static OutcomeMessage Success(
        string englishText,
        string boundedContext,
        string canonicalSuffix,
        bool convertCanonicalSuffixToKebabCase = true,
        string? organizationPrefix = null)
    {
        return From(
            TaxonomicClassification.Success,
            englishText,
            boundedContext,
            canonicalSuffix,
            convertCanonicalSuffixToKebabCase,
            organizationPrefix);
    }

    /// <inheritdoc />
    public bool Equals(OutcomeMessage? other)
    {
        if (other is null)
        {
            return false;
        }

        if (ReferenceEquals(this, other))
        {
            return true;
        }

        return string.Equals(Canonical, other.Canonical, StringComparison.Ordinal)
            && string.Equals(Text, other.Text, StringComparison.Ordinal)
            && string.Equals(TaxonomyPath, other.TaxonomyPath, StringComparison.Ordinal)
            && string.Equals(BoundedContext, other.BoundedContext, StringComparison.Ordinal);
    }

    /// <inheritdoc />
    public override bool Equals(object? obj) => obj is OutcomeMessage other && Equals(other);

    /// <inheritdoc />
    public override int GetHashCode()
    {
        var hash = new HashCode();
        hash.Add(Canonical, StringComparer.Ordinal);
        hash.Add(Text, StringComparer.Ordinal);
        hash.Add(TaxonomyPath, StringComparer.Ordinal);
        hash.Add(BoundedContext, StringComparer.Ordinal);
        return hash.ToHashCode();
    }

    /// <inheritdoc />
    public override string ToString() => $"{Canonical} ({TaxonomyPath}): {Text}";

    /// <summary>
    /// Determines whether two <see cref="OutcomeMessage"/> instances are equal.
    /// </summary>
    public static bool operator ==(OutcomeMessage? left, OutcomeMessage? right) => Equals(left, right);

    /// <summary>
    /// Determines whether two <see cref="OutcomeMessage"/> instances are not equal.
    /// </summary>
    public static bool operator !=(OutcomeMessage? left, OutcomeMessage? right) => !Equals(left, right);

    private static string PascalToKebabCase(string value)
    {
        if (string.IsNullOrEmpty(value))
        {
            return value;
        }

        return PascalToKebabCaseRegex().Replace(value, "-$1").ToLowerInvariant();
    }

    [GeneratedRegex("(?<!^)([A-Z][a-z]|(?<=[a-z])[A-Z0-9])")]
    private static partial Regex PascalToKebabCaseRegex();
}
