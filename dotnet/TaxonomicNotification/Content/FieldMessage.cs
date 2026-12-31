using System.Text.Json.Serialization;

namespace TaxonomicNotification.Content;

/// <summary>
/// Associates an <see cref="OutcomeMessage"/> with a specific input field or entity-level location.
/// Intentionally excludes submitted user values to prevent sensitive-data echoing.
/// </summary>
public sealed class FieldMessage : IEquatable<FieldMessage>
{
    /// <summary>
    /// Gets the field identifier (e.g., <c>"salary"</c>), or an empty string (<c>""</c>) for entity-level outcomes.
    /// </summary>
    public string FieldId { get; }

    /// <summary>
    /// Gets the classified outcome message attributed to this field or entity.
    /// </summary>
    public OutcomeMessage Message { get; }

    /// <summary>
    /// Gets an optional nested or collection path (e.g., <c>"deductions[0].amount"</c>).
    /// </summary>
    public string? Path { get; }

    /// <summary>
    /// Initializes a new instance of <see cref="FieldMessage"/>.
    /// </summary>
    /// <param name="fieldId">The field identifier, or <c>""</c> for entity-level items. Cannot be <see langword="null"/>.</param>
    /// <param name="message">The classified outcome message.</param>
    /// <param name="path">Optional nested or collection path.</param>
    [JsonConstructor]
    public FieldMessage(string fieldId, OutcomeMessage message, string? path = null)
    {
        ArgumentNullException.ThrowIfNull(fieldId);
        ArgumentNullException.ThrowIfNull(message);

        if (fieldId.Length > 0 && string.IsNullOrWhiteSpace(fieldId))
        {
            throw new ArgumentException("FieldId must be either empty (for entity-level items) or non-whitespace.", nameof(fieldId));
        }

        if (path is not null && string.IsNullOrWhiteSpace(path))
        {
            throw new ArgumentException("Path cannot be empty or whitespace when provided.", nameof(path));
        }

        FieldId = fieldId;
        Message = message;
        Path = path;
    }

    /// <summary>
    /// Creates an entity-level <see cref="FieldMessage"/> with an empty <see cref="FieldId"/>.
    /// </summary>
    /// <param name="message">The classified outcome message.</param>
    /// <param name="path">Optional nested or collection path.</param>
    /// <returns>A new <see cref="FieldMessage"/>.</returns>
    public static FieldMessage ForEntity(OutcomeMessage message, string? path = null) =>
        new(string.Empty, message, path);

    /// <inheritdoc />
    public bool Equals(FieldMessage? other)
    {
        if (other is null)
        {
            return false;
        }

        if (ReferenceEquals(this, other))
        {
            return true;
        }

        return string.Equals(FieldId, other.FieldId, StringComparison.Ordinal)
            && string.Equals(Path, other.Path, StringComparison.Ordinal)
            && Message.Equals(other.Message);
    }

    /// <inheritdoc />
    public override bool Equals(object? obj) => obj is FieldMessage other && Equals(other);

    /// <inheritdoc />
    public override int GetHashCode()
    {
        var hash = new HashCode();
        hash.Add(FieldId, StringComparer.Ordinal);
        hash.Add(Path, StringComparer.Ordinal);
        hash.Add(Message);
        return hash.ToHashCode();
    }

    /// <summary>Determines whether two <see cref="FieldMessage"/> instances are equal.</summary>
    public static bool operator ==(FieldMessage? left, FieldMessage? right) => Equals(left, right);

    /// <summary>Determines whether two <see cref="FieldMessage"/> instances are not equal.</summary>
    public static bool operator !=(FieldMessage? left, FieldMessage? right) => !Equals(left, right);
}
