namespace TaxonomicNotification;

/// <summary>
/// Process-wide configuration for canonical identity construction.
/// Set once at application startup (e.g., in Program.cs) before any
/// outcome messages are created.
/// </summary>
public static class CanonicalConfiguration
{
    private static string _organizationPrefix = "com.company";

    /// <summary>
    /// The organization segment prepended to every canonical
    /// (e.g., "com.contoso"). Defaults to "com.company".
    /// Set once at the composition root.
    /// </summary>
    public static string OrganizationPrefix
    {
        get => _organizationPrefix;
        set
        {
            if (string.IsNullOrWhiteSpace(value))
                throw new ArgumentException(
                    "Organization prefix must be non-empty.", nameof(value));
            _organizationPrefix = value;
        }
    }
}
