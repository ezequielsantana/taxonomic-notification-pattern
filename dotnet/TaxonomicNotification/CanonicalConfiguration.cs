namespace TaxonomicNotification;

/// <summary>
/// Process-wide configuration for canonical identifier construction.
/// Set <see cref="OrganizationPrefix"/> at application startup before evaluating static outcome messages.
/// </summary>
public static class CanonicalConfiguration
{
    private static string _organizationPrefix = "com.company";

    /// <summary>
    /// The organization prefix prepended to all canonical identifiers.
    /// Defaults to <c>"com.company"</c>. Set at application startup for the process-wide default.
    /// Individual calls to <see cref="OutcomeMessage.From(TaxonomyItem, string, string, string, bool, string?)"/>
    /// can override this with an <c>organizationPrefix</c> argument.
    /// </summary>
    /// <exception cref="ArgumentException">Thrown when the value is null, empty, whitespace, or contains invalid path delimiters.</exception>
    public static string OrganizationPrefix
    {
        get => _organizationPrefix;
        set
        {
            ValidateOrganizationPrefix(value, nameof(value));
            _organizationPrefix = value;
        }
    }

    internal static void ValidateOrganizationPrefix(string value, string paramName)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            throw new ArgumentException("Organization prefix must be non-empty.", paramName);
        }

        if (value.StartsWith('/') || value.EndsWith('/') || value.Contains("//", StringComparison.Ordinal))
        {
            throw new ArgumentException("Organization prefix must not contain leading, trailing, or consecutive slashes.", paramName);
        }

        foreach (var ch in value)
        {
            if (char.IsWhiteSpace(ch))
            {
                throw new ArgumentException("Organization prefix must not contain whitespace.", paramName);
            }
        }
    }
}
