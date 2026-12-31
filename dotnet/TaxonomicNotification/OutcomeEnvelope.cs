using System.Collections.Concurrent;
using System.Collections.ObjectModel;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Reflection;
using System.Text.Json;
using System.Text.Json.Serialization;
using TaxonomicNotification.Content;

namespace TaxonomicNotification;

/// <summary>
/// Immutable transport-agnostic envelope carrying a classified primary <see cref="OutcomeMessage"/>,
/// optional secondary messages, and an optional strongly typed content payload.
/// </summary>
public sealed class OutcomeEnvelope
{
    /// <summary>
    /// The default canonical identifier for all <see cref="OutcomeEnvelope"/> instances.
    /// </summary>
    public const string DefaultCanonical = "outcome-envelope";

    private static readonly JsonSerializerOptions DefaultWebJsonOptions = new(JsonSerializerDefaults.Web);
    private static readonly IReadOnlyList<OutcomeMessage> EmptyMessages = Array.AsReadOnly(Array.Empty<OutcomeMessage>());
    private static readonly IReadOnlyList<FieldMessage> EmptyFieldMessages = Array.AsReadOnly(Array.Empty<FieldMessage>());
    private static readonly ConcurrentDictionary<Type, string?> ContentCanonicalSuffixCache = new();

    /// <summary>
    /// Gets the envelope canonical type identifier (normally <see cref="DefaultCanonical"/>).
    /// </summary>
    public string Canonical { get; }

    /// <summary>
    /// Gets the primary classified outcome message.
    /// </summary>
    public OutcomeMessage Message { get; }

    /// <summary>
    /// Gets the immutable list of secondary outcome messages (e.g., warnings or deduplicated field outcomes).
    /// </summary>
    public IReadOnlyList<OutcomeMessage> SecondaryMessages { get; }

    /// <summary>
    /// Gets the optional structured content payload. When deserialized via <see cref="System.Text.Json.JsonSerializer"/>,
    /// this may be a <see cref="JsonElement"/>; prefer <see cref="TryGetContent{T}(out T, JsonSerializerOptions?)"/>.
    /// </summary>
    public object? Content { get; }

    /// <summary>
    /// Gets the canonical identifier describing <see cref="Content"/>, or <see langword="null"/> when <see cref="Content"/> is <see langword="null"/>.
    /// </summary>
    public string? ContentCanonical { get; }

    /// <summary>
    /// Gets the field-attributed messages when <see cref="Content"/> is <see cref="FieldMessagesContent"/>;
    /// otherwise returns an empty list.
    /// </summary>
    [JsonIgnore]
    public IReadOnlyList<FieldMessage> FieldMessages =>
        TryGetContent<FieldMessagesContent>(out var fieldMessagesContent)
            ? fieldMessagesContent.Fields
            : EmptyFieldMessages;

    /// <summary>
    /// Initializes a new instance of <see cref="OutcomeEnvelope"/>.
    /// </summary>
    /// <param name="canonical">The envelope canonical identifier.</param>
    /// <param name="message">The primary outcome message.</param>
    /// <param name="secondaryMessages">Optional secondary outcome messages.</param>
    /// <param name="content">Optional structured content payload.</param>
    /// <param name="contentCanonical">Canonical identifier for <paramref name="content"/>; required whenever <paramref name="content"/> is non-null.</param>
    [JsonConstructor]
    public OutcomeEnvelope(
        string canonical,
        OutcomeMessage message,
        IReadOnlyList<OutcomeMessage>? secondaryMessages = null,
        object? content = null,
        string? contentCanonical = null)
    {
        if (string.IsNullOrWhiteSpace(canonical))
        {
            throw new ArgumentException("Envelope canonical must be non-empty.", nameof(canonical));
        }

        ArgumentNullException.ThrowIfNull(message);

        if (content is JsonElement { ValueKind: JsonValueKind.Null })
        {
            content = null;
        }

        if (content is not null && string.IsNullOrWhiteSpace(contentCanonical))
        {
            throw new ArgumentException(
                "ContentCanonical must be provided whenever Content is non-null.",
                nameof(contentCanonical));
        }

        var snapshot = SnapshotMessages(secondaryMessages, nameof(secondaryMessages));
        ValidatePrimaryAndSecondaryTaxonomy(message, snapshot);

        Canonical = canonical;
        Message = message;
        SecondaryMessages = snapshot;
        Content = content;
        ContentCanonical = content is null ? null : contentCanonical;
    }

