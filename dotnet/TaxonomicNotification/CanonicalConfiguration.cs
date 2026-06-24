namespace TaxonomicNotification;

/// <summary>
/// Process-wide configuration for canonical identifier construction.
/// Set <see cref="OrganizationPrefix"/> at application startup to configure the organization segment
/// used in all canonical identifiers.
/// </summary>
public static class CanonicalConfiguration
{
	/// <summary>
	/// The organization prefix prepended to all canonical identifiers.
	/// Defaults to <c>"com.company"</c>. Set at application startup for the process-wide default.
	/// Individual calls to <see cref="OutcomeMessage.From"/> can override this with an <c>organizationPrefix</c> argument.
	/// </summary>
	public static string OrganizationPrefix { get; set; } = "com.company";
}
