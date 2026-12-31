using System.Collections.ObjectModel;
using System.Text.Json.Serialization;

namespace TaxonomicNotification.Content;

/// <summary>
/// Structured content containing field-attributed outcome messages (validation errors, warnings, or notices).
/// </summary>
public sealed class FieldMessagesContent : IOutcomeContent
{
    /// <inheritdoc />
    public static string CanonicalSuffix => "outcome-envelope/content/field-messages";

    /// <inheritdoc />
    public static string Canonical => $"{CanonicalConfiguration.OrganizationPrefix}/{CanonicalSuffix}";

    /// <summary>
    /// Gets the immutable list of field-attributed outcome messages.
    /// </summary>
    public IReadOnlyList<FieldMessage> Fields { get; }

    /// <summary>
    /// Initializes a new instance of <see cref="FieldMessagesContent"/>.
    /// </summary>
    /// <param name="fields">The field-attributed messages.</param>
    [JsonConstructor]
    public FieldMessagesContent(IReadOnlyList<FieldMessage> fields)
    {
        ArgumentNullException.ThrowIfNull(fields);

        if (fields.Count == 0)
        {
            throw new ArgumentException("At least one field message must be provided.", nameof(fields));
        }

        var snapshot = new FieldMessage[fields.Count];
        for (var i = 0; i < fields.Count; i++)
        {
            snapshot[i] = fields[i]
                ?? throw new ArgumentException("Field messages cannot contain null entries.", nameof(fields));
        }

        Fields = new ReadOnlyCollection<FieldMessage>(snapshot);
    }
}
