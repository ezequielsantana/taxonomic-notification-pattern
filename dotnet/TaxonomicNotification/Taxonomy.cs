using System.Text.Json.Serialization;
using System.Text.RegularExpressions;

namespace TaxonomicNotification;

/// <summary>
/// Represents an immutable node in the outcome classification taxonomy hierarchy.
/// </summary>
public sealed partial class TaxonomyItem : IEquatable<TaxonomyItem>
{
    /// <summary>
    /// Gets the parent taxonomy path, or <see langword="null"/> for root classifications.
    /// </summary>
    public string? SuperClass { get; }

    /// <summary>
    /// Gets this classification's leaf segment name (e.g., <c>"record-not-found"</c>).
    /// </summary>
    public string Class { get; }

    /// <summary>
    /// Gets the full slash-delimited taxonomy path (e.g., <c>"error/record-not-found"</c>).
    /// </summary>
    [JsonIgnore]
    public string TaxonomyPath { get; }

    /// <summary>
    /// Initializes a root <see cref="TaxonomyItem"/> with no parent classification.
    /// </summary>
    /// <param name="class">The kebab-case classification segment.</param>
    public TaxonomyItem(string @class)
        : this(superClass: null, @class)
    {
    }

    /// <summary>
    /// Initializes a child <see cref="TaxonomyItem"/> under an existing parent node.
    /// </summary>
    /// <param name="class">The kebab-case classification segment.</param>
    /// <param name="parent">The parent taxonomy item.</param>
    public TaxonomyItem(string @class, TaxonomyItem parent)
        : this(
            (parent ?? throw new ArgumentNullException(nameof(parent))).TaxonomyPath,
            @class)
    {
    }

    /// <summary>
    /// Initializes a <see cref="TaxonomyItem"/> with an optional parent taxonomy path and class segment.
    /// </summary>
    /// <param name="superClass">The slash-delimited parent taxonomy path, or <see langword="null"/> for a root item.</param>
    /// <param name="class">The kebab-case classification segment.</param>
    [JsonConstructor]
    public TaxonomyItem(string? superClass, string @class)
    {
        ValidateSegment(@class, nameof(@class));

        if (string.IsNullOrEmpty(superClass))
        {
            SuperClass = null;
            Class = @class;
            TaxonomyPath = @class;
        }
        else
        {
            ValidateTaxonomyPath(superClass, nameof(superClass));
            SuperClass = superClass;
            Class = @class;
            TaxonomyPath = $"{superClass}/{@class}";
        }
    }

    /// <summary>
    /// Returns <see langword="true"/> if the given taxonomy path matches this item exactly
    /// or is a descendant in the hierarchy (delimited by <c>'/'</c>).
    /// </summary>
    /// <param name="taxonomyPath">The taxonomy path to test.</param>
    /// <returns><see langword="true"/> if <paramref name="taxonomyPath"/> equals or descends from <see cref="TaxonomyPath"/>; otherwise, <see langword="false"/>.</returns>
    public bool IsOrDescendantOf(string? taxonomyPath)
    {
        if (string.IsNullOrEmpty(taxonomyPath))
        {
            return false;
        }

        return string.Equals(taxonomyPath, TaxonomyPath, StringComparison.Ordinal)
            || taxonomyPath.StartsWith(TaxonomyPath + "/", StringComparison.Ordinal);
    }

    /// <summary>
    /// Returns <see langword="true"/> if the given taxonomy item matches this item exactly
    /// or is a descendant in the hierarchy (delimited by <c>'/'</c>).
    /// </summary>
    /// <param name="item">The taxonomy item to test.</param>
    /// <returns><see langword="true"/> if <paramref name="item"/> equals or descends from this item; otherwise, <see langword="false"/>.</returns>
    public bool IsOrDescendantOf(TaxonomyItem? item)
    {
        return item is not null && IsOrDescendantOf(item.TaxonomyPath);
    }

    /// <inheritdoc />
    public bool Equals(TaxonomyItem? other)
    {
        if (other is null)
        {
            return false;
        }

        return ReferenceEquals(this, other)
            || string.Equals(TaxonomyPath, other.TaxonomyPath, StringComparison.Ordinal);
    }

