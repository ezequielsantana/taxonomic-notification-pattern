using System.Text.Json.Serialization;

namespace TaxonomicNotification.Content;

/// <summary>
/// Structured content describing a missing record for <see cref="TaxonomicClassification.RecordNotFound"/> outcomes.
/// </summary>
public sealed class RecordNotFoundContent : IOutcomeContent
{
    /// <inheritdoc />
    public static string CanonicalSuffix => "outcome-envelope/content/record-not-found";

    /// <inheritdoc />
    public static string Canonical => $"{CanonicalConfiguration.OrganizationPrefix}/{CanonicalSuffix}";

    /// <summary>
    /// Gets the logical type of the missing record (e.g., <c>"employee"</c>).
    /// </summary>
    public string RecordType { get; }

    /// <summary>
    /// Gets the string representation of the missing record's identifier.
    /// </summary>
    public string RecordId { get; }

    /// <summary>
    /// Initializes a new instance of <see cref="RecordNotFoundContent"/>.
    /// </summary>
    /// <param name="recordType">The logical type of the missing record.</param>
    /// <param name="recordId">The identifier of the missing record.</param>
    [JsonConstructor]
    public RecordNotFoundContent(string recordType, string recordId)
    {
        if (string.IsNullOrWhiteSpace(recordType))
        {
            throw new ArgumentException("Record type must be non-empty.", nameof(recordType));
        }

        if (string.IsNullOrWhiteSpace(recordId))
        {
            throw new ArgumentException("Record identifier must be non-empty.", nameof(recordId));
        }

        RecordType = recordType;
        RecordId = recordId;
    }
}
