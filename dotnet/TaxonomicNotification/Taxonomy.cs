namespace TaxonomicNotification
{
    public abstract class TaxonomyItemBase
    {
        public string SuperClass { get; set; } = null!;

        public string Class { get; set; } = null!;

        public string TaxonomyPath
        {
            get
            {
                if (string.IsNullOrEmpty(Class))
                {
                    throw new Exception("Class must be defined");
                }

                return !string.IsNullOrEmpty(SuperClass) ? $"{SuperClass}/{Class}" : $"{Class}";
            }
        }

        /// <summary>
        /// Returns true if the given taxonomy path matches this item exactly
        /// or is a descendant in the hierarchy (delimited by '/').
        /// </summary>
        public bool IsOrDescendantOf(string taxonomyPath)
        {
            return taxonomyPath == TaxonomyPath || taxonomyPath.StartsWith(TaxonomyPath + "/", StringComparison.Ordinal);
        }
    }

    public class TaxonomyItem : TaxonomyItemBase
    {
    }

    public static class TaxonomicClassification
    {
        public static readonly TaxonomyItem Success = new TaxonomyItem()
        {
            Class = "success",
        };

        public static readonly TaxonomyItem Error = new TaxonomyItem()
        {
            Class = "error",
        };

        public static readonly TaxonomyItem ValidationError = new TaxonomyItem()
        {
            SuperClass = Error.TaxonomyPath,
            Class = "validation",
        };

        public static readonly TaxonomyItem RecordNotFound = new TaxonomyItem()
        {
            SuperClass = Error.TaxonomyPath,
            Class = "record-not-found",
        };

        public static readonly TaxonomyItem TimeoutError = new TaxonomyItem()
        {
            SuperClass = Error.TaxonomyPath,
            Class = "timeout",
        };

        public static readonly TaxonomyItem ConcurrencyError = new TaxonomyItem()
        {
            SuperClass = Error.TaxonomyPath,
            Class = "concurrency",
        };

        public static readonly TaxonomyItem UpdateAttemptWithOutdatedDataVersionError = new TaxonomyItem()
        {
            SuperClass = ConcurrencyError.TaxonomyPath,
            Class = "update-attempt-with-outdated-data-version",
        };

        public static readonly TaxonomyItem Warning = new TaxonomyItem()
        {
            Class = "warning",
        };
    }
}
