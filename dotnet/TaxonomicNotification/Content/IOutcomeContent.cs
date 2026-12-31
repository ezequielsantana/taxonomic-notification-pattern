namespace TaxonomicNotification.Content;

/// <summary>
/// Contract for strongly typed <see cref="OutcomeEnvelope"/> content payloads with a canonical type identity.
/// </summary>
public interface IOutcomeContent
{
    /// <summary>
    /// Gets the organization-independent canonical suffix for this content type
    /// (e.g., <c>outcome-envelope/content/record-not-found</c>).
    /// </summary>
    static abstract string CanonicalSuffix { get; }

    /// <summary>
    /// Gets the full canonical identifier using <see cref="CanonicalConfiguration.OrganizationPrefix"/>.
    /// </summary>
    static abstract string Canonical { get; }
}