    /// <summary>
    /// Creates an <see cref="OutcomeEnvelope"/> from a primary message and optional secondary messages.
    /// </summary>
    public static OutcomeEnvelope From(
        OutcomeMessage outcomeMessage,
        IEnumerable<OutcomeMessage>? secondaryMessages = null)
    {
        return new OutcomeEnvelope(
            DefaultCanonical,
            outcomeMessage,
            SnapshotMessages(secondaryMessages, nameof(secondaryMessages)));
    }

    /// <summary>
    /// Creates an <see cref="OutcomeEnvelope"/> with an optional custom content payload and canonical identifier.
    /// </summary>
    /// <param name="outcomeMessage">The primary outcome message.</param>
    /// <param name="content">Optional structured content payload.</param>
    /// <param name="contentCanonical">Canonical identifier for <paramref name="content"/>; required whenever <paramref name="content"/> is non-null.</param>
    /// <param name="secondaryMessages">Optional secondary outcome messages.</param>
    public static OutcomeEnvelope From(
        OutcomeMessage outcomeMessage,
        object? content,
        string? contentCanonical,
        IEnumerable<OutcomeMessage>? secondaryMessages = null)
    {
        return new OutcomeEnvelope(
            DefaultCanonical,
            outcomeMessage,
            SnapshotMessages(secondaryMessages, nameof(secondaryMessages)),
            content,
            contentCanonical);
    }

    /// <summary>
    /// Creates a record-not-found <see cref="OutcomeEnvelope"/> using <see cref="CoreOutcomeMessages.RecordNotFound"/>.
    /// </summary>
    public static OutcomeEnvelope RecordNotFound(
        string recordType,
        object recordId,
        IEnumerable<OutcomeMessage>? secondaryMessages = null)
    {
        return RecordNotFound(CoreOutcomeMessages.RecordNotFound, recordType, recordId, secondaryMessages);
    }

    /// <summary>
    /// Creates a record-not-found <see cref="OutcomeEnvelope"/> with a domain-specific message classified under <see cref="TaxonomicClassification.RecordNotFound"/>.
    /// </summary>
    public static OutcomeEnvelope RecordNotFound(
        OutcomeMessage outcomeMessage,
        string recordType,
        object recordId,
        IEnumerable<OutcomeMessage>? secondaryMessages = null)
    {
        ArgumentNullException.ThrowIfNull(outcomeMessage);
        ArgumentNullException.ThrowIfNull(recordId);

        if (!TaxonomicClassification.RecordNotFound.IsOrDescendantOf(outcomeMessage.TaxonomyPath))
        {
            throw new ArgumentException(
                $"OutcomeMessage taxonomy '{outcomeMessage.TaxonomyPath}' must inherit from '{TaxonomicClassification.RecordNotFound.TaxonomyPath}'.",
                nameof(outcomeMessage));
        }

        var formattedId = Convert.ToString(recordId, CultureInfo.InvariantCulture);
        if (string.IsNullOrWhiteSpace(formattedId))
        {
            throw new ArgumentException("Record identifier must format to a non-empty string.", nameof(recordId));
        }

        var content = new RecordNotFoundContent(recordType, formattedId);
        return new OutcomeEnvelope(
            DefaultCanonical,
            outcomeMessage,
            SnapshotMessages(secondaryMessages, nameof(secondaryMessages)),
            content,
            RecordNotFoundContent.Canonical);
    }

