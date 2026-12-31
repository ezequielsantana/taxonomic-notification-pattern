using System.Text.Json;
using Xunit;

namespace TaxonomicNotification.Tests;

public class OutcomeMessageTests
{
    [Fact]
    public void From_UsesTaxonomyFirstCanonicalOrdering_AndExposesBoundedContext()
    {
        var message = OutcomeMessage.From(
            TaxonomicClassification.RecordNotFound,
            "Employee not found",
            "payroll",
            "EmployeeNotFound");

        Assert.Equal("com.company/error/record-not-found/payroll/employee-not-found", message.Canonical);
        Assert.Equal("error/record-not-found", message.TaxonomyPath);
        Assert.Equal("payroll", message.BoundedContext);
        Assert.Equal("Employee not found", message.Text);
    }

    [Fact]
    public void From_SupportsPerCallOrganizationPrefixOverride()
    {
        var message = OutcomeMessage.From(
            TaxonomicClassification.TimeoutError,
            "Provider timed out",
            "billing",
            "ProviderTimeout",
            organizationPrefix: "com.partner");

        Assert.Equal("com.partner/error/timeout/billing/provider-timeout", message.Canonical);
        Assert.Equal("billing", message.BoundedContext);
    }

    [Fact]
    public void From_WithExplicitCanonical_AllowsNullBoundedContext()
    {
        var message = OutcomeMessage.From(
            TaxonomicClassification.Warning,
            "com.company/warning/custom/manual-code",
            "Manual warning");

        Assert.Equal("com.company/warning/custom/manual-code", message.Canonical);
        Assert.Null(message.BoundedContext);
    }

    [Fact]
    public void ConvenienceFactories_SetExpectedTaxonomies()
    {
        var error = OutcomeMessage.Error("Err", "orders", "OrderFailed");
        var warning = OutcomeMessage.Warning("Warn", "orders", "StockLow");
        var success = OutcomeMessage.Success("Ok", "orders", "OrderPlaced");

        Assert.Equal("error", error.TaxonomyPath);
        Assert.Equal("warning", warning.TaxonomyPath);
        Assert.Equal("success", success.TaxonomyPath);
    }

    [Fact]
    public void CoreOutcomeMessages_CoverFoundationTaxonomy_WithUniformPrefixShape()
    {
        var allCore = new[]
        {
            (CoreOutcomeMessages.ValidationError, TaxonomicClassification.ValidationError),
            (CoreOutcomeMessages.RecordNotFound, TaxonomicClassification.RecordNotFound),
            (CoreOutcomeMessages.TimeoutError, TaxonomicClassification.TimeoutError),
            (CoreOutcomeMessages.ConcurrencyError, TaxonomicClassification.ConcurrencyError),
            (CoreOutcomeMessages.UpdateAttemptWithOutdatedDataVersionError, TaxonomicClassification.UpdateAttemptWithOutdatedDataVersionError),
            (CoreOutcomeMessages.Unauthorized, TaxonomicClassification.Unauthorized),
            (CoreOutcomeMessages.Forbidden, TaxonomicClassification.Forbidden),
            (CoreOutcomeMessages.Exception, TaxonomicClassification.UnexpectedError),
        };

        foreach (var (message, expectedTaxonomy) in allCore)
        {
            Assert.Equal(expectedTaxonomy.TaxonomyPath, message.TaxonomyPath);
            Assert.Equal("core", message.BoundedContext);
            Assert.StartsWith(
                $"{CanonicalConfiguration.OrganizationPrefix}/{expectedTaxonomy.TaxonomyPath}/core/",
                message.Canonical,
                StringComparison.Ordinal);
        }

        Assert.Equal(allCore.Length, allCore.Select(x => x.Item1.Canonical).Distinct().Count());
    }

    [Fact]
    public void ValueEquality_AndJsonRoundTrip_PreserveAllProperties()
    {
        var options = new JsonSerializerOptions(JsonSerializerDefaults.Web);
        var original = OutcomeMessage.From(
            TaxonomicClassification.Forbidden,
            "Cannot approve own payslip",
            "payroll",
            "SelfApprovalForbidden");

        var json = JsonSerializer.Serialize(original, options);
        var deserialized = JsonSerializer.Deserialize<OutcomeMessage>(json, options);

        Assert.NotNull(deserialized);
        Assert.Equal(original, deserialized);
        Assert.True(original == deserialized);
        Assert.Equal(original.GetHashCode(), deserialized.GetHashCode());
        Assert.Equal("payroll", deserialized.BoundedContext);
    }
}
