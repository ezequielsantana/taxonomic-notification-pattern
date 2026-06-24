namespace TaxonomicNotification;

public static class CoreOutcomeMessages
{
	public static readonly OutcomeMessage Exception = OutcomeMessage.From(
		TaxonomicClassification.Error,
		"An unexpected error occurred",
		"core",
		nameof(Exception),
		true
	);
}
