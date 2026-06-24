using System.Text.RegularExpressions;

namespace TaxonomicNotification
{
	public partial class OutcomeMessage
	{
		public string Canonical { get; set; } = null!;

		public string Text { get; set; } = null!;

		public string TaxonomyPath { get; set; } = null!;

		private OutcomeMessage() { }

		public static OutcomeMessage From(TaxonomyItem taxonomy, string canonical, string englishText)
		{
			ArgumentNullException.ThrowIfNull(taxonomy);

			if (string.IsNullOrEmpty(taxonomy.Class))
				throw new ArgumentException("Taxonomy must have a non-empty Class.", nameof(taxonomy));

			return new OutcomeMessage()
			{
				TaxonomyPath = taxonomy.TaxonomyPath,
				Canonical = canonical,
				Text = englishText,
			};
		}

		/// <summary>
		/// Creates an OutcomeMessage instance with the specified parameters.
		/// </summary>
		/// <param name="taxonomy"></param>
		/// <param name="englishText"></param>
		/// <param name="contextCanonicalPrefix">bounded-context prefix to be added after the organization prefix, always following a kebab case format</param>
		/// <param name="canonicalSuffix">suffix to be added, always following a kebab case format</param>
		/// <param name="convertCanonicalSuffixToKebabCase">indicates whether the canonical suffix should be converted to kebab case</param>
		/// <param name="organizationPrefix">Optional organization prefix override for this call; when omitted, <see cref="CanonicalConfiguration.OrganizationPrefix"/> is used</param>
		/// <returns></returns>
		public static OutcomeMessage From(
			TaxonomyItem taxonomy,
			string englishText,
			string contextCanonicalPrefix,
			string canonicalSuffix,
			bool convertCanonicalSuffixToKebabCase = true,
			string? organizationPrefix = null)
		{
			ArgumentNullException.ThrowIfNull(taxonomy);

			if (string.IsNullOrEmpty(taxonomy.Class))
				throw new ArgumentException("Taxonomy must have a non-empty Class.", nameof(taxonomy));


			if (string.IsNullOrWhiteSpace(contextCanonicalPrefix))
				throw new ArgumentException("Context canonical prefix must be provided.", nameof(contextCanonicalPrefix));

			canonicalSuffix = convertCanonicalSuffixToKebabCase ? PascalToKebabCase(canonicalSuffix) : canonicalSuffix;
			var orgPrefix = organizationPrefix ?? CanonicalConfiguration.OrganizationPrefix;

			return new OutcomeMessage()
			{
				TaxonomyPath = taxonomy.TaxonomyPath,
				Canonical = $"{orgPrefix}/{contextCanonicalPrefix}/{taxonomy.TaxonomyPath}/{canonicalSuffix}",
				Text = englishText,
			};

			static string PascalToKebabCase(string value)
			{
				if (string.IsNullOrEmpty(value))
					return value;

				return PascalToKebabCaseRegex().Replace(value, "-$1")
					.ToLowerInvariant();
			}
		}

		public static OutcomeMessage Error(
			string englishText,
			string contextCanonicalPrefix,
			string canonicalSuffix,
			bool convertCanonicalSuffixToKebabCase = true,
			string? organizationPrefix = null)
		{
			return From(
				TaxonomicClassification.Error,
				englishText,
				contextCanonicalPrefix,
				canonicalSuffix,
				convertCanonicalSuffixToKebabCase,
				organizationPrefix);
		}

		public static OutcomeMessage Warning(
			string englishText,
			string contextCanonicalPrefix,
			string canonicalSuffix,
			bool convertCanonicalSuffixToKebabCase = true,
			string? organizationPrefix = null)
		{
			return From(
				TaxonomicClassification.Warning,
				englishText,
				contextCanonicalPrefix,
				canonicalSuffix,
				convertCanonicalSuffixToKebabCase,
				organizationPrefix);
		}

		public static OutcomeMessage Success(
			string englishText,
			string contextCanonicalPrefix,
			string canonicalSuffix,
			bool convertCanonicalSuffixToKebabCase = true,
			string? organizationPrefix = null)
		{
			return From(
				TaxonomicClassification.Success,
				englishText,
				contextCanonicalPrefix,
				canonicalSuffix,
				convertCanonicalSuffixToKebabCase,
				organizationPrefix);
		}

        [GeneratedRegex("(?<!^)([A-Z][a-z]|(?<=[a-z])[A-Z0-9])", RegexOptions.Compiled)]
		private static partial Regex PascalToKebabCaseRegex();
	}
}