    /// <summary>
    /// Creates an exception <see cref="OutcomeEnvelope"/> using <see cref="CoreOutcomeMessages.Exception"/>.
    /// Exception details are stored in <see cref="ExceptionContent"/> for logging and allow-listed development environments.
    /// </summary>
    public static OutcomeEnvelope Exception(
        Exception exception,
        IEnumerable<OutcomeMessage>? secondaryMessages = null)
    {
        return Exception(CoreOutcomeMessages.Exception, exception, secondaryMessages);
    }

    /// <summary>
    /// Creates an exception <see cref="OutcomeEnvelope"/> with a custom error-classified message.
    /// Exception details are stored in <see cref="ExceptionContent"/> for logging and allow-listed development environments.
    /// </summary>
    public static OutcomeEnvelope Exception(
        OutcomeMessage outcomeMessage,
        Exception exception,
        IEnumerable<OutcomeMessage>? secondaryMessages = null)
    {
        ArgumentNullException.ThrowIfNull(outcomeMessage);
        ArgumentNullException.ThrowIfNull(exception);

        if (!TaxonomicClassification.Error.IsOrDescendantOf(outcomeMessage.TaxonomyPath))
        {
            throw new ArgumentException(
                $"OutcomeMessage taxonomy '{outcomeMessage.TaxonomyPath}' must inherit from '{TaxonomicClassification.Error.TaxonomyPath}'.",
                nameof(outcomeMessage));
        }

        var content = ExceptionContent.FromException(exception);
        return new OutcomeEnvelope(
            DefaultCanonical,
            outcomeMessage,
            SnapshotMessages(secondaryMessages, nameof(secondaryMessages)),
            content,
            ExceptionContent.Canonical);
    }

    /// <summary>
    /// Creates an authentication-required <see cref="OutcomeEnvelope"/> using <see cref="CoreOutcomeMessages.Unauthorized"/>.
    /// </summary>
    public static OutcomeEnvelope Unauthorized(
        IEnumerable<OutcomeMessage>? secondaryMessages = null)
    {
        return Unauthorized(CoreOutcomeMessages.Unauthorized, secondaryMessages);
    }

    /// <summary>
    /// Creates an authentication-required <see cref="OutcomeEnvelope"/> with a custom message classified under <see cref="TaxonomicClassification.Unauthorized"/>.
    /// </summary>
    public static OutcomeEnvelope Unauthorized(
        OutcomeMessage outcomeMessage,
        IEnumerable<OutcomeMessage>? secondaryMessages = null)
    {
        ArgumentNullException.ThrowIfNull(outcomeMessage);

        if (!TaxonomicClassification.Unauthorized.IsOrDescendantOf(outcomeMessage.TaxonomyPath))
        {
            throw new ArgumentException(
                $"OutcomeMessage taxonomy '{outcomeMessage.TaxonomyPath}' must inherit from '{TaxonomicClassification.Unauthorized.TaxonomyPath}'.",
                nameof(outcomeMessage));
        }

        return new OutcomeEnvelope(
            DefaultCanonical,
            outcomeMessage,
            SnapshotMessages(secondaryMessages, nameof(secondaryMessages)));
    }

    /// <summary>
    /// Creates an authorization-denied <see cref="OutcomeEnvelope"/> using <see cref="CoreOutcomeMessages.Forbidden"/>.
    /// </summary>
    public static OutcomeEnvelope Forbidden(
        string? resource = null,
        string? action = null,
        string? requiredPermission = null,
        IEnumerable<OutcomeMessage>? secondaryMessages = null)
    {
        return Forbidden(CoreOutcomeMessages.Forbidden, resource, action, requiredPermission, secondaryMessages);
    }

