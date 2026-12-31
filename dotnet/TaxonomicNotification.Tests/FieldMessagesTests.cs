using System.Text.Json;
using TaxonomicNotification.Content;
using Xunit;

namespace TaxonomicNotification.Tests;

public class FieldMessagesTests
{
    private static readonly OutcomeMessage RequiredField = OutcomeMessage.From(
        TaxonomicClassification.ValidationError,
        "Field is required",
        "payroll",
        "RequiredField");

    private static readonly OutcomeMessage NegativeAmount = OutcomeMessage.From(
        TaxonomicClassification.ValidationError,
        "Amount cannot be negative",
        "payroll",
        "NegativeAmount");

    private static readonly OutcomeMessage InvalidPeriodRange = OutcomeMessage.From(
        TaxonomicClassification.ValidationError,
        "Pay period end must be on or after start",
        "payroll",
        "InvalidPeriodRange");

    private static readonly OutcomeMessage SalaryBelowMinWage = OutcomeMessage.Warning(
        "Salary is below minimum wage",
        "payroll",
        "SalaryBelowMinimumWage");

    private static readonly OutcomeMessage PayslipProcessed = OutcomeMessage.Success(
        "Payslip processed",
        "payroll",
        "PayslipProcessed");

    [Fact]
    public void WithFieldMessages_DeduplicatesDistinctFieldMessagesIntoSecondaryMessages_ExcludingPrimary()
    {
        var fields = new[]
        {
            new FieldMessage("name", RequiredField),
            new FieldMessage("position", RequiredField), // duplicate canonical
            new FieldMessage("amount", NegativeAmount, path: "deductions[0].amount"),
            FieldMessage.ForEntity(InvalidPeriodRange),
            new FieldMessage("period", CoreOutcomeMessages.ValidationError), // matches primary -> excluded
        };

        var envelope = OutcomeEnvelope.WithFieldMessages(fields);

        Assert.Equal(CoreOutcomeMessages.ValidationError, envelope.Message);
        Assert.Equal(FieldMessagesContent.Canonical, envelope.ContentCanonical);
        Assert.Equal(5, envelope.FieldMessages.Count);
        Assert.Equal(string.Empty, envelope.FieldMessages[3].FieldId);
        Assert.Equal("deductions[0].amount", envelope.FieldMessages[2].Path);

        // SecondaryMessages preserves insertion order, deduplicates by canonical, and excludes primary
        Assert.Equal(
            [RequiredField, NegativeAmount, InvalidPeriodRange],
            envelope.SecondaryMessages);
    }

    [Fact]
    public void WithFieldMessages_AllowsWarningsUnderSuccess_AndRejectsErrorsUnderSuccess()
    {
        var warningEnvelope = OutcomeEnvelope.WithFieldMessages(
            PayslipProcessed,
            [new FieldMessage("salary", SalaryBelowMinWage)]);

        Assert.Equal(PayslipProcessed, warningEnvelope.Message);
        Assert.Single(warningEnvelope.FieldMessages);
        Assert.Single(warningEnvelope.SecondaryMessages);
        Assert.Equal(SalaryBelowMinWage, warningEnvelope.SecondaryMessages[0]);

        Assert.Throws<ArgumentException>(() =>
            OutcomeEnvelope.WithFieldMessages(
                PayslipProcessed,
                [new FieldMessage("salary", NegativeAmount)]));
    }

    [Fact]
    public void FindMessage_SearchesPrimary_Secondary_AndFieldMessages()
    {
        var envelope = OutcomeEnvelope.WithFieldMessages(
            [
                new FieldMessage("amount", NegativeAmount, path: "deductions[0].amount"),
                new FieldMessage("salary", SalaryBelowMinWage),
            ]);

        Assert.Equal(CoreOutcomeMessages.ValidationError, envelope.FindMessage(CoreOutcomeMessages.ValidationError.Canonical));
        Assert.Equal(NegativeAmount, envelope.FindMessage(NegativeAmount.Canonical));
        Assert.Equal(SalaryBelowMinWage, envelope.FindMessage(TaxonomicClassification.Warning));
        Assert.Null(envelope.FindMessage("com.company/error/payroll/does-not-exist"));
        Assert.Null(envelope.FindMessage(TaxonomicClassification.RecordNotFound));
    }

    [Fact]
    public void FieldMessages_RoundTripsCleanlyOverJson_WithoutDuplicatingOnWire()
    {
        var options = new JsonSerializerOptions(JsonSerializerDefaults.Web);
        var original = OutcomeEnvelope.WithFieldMessages(
            [
                new FieldMessage("amount", NegativeAmount, path: "deductions[0].amount"),
                FieldMessage.ForEntity(InvalidPeriodRange),
            ]);

        var json = JsonSerializer.Serialize(original, options);

        // FieldMessages convenience property is [JsonIgnore] so it does not duplicate Content on wire
        using (var doc = JsonDocument.Parse(json))
        {
            Assert.False(doc.RootElement.TryGetProperty("fieldMessages", out _));
            Assert.True(doc.RootElement.TryGetProperty("content", out _));
        }

        var deserialized = JsonSerializer.Deserialize<OutcomeEnvelope>(json, options);

        Assert.NotNull(deserialized);
        Assert.Equal(2, deserialized.FieldMessages.Count);
        Assert.Equal("amount", deserialized.FieldMessages[0].FieldId);
        Assert.Equal("deductions[0].amount", deserialized.FieldMessages[0].Path);
        Assert.Equal(NegativeAmount, deserialized.FieldMessages[0].Message);
        Assert.Equal(string.Empty, deserialized.FieldMessages[1].FieldId);
        Assert.Equal(InvalidPeriodRange, deserialized.FieldMessages[1].Message);
        Assert.Equal(NegativeAmount, deserialized.FindMessage(NegativeAmount.Canonical));
    }
}