    /// <inheritdoc />
    public override bool Equals(object? obj) => obj is TaxonomyItem other && Equals(other);

    /// <inheritdoc />
    public override int GetHashCode() => StringComparer.Ordinal.GetHashCode(TaxonomyPath);

    /// <inheritdoc />
    public override string ToString() => TaxonomyPath;

    /// <summary>
    /// Determines whether two <see cref="TaxonomyItem"/> instances represent the same taxonomy path.
    /// </summary>
    public static bool operator ==(TaxonomyItem? left, TaxonomyItem? right) => Equals(left, right);

    /// <summary>
    /// Determines whether two <see cref="TaxonomyItem"/> instances represent different taxonomy paths.
    /// </summary>
    public static bool operator !=(TaxonomyItem? left, TaxonomyItem? right) => !Equals(left, right);

    internal static void ValidateTaxonomyPath(string path, string paramName)
    {
        if (string.IsNullOrWhiteSpace(path))
        {
            throw new ArgumentException("Taxonomy path must be non-empty.", paramName);
        }

        if (path.StartsWith('/') || path.EndsWith('/') || path.Contains("//", StringComparison.Ordinal))
        {
            throw new ArgumentException($"Taxonomy path '{path}' must not contain leading, trailing, or empty segments.", paramName);
        }

        foreach (var segment in path.Split('/'))
        {
            ValidateSegment(segment, paramName);
        }
    }

    internal static void ValidateSegment(string segment, string paramName)
    {
        if (string.IsNullOrWhiteSpace(segment) || !SegmentRegex().IsMatch(segment))
        {
            throw new ArgumentException(
                $"Taxonomy segment '{segment}' must be lowercase alphanumeric kebab-case (e.g., 'record-not-found').",
                paramName);
        }
    }

    [GeneratedRegex("^[a-z0-9]+(?:-[a-z0-9]+)*$")]
    private static partial Regex SegmentRegex();
}

/// <summary>
/// Built-in foundation taxonomy classifications.
/// </summary>
public static class TaxonomicClassification
{
    /// <summary>Root classification for successful outcomes (<c>success</c>).</summary>
    public static readonly TaxonomyItem Success = new("success");

    /// <summary>Root classification for warning outcomes (<c>warning</c>).</summary>
    public static readonly TaxonomyItem Warning = new("warning");

    /// <summary>Root classification for error outcomes (<c>error</c>).</summary>
    public static readonly TaxonomyItem Error = new("error");

    /// <summary>Validation error classification (<c>error/validation</c>).</summary>
    public static readonly TaxonomyItem ValidationError = new("validation", Error);

    /// <summary>Record-not-found error classification (<c>error/record-not-found</c>).</summary>
    public static readonly TaxonomyItem RecordNotFound = new("record-not-found", Error);

    /// <summary>Timeout error classification (<c>error/timeout</c>).</summary>
    public static readonly TaxonomyItem TimeoutError = new("timeout", Error);

    /// <summary>Concurrency conflict classification (<c>error/concurrency</c>).</summary>
    public static readonly TaxonomyItem ConcurrencyError = new("concurrency", Error);

    /// <summary>Outdated data version concurrency classification (<c>error/concurrency/update-attempt-with-outdated-data-version</c>).</summary>
    public static readonly TaxonomyItem UpdateAttemptWithOutdatedDataVersionError =
        new("update-attempt-with-outdated-data-version", ConcurrencyError);

    /// <summary>Authentication required classification (<c>error/unauthorized</c>).</summary>
    public static readonly TaxonomyItem Unauthorized = new("unauthorized", Error);

    /// <summary>Authorization denied classification (<c>error/forbidden</c>).</summary>
    public static readonly TaxonomyItem Forbidden = new("forbidden", Error);

    /// <summary>Unexpected internal error classification (<c>error/unexpected</c>).</summary>
    public static readonly TaxonomyItem UnexpectedError = new("unexpected", Error);
}
