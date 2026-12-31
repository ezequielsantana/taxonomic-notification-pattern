using System.Text.Json;
using TaxonomicNotification.Content;
using Xunit;

namespace TaxonomicNotification.Tests;

public class OutcomeEnvelopeTests
{
    private sealed record CustomPayload(string Code, int RetryAfterSeconds);

    private static readonly OutcomeMessage PayrollNotFound = OutcomeMessage.From(
        TaxonomicClassification.RecordNotFound,
        "Employee not found",
        "payroll",
        "EmployeeNotFound");

    private static readonly OutcomeMessage PayrollWarning = OutcomeMessage.Warning(
        "Salary below minimum wage",
        "payroll",
        "SalaryBelowMinimumWage");

    private static readonly OutcomeMessage PayrollSuccess = OutcomeMessage.Success(
        "Payslip processed",
        "payroll",
        "PayslipProcessed");

    [Fact]
    public void From_WithCustomContent_RequiresContentCanonical()
    {
        Assert.Throws<ArgumentException>(() =>
            OutcomeEnvelope.From(PayrollSuccess, new CustomPayload("A", 10), contentCanonical: null));

        Assert.Throws<ArgumentException>(() =>
            OutcomeEnvelope.From(PayrollSuccess, new CustomPayload("A", 10), contentCanonical: "   "));

        var envelope = OutcomeEnvelope.From(
            PayrollSuccess,
            new CustomPayload("A", 10),
            "com.company/outcome-envelope/content/custom-payload");

        Assert.True(envelope.TryGetContent<CustomPayload>(out var payload));
        Assert.Equal("A", payload.Code);
        Assert.Equal(10, payload.RetryAfterSeconds);
    }

    [Fact]
    public void SecondaryMessages_AreDefensivelySnapshotted_AndImmutable()
    {
        var source = new List<OutcomeMessage> { PayrollWarning };
        var envelope = OutcomeEnvelope.From(PayrollSuccess, source);

        source.Add(OutcomeMessage.Warning("Another warning", "payroll", "AnotherWarning"));

        Assert.Single(envelope.SecondaryMessages);
        Assert.Equal(PayrollWarning, envelope.SecondaryMessages[0]);
    }

    [Fact]
    public void ErrorSecondaryMessage_RequiresErrorDescendantPrimaryMessage()
    {
        Assert.Throws<ArgumentException>(() =>
            OutcomeEnvelope.From(PayrollSuccess, [CoreOutcomeMessages.ValidationError]));

        Assert.Throws<ArgumentException>(() =>
            OutcomeEnvelope.From(PayrollWarning, [CoreOutcomeMessages.RecordNotFound]));

        // Warnings under Success, Warning, or Error are allowed
        var underSuccess = OutcomeEnvelope.From(PayrollSuccess, [PayrollWarning]);
        var underError = OutcomeEnvelope.From(CoreOutcomeMessages.ValidationError, [PayrollWarning]);

        Assert.Single(underSuccess.SecondaryMessages);
        Assert.Single(underError.SecondaryMessages);
    }

    [Fact]
    public void RecordNotFound_SupportsCoreDefault_CustomMessage_AndObjectRecordId()
    {
        var guid = Guid.NewGuid();
        var fromGuid = OutcomeEnvelope.RecordNotFound(PayrollNotFound, "employee", guid);
        var fromInt = OutcomeEnvelope.RecordNotFound("invoice", 42);

        Assert.Equal(PayrollNotFound, fromGuid.Message);
        Assert.True(fromGuid.TryGetContent<RecordNotFoundContent>(out var guidContent));
        Assert.Equal("employee", guidContent.RecordType);
        Assert.Equal(guid.ToString(), guidContent.RecordId);

        Assert.Equal(CoreOutcomeMessages.RecordNotFound, fromInt.Message);
        Assert.True(fromInt.TryGetContent<RecordNotFoundContent>(out var intContent));
        Assert.Equal("invoice", intContent.RecordType);
        Assert.Equal("42", intContent.RecordId);
    }

