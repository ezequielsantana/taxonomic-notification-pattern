using System.Text.Json.Serialization;

namespace TaxonomicNotification.Content;

/// <summary>
/// Diagnostic content capturing exception details for logging and allow-listed development environments.
/// Subject to fail-closed disclosure control at HTTP boundaries.
/// </summary>
public sealed class ExceptionContent : IOutcomeContent
{
    /// <inheritdoc />
    public static string CanonicalSuffix => "outcome-envelope/content/exception";

    /// <inheritdoc />
    public static string Canonical => $"{CanonicalConfiguration.OrganizationPrefix}/{CanonicalSuffix}";

    /// <summary>
    /// Gets the exception's fully qualified type name (<see cref="Type.FullName"/> fallback to <see cref="System.Reflection.MemberInfo.Name"/>).
    /// </summary>
    public string ExceptionType { get; }

    /// <summary>
    /// Gets the exception message.
    /// </summary>
    public string ExceptionMessage { get; }

    /// <summary>
    /// Gets the exception stack trace, or <see langword="null"/> if unavailable.
    /// </summary>
    public string? StackTrace { get; }

    /// <summary>
    /// Gets the inner exception message, if present.
    /// </summary>
    public string? InnerException { get; }

    /// <summary>
    /// Initializes a new instance of <see cref="ExceptionContent"/>.
    /// </summary>
    /// <param name="exceptionType">The exception type name.</param>
    /// <param name="exceptionMessage">The exception message.</param>
    /// <param name="stackTrace">Optional stack trace.</param>
    /// <param name="innerException">Optional inner exception message.</param>
    [JsonConstructor]
    public ExceptionContent(
        string exceptionType,
        string exceptionMessage,
        string? stackTrace = null,
        string? innerException = null)
    {
        if (string.IsNullOrWhiteSpace(exceptionType))
        {
            throw new ArgumentException("Exception type must be non-empty.", nameof(exceptionType));
        }

        ArgumentNullException.ThrowIfNull(exceptionMessage);

        ExceptionType = exceptionType;
        ExceptionMessage = exceptionMessage;
        StackTrace = stackTrace;
        InnerException = innerException;
    }

    /// <summary>
    /// Creates an <see cref="ExceptionContent"/> snapshot from a thrown <see cref="Exception"/>.
    /// </summary>
    /// <param name="exception">The exception to capture.</param>
    /// <returns>An immutable <see cref="ExceptionContent"/> instance.</returns>
    public static ExceptionContent FromException(Exception exception)
    {
        ArgumentNullException.ThrowIfNull(exception);

        var type = exception.GetType();
        return new ExceptionContent(
            exceptionType: type.FullName ?? type.Name,
            exceptionMessage: exception.Message,
            stackTrace: exception.StackTrace,
            innerException: exception.InnerException?.Message);
    }
}
