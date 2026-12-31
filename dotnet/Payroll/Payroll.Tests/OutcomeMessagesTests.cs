using TaxonomicNotification;
using Xunit;

namespace Domain.Payroll.Tests;

/// <summary>
/// Demonstrates how canonical identity enables meaningful test assertions
/// without hardcoding classification strings.
///
/// Rather than asserting raw literals like "error/record-not-found",
/// tests derive expectations from the shared taxonomy objects — so assertions stay valid
/// even if a taxonomy segment changes in one place.
/// </summary>
public class OutcomeMessagesTests
{
    // --- Taxonomy classification ---

    [Fact]
    public void EmployeeNotFound_Taxonomy_IsRecordNotFound()
    {
        Assert.True(
            TaxonomicClassification.RecordNotFound.IsOrDescendantOf(
                OutcomeMessages.EmployeeNotFound.TaxonomyPath));
    }

    [Fact]
    public void PayslipNotFound_Taxonomy_IsRecordNotFound()
    {
        Assert.True(
            TaxonomicClassification.RecordNotFound.IsOrDescendantOf(
                OutcomeMessages.PayslipNotFound.TaxonomyPath));
    }

    [Fact]
    public void PayPeriodAlreadyClosed_Taxonomy_IsValidationError()
    {
        Assert.True(
            TaxonomicClassification.ValidationError.IsOrDescendantOf(
                OutcomeMessages.PayPeriodAlreadyClosed.TaxonomyPath));
    }

    [Fact]
    public void DuplicatePayslip_Taxonomy_IsValidationError()
    {
        Assert.True(
            TaxonomicClassification.ValidationError.IsOrDescendantOf(
                OutcomeMessages.DuplicatePayslip.TaxonomyPath));
    }

    [Fact]
    public void SalaryBelowMinimumWage_Taxonomy_IsWarning()
    {
        Assert.True(
            TaxonomicClassification.Warning.IsOrDescendantOf(
                OutcomeMessages.SalaryBelowMinimumWage.TaxonomyPath));
    }

    [Fact]
    public void PayslipProcessed_Taxonomy_IsSuccess()
    {
        Assert.True(
            TaxonomicClassification.Success.IsOrDescendantOf(
                OutcomeMessages.PayslipProcessed.TaxonomyPath));
    }

    [Fact]
    public void PayPeriodEndBeforeStart_Taxonomy_IsValidationError()
    {
        Assert.True(
            TaxonomicClassification.ValidationError.IsOrDescendantOf(
                OutcomeMessages.PayPeriodEndBeforeStart.TaxonomyPath));
    }

    [Fact]
    public void PayslipApprovalForbidden_Taxonomy_IsForbidden()
    {
        Assert.True(
            TaxonomicClassification.Forbidden.IsOrDescendantOf(
                OutcomeMessages.PayslipApprovalForbidden.TaxonomyPath));
    }

    // --- Canonical identity uniqueness & bounded context ---

    [Fact]
    public void AllMessages_HaveDistinctTaxonomyFirstCanonicals_AndPayrollBoundedContext()
    {
        var messages = new[]
        {
            OutcomeMessages.EmployeeNotFound,
            OutcomeMessages.PayslipNotFound,
            OutcomeMessages.PayPeriodAlreadyClosed,
            OutcomeMessages.PayPeriodEndBeforeStart,
            OutcomeMessages.DuplicatePayslip,
            OutcomeMessages.PayslipApprovalForbidden,
            OutcomeMessages.SalaryBelowMinimumWage,
            OutcomeMessages.PayslipProcessed,
        };

        Assert.Equal(messages.Length, messages.Select(m => m.Canonical).Distinct().Count());
        Assert.All(messages, m =>
        {
            Assert.Equal(OutcomeMessages.BoundedContext, m.BoundedContext);
            Assert.StartsWith(
                $"{CanonicalConfiguration.OrganizationPrefix}/{m.TaxonomyPath}/{OutcomeMessages.BoundedContext}/",
                m.Canonical,
                StringComparison.Ordinal);
        });
    }
}
