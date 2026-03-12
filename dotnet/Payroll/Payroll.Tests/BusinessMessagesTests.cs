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
public class BusinessMessagesTests
{
    // --- Taxonomy classification ---

    [Fact]
    public void EmployeeNotFound_Taxonomy_IsRecordNotFound()
    {
        Assert.True(
            TaxonomicClassification.RecordNotFound.IsOrDescendantOf(
                BusinessMessages.EmployeeNotFound.TaxonomyPath));
    }

    [Fact]
    public void PayslipNotFound_Taxonomy_IsRecordNotFound()
    {
        Assert.True(
            TaxonomicClassification.RecordNotFound.IsOrDescendantOf(
                BusinessMessages.PayslipNotFound.TaxonomyPath));
    }

    [Fact]
    public void PayPeriodAlreadyClosed_Taxonomy_IsValidationError()
    {
        Assert.True(
            TaxonomicClassification.ValidationError.IsOrDescendantOf(
                BusinessMessages.PayPeriodAlreadyClosed.TaxonomyPath));
    }

    [Fact]
    public void DuplicatePayslip_Taxonomy_IsValidationError()
    {
        Assert.True(
            TaxonomicClassification.ValidationError.IsOrDescendantOf(
                BusinessMessages.DuplicatePayslip.TaxonomyPath));
    }

    [Fact]
    public void SalaryBelowMinimumWage_Taxonomy_IsWarning()
    {
        Assert.True(
            TaxonomicClassification.Warning.IsOrDescendantOf(
                BusinessMessages.SalaryBelowMinimumWage.TaxonomyPath));
    }

    [Fact]
    public void PayslipProcessed_Taxonomy_IsSuccess()
    {
        Assert.True(
            TaxonomicClassification.Success.IsOrDescendantOf(
                BusinessMessages.PayslipProcessed.TaxonomyPath));
    }

    // --- Canonical identity uniqueness ---

    [Fact]
    public void AllMessages_HaveDistinctCanonicals()
    {
        var canonicals = new[]
        {
            BusinessMessages.EmployeeNotFound.Canonical,
            BusinessMessages.PayslipNotFound.Canonical,
            BusinessMessages.PayPeriodAlreadyClosed.Canonical,
            BusinessMessages.DuplicatePayslip.Canonical,
            BusinessMessages.SalaryBelowMinimumWage.Canonical,
            BusinessMessages.PayslipProcessed.Canonical,
        };

        Assert.Equal(canonicals.Length, canonicals.Distinct().Count());
    }
}
