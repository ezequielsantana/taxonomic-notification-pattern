using Domain.Payroll.Services;
using Domain.Payroll.Tests.TestSupport;
using TaxonomicNotification;
using Xunit;

namespace Domain.Payroll.Tests.Services;

/// <summary>
/// Demonstrates how canonical identity enables assertion patterns
/// that are robust to text changes and translation.
///
/// Instead of:
///   Assert.Equal("com.company/payroll/error/record-not-found/employee-not-found", response.Message.Canonical);
///
/// Tests compare against the shared BusinessMessages declaration:
///   Assert.Equal(BusinessMessages.EmployeeNotFound.Canonical, response.Message.Canonical);
///
/// This means a rename or re-canonical of a message is caught at compile time,
/// and assertions remain accurate without touching test code.
/// </summary>
public class PayrollServiceTests
{
    private readonly PayrollService _service;

    public PayrollServiceTests()
    {
        var dbContext = PayrollDbContextFactory.Create();
        _service = new PayrollService(dbContext);
    }

    // --- ProcessPayslipAsync ---

    [Fact]
    public async Task ProcessPayslipAsync_WhenEmployeeDoesNotExist_ReturnsFalse()
    {
        var (success, _) = await _service.ProcessPayslipAsync(
            Guid.NewGuid(),
            new DateOnly(2025, 1, 1),
            new DateOnly(2025, 1, 31));

        Assert.False(success);
    }

    [Fact]
    public async Task ProcessPayslipAsync_WhenEmployeeDoesNotExist_MessageMatchesEmployeeNotFound()
    {
        var (_, response) = await _service.ProcessPayslipAsync(
            Guid.NewGuid(),
            new DateOnly(2025, 1, 1),
            new DateOnly(2025, 1, 31));

        // Canonical identity: compare against the shared declaration, not a raw string.
        Assert.Equal(BusinessMessages.EmployeeNotFound.Canonical, response!.Message.Canonical);
    }

    [Fact]
    public async Task ProcessPayslipAsync_WhenEmployeeDoesNotExist_TaxonomyIsRecordNotFound()
    {
        var (_, response) = await _service.ProcessPayslipAsync(
            Guid.NewGuid(),
            new DateOnly(2025, 1, 1),
            new DateOnly(2025, 1, 31));

        // Taxonomy hierarchy: IsOrDescendantOf handles precise subtree matching.
        Assert.True(
            TaxonomicClassification.RecordNotFound.IsOrDescendantOf(
                response!.Message.TaxonomyPath));
    }

    [Fact]
    public async Task ProcessPayslipAsync_WhenPayslipAlreadyExists_MessageMatchesDuplicatePayslip()
    {
        var employeeId = await _service.CreateEmployeeAsync("Test", "Dev", salary: 50000m);
        var periodStart = new DateOnly(2025, 1, 1);
        var periodEnd = new DateOnly(2025, 1, 31);

        await _service.ProcessPayslipAsync(employeeId, periodStart, periodEnd);
        var (success, response) = await _service.ProcessPayslipAsync(employeeId, periodStart, periodEnd);

        Assert.False(success);
        Assert.Equal(BusinessMessages.DuplicatePayslip.Canonical, response!.Message.Canonical);
    }

    [Fact]
    public async Task ProcessPayslipAsync_WhenSalaryAboveMinimum_SucceedsWithNoResponse()
    {
        var employeeId = await _service.CreateEmployeeAsync("Test", "Dev", salary: 50000m);

        var (success, response) = await _service.ProcessPayslipAsync(
            employeeId,
            new DateOnly(2025, 1, 1),
            new DateOnly(2025, 1, 31));

        Assert.True(success);
        Assert.Null(response);
    }

    [Fact]
    public async Task ProcessPayslipAsync_WhenSalaryBelowMinimum_SucceedsWithPayslipProcessed()
    {
        var employeeId = await _service.CreateEmployeeAsync("Test", "Dev", salary: 20000m);

        var (success, response) = await _service.ProcessPayslipAsync(
            employeeId,
            new DateOnly(2025, 1, 1),
            new DateOnly(2025, 1, 31));

        Assert.True(success);
        Assert.NotNull(response);
        Assert.Equal(BusinessMessages.PayslipProcessed.Canonical, response.Message.Canonical);
    }

    [Fact]
    public async Task ProcessPayslipAsync_WhenSalaryBelowMinimum_IncludesSalaryWarningAsSecondary()
    {
        var employeeId = await _service.CreateEmployeeAsync("Test", "Dev", salary: 20000m);

        var (_, response) = await _service.ProcessPayslipAsync(
            employeeId,
            new DateOnly(2025, 1, 1),
            new DateOnly(2025, 1, 31));

        Assert.Contains(
            response!.SecondaryMessages,
            m => m.Canonical == BusinessMessages.SalaryBelowMinimumWage.Canonical);
    }

    // --- TryProcessPayslip ---

    [Fact]
    public void TryProcessPayslip_WhenEmployeeDoesNotExist_ReturnsFalse()
    {
        var success = _service.TryProcessPayslip(
            Guid.NewGuid(),
            new DateOnly(2025, 1, 1),
            new DateOnly(2025, 1, 31),
            out _);

        Assert.False(success);
    }

    [Fact]
    public void TryProcessPayslip_WhenEmployeeDoesNotExist_MessageMatchesEmployeeNotFound()
    {
        _service.TryProcessPayslip(
            Guid.NewGuid(),
            new DateOnly(2025, 1, 1),
            new DateOnly(2025, 1, 31),
            out var response);

        Assert.Equal(BusinessMessages.EmployeeNotFound.Canonical, response!.Message.Canonical);
    }
}
