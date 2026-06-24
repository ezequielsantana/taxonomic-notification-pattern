namespace TaxonomicNotification
{
	public sealed class OutcomeEnvelope
	{
		public string Canonical { get; private set; } = null!;

		public OutcomeMessage Message { get; set; } = null!;

		public List<OutcomeMessage> SecondaryMessages { get; set; } = new List<OutcomeMessage>();

		public object? Content { get; set; }

		public string? ContentCanonical { get; set; }

		private OutcomeEnvelope() { }

		public static OutcomeEnvelope From(OutcomeMessage outcomeMessage, List<OutcomeMessage>? secondaryMessages = null)
		{
			return new OutcomeEnvelope
			{
				Canonical = "outcome-envelope",
				Message = outcomeMessage,
				SecondaryMessages = secondaryMessages ?? new List<OutcomeMessage>()
			};
		}

		public static OutcomeEnvelope RecordNotFound(OutcomeMessage outcomeMessage, string recordType, Guid recordId, List<OutcomeMessage>? secondaryMessages = null)
		{
			return RecordNotFound(outcomeMessage, recordType, recordId.ToString(), secondaryMessages);
		}

		public static OutcomeEnvelope RecordNotFound(OutcomeMessage outcomeMessage, string recordType, string recordId, List<OutcomeMessage>? secondaryMessages = null)
		{
			if (!TaxonomicClassification.RecordNotFound.IsOrDescendantOf(outcomeMessage.TaxonomyPath))
			{
				throw new ArgumentException(
					$"OutcomeMessage taxonomy '{outcomeMessage.TaxonomyPath}' must inherit from '{TaxonomicClassification.RecordNotFound.TaxonomyPath}'.",
					nameof(outcomeMessage));
			}

			var content = new RecordNotFoundContent
			{
				RecordType = recordType,
				RecordId = recordId
			};

			return new OutcomeEnvelope
			{
				Canonical = "outcome-envelope",
				Message = outcomeMessage,
				SecondaryMessages = secondaryMessages ?? new List<OutcomeMessage>(),
				Content = content,
				ContentCanonical = RecordNotFoundContent.Canonical,
			};
		}

		/// <summary>
		/// Creates an OutcomeEnvelope for an exception.
		/// Exception details are stored in Content for logging and development environments.
		/// Use ToActionResult with disclosure control to strip these details from production HTTP responses.
		/// </summary>
		public static OutcomeEnvelope Exception(OutcomeMessage outcomeMessage, System.Exception exception, List<OutcomeMessage>? secondaryMessages = null)
		{
			if (!TaxonomicClassification.Error.IsOrDescendantOf(outcomeMessage.TaxonomyPath))
			{
				throw new ArgumentException(
					$"OutcomeMessage taxonomy '{outcomeMessage.TaxonomyPath}' must inherit from '{TaxonomicClassification.Error.TaxonomyPath}'.",
					nameof(outcomeMessage));
			}

			var content = new ExceptionContent
			{
				ExceptionType = exception.GetType().Name,
				ExceptionMessage = exception.Message,
				StackTrace = exception.StackTrace ?? string.Empty,
				InnerException = exception.InnerException?.Message
			};

			return new OutcomeEnvelope
			{
				Canonical = "outcome-envelope",
				Message = outcomeMessage,
				SecondaryMessages = secondaryMessages ?? new List<OutcomeMessage>(),
				Content = content,
				ContentCanonical = ExceptionContent.Canonical,
			};
		}

		public sealed class RecordNotFoundContent
		{
			public static string Canonical => $"{CanonicalConfiguration.OrganizationPrefix}/outcome-envelope/content/record-not-found";

			public string RecordType { get; set; } = null!;

			public string RecordId { get; set; } = null!;
		}

		public sealed class ExceptionContent
		{
			public static string Canonical => $"{CanonicalConfiguration.OrganizationPrefix}/outcome-envelope/content/exception";

			public string ExceptionType { get; set; } = null!;

			public string ExceptionMessage { get; set; } = null!;

			public string StackTrace { get; set; } = null!;

			public string? InnerException { get; set; }
		}
	}
}
