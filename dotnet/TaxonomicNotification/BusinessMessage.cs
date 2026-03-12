using System.Text.RegularExpressions;

namespace TaxonomicNotification
{
	public partial class BusinessMessage
	{
		public const string OrganizationCanonicalPrefix = "com.company";

		public string Canonical { get; set; } = null!;

		public string Text { get; set; } = null!;

		public string TaxonomyPath { get; set; } = null!;

		private BusinessMessage() { }

		public static BusinessMessage From(TaxononyItem taxonomy, string canonical, string englishText)
		{
			ArgumentNullException.ThrowIfNull(taxonomy);

			if (string.IsNullOrEmpty(taxonomy.Class))
				throw new ArgumentException("Taxonomy must have a non-empty Class.", nameof(taxonomy));

			return new BusinessMessage()
			{
				TaxonomyPath = taxonomy.TaxonomyPath,
				Canonical = canonical,
				Text = englishText,
			};
		}

		/// <summary>
		/// Creates a BusinessMessage instance with the specified parameters.
		/// </summary>
		/// <param name="taxonomy"></param>
		/// <param name="englishText"></param>
		/// <param name="contextCanonicalPrefix">bounded-context prefix to be added after the organization prefix, always following a kebab case format</param>
		/// <param name="canonicalSuffix">suffix to be added, always following a kebab case format</param>
		/// <param name="convertCanonicalSuffixToKebabCase">indicates whether the canonical suffix should be converted to kebab case</param>
		/// <returns></returns>
		public static BusinessMessage From(TaxononyItem taxonomy, string englishText, string contextCanonicalPrefix, string canonicalSuffix, bool convertCanonicalSuffixToKebabCase = true)
		{
			ArgumentNullException.ThrowIfNull(taxonomy);

			if (string.IsNullOrEmpty(taxonomy.Class))
				throw new ArgumentException("Taxonomy must have a non-empty Class.", nameof(taxonomy));


			if (string.IsNullOrWhiteSpace(contextCanonicalPrefix))
				throw new ArgumentException("Context canonical prefix must be provided.", nameof(contextCanonicalPrefix));

			canonicalSuffix = convertCanonicalSuffixToKebabCase ? PascalToKebabCase(canonicalSuffix) : canonicalSuffix;

			return new BusinessMessage()
			{
				TaxonomyPath = taxonomy.TaxonomyPath,
				Canonical = $"{OrganizationCanonicalPrefix}/{contextCanonicalPrefix}/{taxonomy.TaxonomyPath}/{canonicalSuffix}",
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

		public static BusinessMessage Error(string englishText, string contextCanonicalPrefix, string canonicalSuffix, bool convertCanonicalSuffixToKebabCase = true)
		{
			return From(
				TaxonomicClassification.Error,
				englishText,
				contextCanonicalPrefix,
				canonicalSuffix,
				convertCanonicalSuffixToKebabCase);
		}

		public static BusinessMessage Warning(string englishText, string contextCanonicalPrefix, string canonicalSuffix, bool convertCanonicalSuffixToKebabCase = true)
		{
			return From(
				TaxonomicClassification.Warning,
				englishText,
				contextCanonicalPrefix,
				canonicalSuffix,
				convertCanonicalSuffixToKebabCase);
		}

		public static BusinessMessage Success(string englishText, string contextCanonicalPrefix, string canonicalSuffix, bool convertCanonicalSuffixToKebabCase = true)
		{
			return From(
				TaxonomicClassification.Success,
				englishText,
				contextCanonicalPrefix,
				canonicalSuffix,
				convertCanonicalSuffixToKebabCase);
		}

        [GeneratedRegex("(?<!^)([A-Z][a-z]|(?<=[a-z])[A-Z0-9])", RegexOptions.Compiled)]
		private static partial Regex PascalToKebabCaseRegex();
	}
}
