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

    // --- Canonical identity uniqueness ---

    [Fact]
    public void AllMessages_HaveDistinctCanonicals()
    {
        var canonicals = new[]
        {
            OutcomeMessages.EmployeeNotFound.Canonical,
            OutcomeMessages.PayslipNotFound.Canonical,
            OutcomeMessages.PayPeriodAlreadyClosed.Canonical,
            OutcomeMessages.DuplicatePayslip.Canonical,
            OutcomeMessages.SalaryBelowMinimumWage.Canonical,
            OutcomeMessages.PayslipProcessed.Canonical,
        };

        Assert.Equal(canonicals.Length, canonicals.Distinct().Count());
    }
}
