using System.Text.Json;
using Domain.Payroll.Services;
using Domain.Payroll.Tests.TestSupport;
using TaxonomicNotification;
using TaxonomicNotification.Content;
using Xunit;

namespace Domain.Payroll.Tests.Services;

/// <summary>
/// Demonstrates how canonical identity enables assertion patterns
/// that are robust to text changes and translation.
///
/// Instead of:
///   Assert.Equal("com.company/payroll/error/record-not-found/employee-not-found", response.Message.Canonical);
///
/// Tests compare against the shared OutcomeMessages declaration:
///   Assert.Equal(OutcomeMessages.EmployeeNotFound.Canonical, response.Message.Canonical);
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
        Assert.Equal(OutcomeMessages.EmployeeNotFound.Canonical, response!.Message.Canonical);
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
        Assert.Equal(OutcomeMessages.DuplicatePayslip.Canonical, response!.Message.Canonical);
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
        Assert.Equal(OutcomeMessages.PayslipProcessed.Canonical, response.Message.Canonical);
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
            m => m.Canonical == OutcomeMessages.SalaryBelowMinimumWage.Canonical);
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

        Assert.Equal(OutcomeMessages.EmployeeNotFound.Canonical, response!.Message.Canonical);
    }

    // --- Field-attributed outcomes & Forbidden ---

    [Fact]
    public async Task ProcessPayslipAsync_WhenPayPeriodEndBeforeStart_ReturnsFieldValidationError()
    {
        var (success, response) = await _service.ProcessPayslipAsync(
            Guid.NewGuid(),
            new DateOnly(2025, 2, 1),
            new DateOnly(2025, 1, 15));

        Assert.False(success);
        Assert.NotNull(response);
        Assert.Equal(CoreOutcomeMessages.ValidationError.Canonical, response.Message.Canonical);
        var field = Assert.Single(response.FieldMessages);
        Assert.Equal("payPeriodEnd", field.FieldId);
        Assert.Equal(OutcomeMessages.PayPeriodEndBeforeStart, field.Message);
        Assert.Contains(response.SecondaryMessages, m => m == OutcomeMessages.PayPeriodEndBeforeStart);
    }

    [Fact]
    public async Task ProcessPayslipAsync_WhenSalaryBelowMinimum_IncludesFieldAttributedWarning()
    {
        var employeeId = await _service.CreateEmployeeAsync("Test", "Dev", salary: 20000m);

        var (success, response) = await _service.ProcessPayslipAsync(
            employeeId,
            new DateOnly(2025, 1, 1),
            new DateOnly(2025, 1, 31));

        Assert.True(success);
        Assert.NotNull(response);
        var field = Assert.Single(response.FieldMessages);
        Assert.Equal("salary", field.FieldId);
        Assert.Equal(OutcomeMessages.SalaryBelowMinimumWage, field.Message);
    }

    [Fact]
    public async Task ApprovePayslipAsync_WhenCallerIsNotManager_ReturnsForbiddenWithMetadata()
    {
        var (success, response) = await _service.ApprovePayslipAsync(Guid.NewGuid(), "Employee");

        Assert.False(success);
        Assert.NotNull(response);
        Assert.Equal(OutcomeMessages.PayslipApprovalForbidden, response.Message);
        Assert.True(response.TryGetContent<ForbiddenContent>(out var content));
        Assert.Equal("payslip", content.Resource);
        Assert.Equal("approve", content.Action);
        Assert.Equal("payroll:approve", content.RequiredPermission);
    }

    [Fact]
    public async Task HttpClientDeserialization_RoundTripsOutcomeEnvelopeAndTypedContent()
    {
        var missingId = Guid.NewGuid();
        var (_, response) = await _service.ProcessPayslipAsync(
            missingId,
            new DateOnly(2025, 1, 1),
            new DateOnly(2025, 1, 31));

        var webOptions = new JsonSerializerOptions(JsonSerializerDefaults.Web);
        var wireJson = JsonSerializer.Serialize(response!, webOptions);
        var deserialized = JsonSerializer.Deserialize<OutcomeEnvelope>(wireJson, webOptions);

        Assert.NotNull(deserialized);
        Assert.Equal(OutcomeMessages.EmployeeNotFound, deserialized.Message);
        Assert.True(deserialized.TryGetContent<RecordNotFoundContent>(out var content));
        Assert.Equal("employee", content.RecordType);
        Assert.Equal(missingId.ToString(), content.RecordId);
    }
}
