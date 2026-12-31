using System.Text.Json.Serialization;

namespace TaxonomicNotification.Content;

/// <summary>
/// Structured content describing an authorization denial for <see cref="TaxonomicClassification.Forbidden"/> outcomes.
/// </summary>
public sealed class ForbiddenContent : IOutcomeContent
{
    /// <inheritdoc />
    public static string CanonicalSuffix => "outcome-envelope/content/forbidden";

    /// <inheritdoc />
    public static string Canonical => $"{CanonicalConfiguration.OrganizationPrefix}/{CanonicalSuffix}";

    /// <summary>
    /// Gets the optional target resource name (e.g., <c>"payslip"</c>).
    /// </summary>
    public string? Resource { get; }

    /// <summary>
    /// Gets the optional attempted action (e.g., <c>"approve"</c>).
    /// </summary>
    public string? Action { get; }

    /// <summary>
    /// Gets the optional permission or policy required to perform the operation (e.g., <c>"payroll:approve"</c>).
    /// </summary>
    public string? RequiredPermission { get; }

    /// <summary>
    /// Initializes a new instance of <see cref="ForbiddenContent"/>.
    /// </summary>
    /// <param name="resource">Optional target resource.</param>
    /// <param name="action">Optional attempted action.</param>
    /// <param name="requiredPermission">Optional required permission.</param>
    [JsonConstructor]
    public ForbiddenContent(string? resource = null, string? action = null, string? requiredPermission = null)
    {
        Resource = string.IsNullOrWhiteSpace(resource) ? null : resource;
        Action = string.IsNullOrWhiteSpace(action) ? null : action;
        RequiredPermission = string.IsNullOrWhiteSpace(requiredPermission) ? null : requiredPermission;
    }
}