    /// <summary>
    /// Creates an authorization-denied <see cref="OutcomeEnvelope"/> with a custom message classified under <see cref="TaxonomicClassification.Forbidden"/>.
    /// </summary>
    public static OutcomeEnvelope Forbidden(
        OutcomeMessage outcomeMessage,
        string? resource = null,
        string? action = null,
        string? requiredPermission = null,
        IEnumerable<OutcomeMessage>? secondaryMessages = null)
    {
        ArgumentNullException.ThrowIfNull(outcomeMessage);

        if (!TaxonomicClassification.Forbidden.IsOrDescendantOf(outcomeMessage.TaxonomyPath))
        {
            throw new ArgumentException(
                $"OutcomeMessage taxonomy '{outcomeMessage.TaxonomyPath}' must inherit from '{TaxonomicClassification.Forbidden.TaxonomyPath}'.",
                nameof(outcomeMessage));
        }

        var hasMetadata = !string.IsNullOrWhiteSpace(resource)
            || !string.IsNullOrWhiteSpace(action)
            || !string.IsNullOrWhiteSpace(requiredPermission);

        var content = hasMetadata ? new ForbiddenContent(resource, action, requiredPermission) : null;
        var contentCanonical = hasMetadata ? ForbiddenContent.Canonical : null;

        return new OutcomeEnvelope(
            DefaultCanonical,
            outcomeMessage,
            SnapshotMessages(secondaryMessages, nameof(secondaryMessages)),
            content,
            contentCanonical);
    }

    /// <summary>
    /// Creates a field-attributed validation <see cref="OutcomeEnvelope"/> using <see cref="CoreOutcomeMessages.ValidationError"/> as the primary message.
    /// Distinct field messages are automatically deduplicated into <see cref="SecondaryMessages"/>.
    /// </summary>
    public static OutcomeEnvelope WithFieldMessages(
        IEnumerable<FieldMessage> fields,
        IEnumerable<OutcomeMessage>? secondaryMessages = null)
    {
        return WithFieldMessages(CoreOutcomeMessages.ValidationError, fields, secondaryMessages);
    }

    /// <summary>
    /// Creates a field-attributed <see cref="OutcomeEnvelope"/> with an explicit primary message.
    /// Distinct field messages (excluding duplicates of <paramref name="outcomeMessage"/>) are automatically deduplicated into <see cref="SecondaryMessages"/>.
    /// Any error-descendant field or secondary message requires an error-descendant primary message.
    /// </summary>
    public static OutcomeEnvelope WithFieldMessages(
        OutcomeMessage outcomeMessage,
        IEnumerable<FieldMessage> fields,
        IEnumerable<OutcomeMessage>? secondaryMessages = null)
    {
        ArgumentNullException.ThrowIfNull(outcomeMessage);
        ArgumentNullException.ThrowIfNull(fields);

        var fieldList = fields as IReadOnlyList<FieldMessage> ?? fields.ToArray();
        var content = new FieldMessagesContent(fieldList);

        var mergedSecondary = new List<OutcomeMessage>();
        var seenCanonicals = new HashSet<string>(StringComparer.Ordinal)
        {
            outcomeMessage.Canonical,
        };

        if (secondaryMessages is not null)
        {
            foreach (var secondary in secondaryMessages)
            {
                if (secondary is null)
                {
                    throw new ArgumentException("Secondary messages cannot contain null entries.", nameof(secondaryMessages));
                }

                if (seenCanonicals.Add(secondary.Canonical))
                {
                    mergedSecondary.Add(secondary);
                }
            }
        }

        foreach (var field in content.Fields)
        {
            if (TaxonomicClassification.Error.IsOrDescendantOf(field.Message.TaxonomyPath)
                && !TaxonomicClassification.Error.IsOrDescendantOf(outcomeMessage.TaxonomyPath))
            {
                throw new ArgumentException(
                    $"Field message '{field.Message.Canonical}' has error taxonomy '{field.Message.TaxonomyPath}', which requires an error-descendant primary message instead of '{outcomeMessage.TaxonomyPath}'.",
                    nameof(fields));
            }

            if (seenCanonicals.Add(field.Message.Canonical))
            {
                mergedSecondary.Add(field.Message);
            }
        }

        return new OutcomeEnvelope(
            DefaultCanonical,
            outcomeMessage,
            mergedSecondary.AsReadOnly(),
            content,
            FieldMessagesContent.Canonical);
    }

