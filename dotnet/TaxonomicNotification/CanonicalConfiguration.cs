namespace TaxonomicNotification;

/// <summary>
/// Process-wide configuration for canonical identity construction.
/// Set once at application startup (e.g., in Program.cs) before any
/// outcome messages are created.
/// The default value ("com.company") is for demos and should be replaced
/// at the composition root in real deployments.
/// </summary>
public static class CanonicalConfiguration
{
    private static readonly object SyncRoot = new();
    private static string _organizationPrefix = "com.company";

    /// <summary>
    /// The organization segment prepended to every canonical
    /// (e.g., "com.contoso"). Defaults to "com.company".
    /// Set once at the composition root.
    /// </summary>
    public static string OrganizationPrefix
    {
        get
        {
            lock (SyncRoot)
            {
                return _organizationPrefix;
            }
        }
        set
        {
            if (string.IsNullOrWhiteSpace(value))
                throw new ArgumentException(
                    "Organization prefix must be non-empty.", nameof(value));
            lock (SyncRoot)
            {
                _organizationPrefix = value;
            }
        }
    }
}
