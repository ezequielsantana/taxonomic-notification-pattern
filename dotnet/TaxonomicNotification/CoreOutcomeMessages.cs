namespace TaxonomicNotification;

/// <summary>
/// Built-in core outcome messages covering the foundation taxonomy using the <c>core</c> bounded context.
/// Canonicals follow the uniform taxonomy-first shape <c>{org}/{taxonomyPath}/core/{suffix}</c>.
/// </summary>
public static class CoreOutcomeMessages
{
    /// <summary>Bounded context identifier shared by all built-in core messages.</summary>
    public const string BoundedContext = "core";

    /// <summary>Generic validation failure outcome (<c>error/validation</c>).</summary>
    public static readonly OutcomeMessage ValidationError = OutcomeMessage.From(
        TaxonomicClassification.ValidationError,
        "One or more validation errors occurred",
        BoundedContext,
        nameof(ValidationError));

    /// <summary>Generic record-not-found outcome (<c>error/record-not-found</c>).</summary>
    public static readonly OutcomeMessage RecordNotFound = OutcomeMessage.From(
        TaxonomicClassification.RecordNotFound,
        "The requested record was not found",
        BoundedContext,
        nameof(RecordNotFound));

    /// <summary>Generic operation timeout outcome (<c>error/timeout</c>).</summary>
    public static readonly OutcomeMessage TimeoutError = OutcomeMessage.From(
        TaxonomicClassification.TimeoutError,
        "The operation timed out",
        BoundedContext,
        nameof(TimeoutError));

    /// <summary>Generic concurrency conflict outcome (<c>error/concurrency</c>).</summary>
    public static readonly OutcomeMessage ConcurrencyError = OutcomeMessage.From(
        TaxonomicClassification.ConcurrencyError,
        "A concurrency conflict occurred",
        BoundedContext,
        nameof(ConcurrencyError));

    /// <summary>Generic outdated-version concurrency outcome (<c>error/concurrency/update-attempt-with-outdated-data-version</c>).</summary>
    public static readonly OutcomeMessage UpdateAttemptWithOutdatedDataVersionError = OutcomeMessage.From(
        TaxonomicClassification.UpdateAttemptWithOutdatedDataVersionError,
        "The record was modified by another operation",
        BoundedContext,
        nameof(UpdateAttemptWithOutdatedDataVersionError));

    /// <summary>Generic authentication-required outcome (<c>error/unauthorized</c>).</summary>
    public static readonly OutcomeMessage Unauthorized = OutcomeMessage.From(
        TaxonomicClassification.Unauthorized,
        "Authentication is required",
        BoundedContext,
        nameof(Unauthorized));

    /// <summary>Generic authorization-denied outcome (<c>error/forbidden</c>).</summary>
    public static readonly OutcomeMessage Forbidden = OutcomeMessage.From(
        TaxonomicClassification.Forbidden,
        "Access to the requested resource is forbidden",
        BoundedContext,
        nameof(Forbidden));

    /// <summary>Generic unexpected exception outcome (<c>error/unexpected</c>).</summary>
    public static readonly OutcomeMessage Exception = OutcomeMessage.From(
        TaxonomicClassification.UnexpectedError,
        "An unexpected error occurred",
        BoundedContext,
        nameof(Exception));
}