    /// <summary>
    /// Attempts to extract <see cref="Content"/> as <typeparamref name="T"/>, supporting both
    /// in-process strongly typed instances and deserialized <see cref="JsonElement"/> payloads.
    /// </summary>
    /// <typeparam name="T">The expected content type.</typeparam>
    /// <param name="content">The extracted content instance if successful.</param>
    /// <param name="jsonOptions">Optional serializer options used when deserializing from <see cref="JsonElement"/>; defaults to <see cref="JsonSerializerDefaults.Web"/>.</param>
    /// <returns><see langword="true"/> if content was present and matched <typeparamref name="T"/>; otherwise, <see langword="false"/>.</returns>
    public bool TryGetContent<T>(
        [NotNullWhen(true)] out T? content,
        JsonSerializerOptions? jsonOptions = null)
    {
        return TryGetContentCore(expectedContentCanonical: null, out content, jsonOptions);
    }

    /// <summary>
    /// Attempts to extract <see cref="Content"/> as <typeparamref name="T"/> only if <see cref="ContentCanonical"/>
    /// matches <paramref name="expectedContentCanonical"/>.
    /// </summary>
    /// <typeparam name="T">The expected content type.</typeparam>
    /// <param name="expectedContentCanonical">The expected <see cref="ContentCanonical"/> value.</param>
    /// <param name="content">The extracted content instance if successful.</param>
    /// <param name="jsonOptions">Optional serializer options used when deserializing from <see cref="JsonElement"/>; defaults to <see cref="JsonSerializerDefaults.Web"/>.</param>
    /// <returns><see langword="true"/> if canonical matched and content was extracted; otherwise, <see langword="false"/>.</returns>
    public bool TryGetContent<T>(
        string expectedContentCanonical,
        [NotNullWhen(true)] out T? content,
        JsonSerializerOptions? jsonOptions = null)
    {
        if (string.IsNullOrWhiteSpace(expectedContentCanonical))
        {
            throw new ArgumentException("Expected content canonical must be non-empty.", nameof(expectedContentCanonical));
        }

        return TryGetContentCore(expectedContentCanonical, out content, jsonOptions);
    }

    /// <summary>
    /// Searches <see cref="Message"/>, <see cref="SecondaryMessages"/>, and <see cref="FieldMessages"/>
    /// for the first message matching the specified canonical identifier.
    /// </summary>
    /// <param name="canonical">The canonical identifier to locate.</param>
    /// <returns>The first matching <see cref="OutcomeMessage"/>, or <see langword="null"/> if not found.</returns>
    public OutcomeMessage? FindMessage(string? canonical)
    {
        if (string.IsNullOrWhiteSpace(canonical))
        {
            return null;
        }

        if (string.Equals(Message.Canonical, canonical, StringComparison.Ordinal))
        {
            return Message;
        }

        foreach (var secondary in SecondaryMessages)
        {
            if (string.Equals(secondary.Canonical, canonical, StringComparison.Ordinal))
            {
                return secondary;
            }
        }

        foreach (var field in FieldMessages)
        {
            if (string.Equals(field.Message.Canonical, canonical, StringComparison.Ordinal))
            {
                return field.Message;
            }
        }

        return null;
    }

    /// <summary>
    /// Searches <see cref="Message"/>, <see cref="SecondaryMessages"/>, and <see cref="FieldMessages"/>
    /// for the first message matching or descending from the specified <paramref name="taxonomy"/>.
    /// </summary>
    /// <param name="taxonomy">The taxonomy classification to match.</param>
    /// <returns>The first matching <see cref="OutcomeMessage"/>, or <see langword="null"/> if not found.</returns>
    public OutcomeMessage? FindMessage(TaxonomyItem? taxonomy)
    {
        if (taxonomy is null)
        {
            return null;
        }

        if (taxonomy.IsOrDescendantOf(Message.TaxonomyPath))
        {
            return Message;
        }

        foreach (var secondary in SecondaryMessages)
        {
            if (taxonomy.IsOrDescendantOf(secondary.TaxonomyPath))
            {
                return secondary;
            }
        }

        foreach (var field in FieldMessages)
        {
            if (taxonomy.IsOrDescendantOf(field.Message.TaxonomyPath))
            {
                return field.Message;
            }
        }

        return null;
    }