    [Fact]
    public void UnauthorizedAndForbidden_SupportCoreDefaults_AndForbiddenContent()
    {
        var unauthorized = OutcomeEnvelope.Unauthorized();
        Assert.Equal(CoreOutcomeMessages.Unauthorized, unauthorized.Message);
        Assert.Null(unauthorized.Content);

        var forbiddenNoMeta = OutcomeEnvelope.Forbidden();
        Assert.Equal(CoreOutcomeMessages.Forbidden, forbiddenNoMeta.Message);
        Assert.Null(forbiddenNoMeta.Content);

        var forbidden = OutcomeEnvelope.Forbidden(
            resource: "payslip",
            action: "approve",
            requiredPermission: "payroll:approve");

        Assert.Equal(ForbiddenContent.Canonical, forbidden.ContentCanonical);
        Assert.True(forbidden.TryGetContent<ForbiddenContent>(out var content));
        Assert.Equal("payslip", content.Resource);
        Assert.Equal("approve", content.Action);
        Assert.Equal("payroll:approve", content.RequiredPermission);
    }

    [Fact]
    public void ExceptionFactory_UsesFullName_NullableStackTrace_AndUnexpectedErrorCoreMessage()
    {
        var inner = new InvalidOperationException("Inner failure");
        var ex = new ApplicationException("Outer failure", inner);

        var envelope = OutcomeEnvelope.Exception(ex);

        Assert.Equal(CoreOutcomeMessages.Exception, envelope.Message);
        Assert.Equal(TaxonomicClassification.UnexpectedError.TaxonomyPath, envelope.Message.TaxonomyPath);
        Assert.Equal(ExceptionContent.Canonical, envelope.ContentCanonical);
        Assert.True(envelope.TryGetContent<ExceptionContent>(out var content));
        Assert.Equal(typeof(ApplicationException).FullName, content.ExceptionType);
        Assert.Equal("Outer failure", content.ExceptionMessage);
        Assert.Null(content.StackTrace);
        Assert.Equal("Inner failure", content.InnerException);
    }

    [Fact]
    public void WithoutContent_ReturnsNewInstance_WithoutMutatingOriginal()
    {
        var original = OutcomeEnvelope.Exception(new InvalidOperationException("boom"));
        var redacted = original.WithoutContent();

        Assert.NotSame(original, redacted);
        Assert.NotNull(original.Content);
        Assert.NotNull(original.ContentCanonical);
        Assert.Null(redacted.Content);
        Assert.Null(redacted.ContentCanonical);
        Assert.Equal(original.Message, redacted.Message);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void JsonRoundTrip_WorksWithWebCamelCase_AndDefaultOptions_AndRejectsWrongContentType(bool useWebDefaults)
    {
        var serializerOptions = useWebDefaults
            ? new JsonSerializerOptions(JsonSerializerDefaults.Web)
            : new JsonSerializerOptions();

        var original = OutcomeEnvelope.RecordNotFound(PayrollNotFound, "employee", 98765);

        var json = JsonSerializer.Serialize(original, serializerOptions);
        var deserialized = JsonSerializer.Deserialize<OutcomeEnvelope>(json, serializerOptions);

        Assert.NotNull(deserialized);
        Assert.Equal(OutcomeEnvelope.DefaultCanonical, deserialized.Canonical);
        Assert.Equal(original.Message, deserialized.Message);
        Assert.Equal(RecordNotFoundContent.Canonical, deserialized.ContentCanonical);

        // Deserialized Content is JsonElement, yet TryGetContent<T> works identically to in-process
        Assert.IsType<JsonElement>(deserialized.Content);
        Assert.True(deserialized.TryGetContent<RecordNotFoundContent>(out var content));
        Assert.Equal("employee", content.RecordType);
        Assert.Equal("98765", content.RecordId);

        // Wrong built-in content type must NOT falsely deserialize even if properties are optional
        Assert.False(deserialized.TryGetContent<ForbiddenContent>(out _));
        Assert.False(deserialized.TryGetContent<ExceptionContent>(out _));
    }

    [Fact]
    public void TryGetContent_WithExpectedCanonical_EnforcesExactMatch()
    {
        var options = new JsonSerializerOptions(JsonSerializerDefaults.Web);
        var envelope = OutcomeEnvelope.From(
            PayrollSuccess,
            new CustomPayload("RETRY", 30),
            "com.company/outcome-envelope/content/retry-hint");

        var roundTripped = JsonSerializer.Deserialize<OutcomeEnvelope>(
            JsonSerializer.Serialize(envelope, options),
            options)!;

        Assert.False(roundTripped.TryGetContent<CustomPayload>("com.company/outcome-envelope/content/other", out _));
        Assert.True(roundTripped.TryGetContent<CustomPayload>("com.company/outcome-envelope/content/retry-hint", out var payload));
        Assert.Equal("RETRY", payload.Code);
        Assert.Equal(30, payload.RetryAfterSeconds);
    }
}
