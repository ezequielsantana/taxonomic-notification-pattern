namespace TaxonomicNotification
{
	public sealed class BusinessResponse
	{
		public string Canonical { get; private set; } = null!;

		public BusinessMessage Message { get; set; } = null!;

		public List<BusinessMessage> SecondaryMessages { get; set; } = new List<BusinessMessage>();

		public object? Content { get; set; }

		public string? ContentCanonical { get; set; }

		private BusinessResponse() { }

		public static BusinessResponse From(BusinessMessage businessMessage, List<BusinessMessage>? secondaryMessages = null)
		{
			return new BusinessResponse
			{
				Canonical = "business-response",
				Message = businessMessage,
				SecondaryMessages = secondaryMessages ?? new List<BusinessMessage>()
			};
		}

		public static BusinessResponse RecordNotFound(BusinessMessage businessMessage, string recordType, Guid recordId, List<BusinessMessage>? secondaryMessages = null)
		{
			return RecordNotFound(businessMessage, recordType, recordId.ToString(), secondaryMessages);
		}

		public static BusinessResponse RecordNotFound(BusinessMessage businessMessage, string recordType, string recordId, List<BusinessMessage>? secondaryMessages = null)
		{
			if (!TaxonomicClassification.RecordNotFound.IsOrDescendantOf(businessMessage.TaxonomyPath))
			{
				throw new ArgumentException(
					$"BusinessMessage taxonomy '{businessMessage.TaxonomyPath}' must inherit from '{TaxonomicClassification.RecordNotFound.TaxonomyPath}'.",
					nameof(businessMessage));
			}

			var content = new RecordNotFoundContent
			{
				RecordType = recordType,
				RecordId = recordId
			};

			return new BusinessResponse
			{
				Canonical = "business-response",
				Message = businessMessage,
				SecondaryMessages = secondaryMessages ?? new List<BusinessMessage>(),
				Content = content,
				ContentCanonical = RecordNotFoundContent.Canonical,
			};
		}

		/// <summary>
		/// Creates a BusinessResponse for an exception.
		/// Exception details are stored in Content for logging and development environments.
		/// Use ToActionResult with disclosure control to strip these details from production HTTP responses.
		/// </summary>
		public static BusinessResponse Exception(BusinessMessage businessMessage, System.Exception exception, List<BusinessMessage>? secondaryMessages = null)
		{
			if (!TaxonomicClassification.Error.IsOrDescendantOf(businessMessage.TaxonomyPath))
			{
				throw new ArgumentException(
					$"BusinessMessage taxonomy '{businessMessage.TaxonomyPath}' must inherit from '{TaxonomicClassification.Error.TaxonomyPath}'.",
					nameof(businessMessage));
			}

			var content = new ExceptionContent
			{
				ExceptionType = exception.GetType().Name,
				ExceptionMessage = exception.Message,
				StackTrace = exception.StackTrace ?? string.Empty,
				InnerException = exception.InnerException?.Message
			};

			return new BusinessResponse
			{
				Canonical = "business-response",
				Message = businessMessage,
				SecondaryMessages = secondaryMessages ?? new List<BusinessMessage>(),
				Content = content,
				ContentCanonical = ExceptionContent.Canonical,
			};
		}

		public sealed class RecordNotFoundContent
		{
			public static string Canonical => "com.company/business-response/content/record-not-found";

			public string RecordType { get; set; } = null!;

			public string RecordId { get; set; } = null!;
		}

		public sealed class ExceptionContent
		{
			public static string Canonical => "com.company/business-response/content/exception";

			public string ExceptionType { get; set; } = null!;

			public string ExceptionMessage { get; set; } = null!;

			public string StackTrace { get; set; } = null!;

			public string? InnerException { get; set; }
		}
	}
}