    /// <summary>
    /// Returns a new <see cref="OutcomeEnvelope"/> with <see cref="Content"/> and <see cref="ContentCanonical"/> removed,
    /// leaving the current instance unmodified.
    /// </summary>
    public OutcomeEnvelope WithoutContent()
    {
        if (Content is null && ContentCanonical is null)
        {
            return this;
        }

        return new OutcomeEnvelope(Canonical, Message, SecondaryMessages, content: null, contentCanonical: null);
    }

    private bool TryGetContentCore<T>(
        string? expectedContentCanonical,
        [NotNullWhen(true)] out T? content,
        JsonSerializerOptions? jsonOptions)
    {
        content = default;

        if (Content is null)
        {
            return false;
        }

        if (expectedContentCanonical is not null
            && !string.Equals(ContentCanonical, expectedContentCanonical, StringComparison.Ordinal))
        {
            return false;
        }

        if (expectedContentCanonical is null && !MatchesKnownOutcomeContentCanonical(typeof(T), ContentCanonical))
        {
            return false;
        }

        if (Content is T typed)
        {
            content = typed;
            return true;
        }

        if (Content is JsonElement jsonElement)
        {
            if (jsonElement.ValueKind is JsonValueKind.Null or JsonValueKind.Undefined)
            {
                return false;
            }

            try
            {
                var deserialized = jsonElement.Deserialize<T>(jsonOptions ?? DefaultWebJsonOptions);
                if (deserialized is not null)
                {
                    content = deserialized;
                    return true;
                }
            }
            catch (JsonException)
            {
                return false;
            }
            catch (NotSupportedException)
            {
                return false;
            }
            catch (ArgumentException)
            {
                return false;
            }
        }

        return false;
    }

    private static bool MatchesKnownOutcomeContentCanonical(Type targetType, string? actualCanonical)
    {
        var suffix = ContentCanonicalSuffixCache.GetOrAdd(targetType, static type =>
        {
            if (!typeof(IOutcomeContent).IsAssignableFrom(type))
            {
                return null;
            }

            var prop = type.GetProperty(
                nameof(IOutcomeContent.CanonicalSuffix),
                BindingFlags.Public | BindingFlags.Static);

            return prop?.GetValue(null) as string;
        });

        if (suffix is null)
        {
            return true;
        }

        if (string.IsNullOrEmpty(actualCanonical))
        {
            return false;
        }

        return string.Equals(actualCanonical, suffix, StringComparison.Ordinal)
            || actualCanonical.EndsWith("/" + suffix, StringComparison.Ordinal);
    }

    private static IReadOnlyList<OutcomeMessage> SnapshotMessages(
        IEnumerable<OutcomeMessage>? messages,
        string paramName)
    {
        if (messages is null)
        {
            return EmptyMessages;
        }

        var list = new List<OutcomeMessage>();
        foreach (var item in messages)
        {
            if (item is null)
            {
                throw new ArgumentException("Secondary messages cannot contain null entries.", paramName);
            }

            list.Add(item);
        }

        return list.Count == 0 ? EmptyMessages : new ReadOnlyCollection<OutcomeMessage>(list);
    }

    private static void ValidatePrimaryAndSecondaryTaxonomy(
        OutcomeMessage primary,
        IReadOnlyList<OutcomeMessage> secondaryMessages)
    {
        if (TaxonomicClassification.Error.IsOrDescendantOf(primary.TaxonomyPath))
        {
            return;
        }

        foreach (var secondary in secondaryMessages)
        {
            if (TaxonomicClassification.Error.IsOrDescendantOf(secondary.TaxonomyPath))
            {
                throw new ArgumentException(
                    $"Secondary message '{secondary.Canonical}' has error taxonomy '{secondary.TaxonomyPath}', which requires an error-descendant primary message instead of '{primary.TaxonomyPath}'.",
                    nameof(secondaryMessages));
            }
        }
    }
}
