namespace TaxonomicNotification;

public static class CoreBusinessMessages
{
	public static readonly BusinessMessage Exception = BusinessMessage.From(
		TaxonomicClassification.Error,
		"An unexpected error occurred",
		"core",
		nameof(Exception),
		true
	);
}
