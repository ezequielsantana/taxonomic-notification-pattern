namespace TaxonomicNotification
{
    public abstract class TaxononyItemBase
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

    public class TaxononyItem : TaxononyItemBase
    {
    }

    public static class TaxonomicClassification
    {
        public static readonly TaxononyItem Success = new TaxononyItem()
        {
            Class = "success",
        };

        public static readonly TaxononyItem Error = new TaxononyItem()
        {
            Class = "error",
        };

        public static readonly TaxononyItem ValidationError = new TaxononyItem()
        {
            SuperClass = Error.TaxonomyPath,
            Class = "validation",
        };

        public static readonly TaxononyItem RecordNotFound = new TaxononyItem()
        {
            SuperClass = Error.TaxonomyPath,
            Class = "record-not-found",
        };

        public static readonly TaxononyItem TimeoutError = new TaxononyItem()
        {
            SuperClass = Error.TaxonomyPath,
            Class = "timeout",
        };

        public static readonly TaxononyItem ConcurrencyError = new TaxononyItem()
        {
            SuperClass = Error.TaxonomyPath,
            Class = "concurrency",
        };

        public static readonly TaxononyItem UpdateAttemptWithOutdatedDataVersionError = new TaxononyItem()
        {
            SuperClass = ConcurrencyError.TaxonomyPath,
            Class = "update-attempt-with-outdated-data-version",
        };

        public static readonly TaxononyItem Warning = new TaxononyItem()
        {
            Class = "warning",
        };
    }
}
