using System.Diagnostics.CodeAnalysis;
using TaxonomicNotification;

namespace Domain.Payroll.Services;

public interface IPayrollService
{
    Task<Guid> CreateEmployeeAsync(
        string name,
        string position,
        decimal salary,
        CancellationToken cancellationToken = default);

    Task<(bool Success, OutcomeEnvelope? Response)> ProcessPayslipAsync(
        Guid employeeId,
        DateOnly payPeriodStart,
        DateOnly payPeriodEnd,
        CancellationToken cancellationToken = default);

    bool TryProcessPayslip(
        Guid employeeId,
        DateOnly payPeriodStart,
        DateOnly payPeriodEnd,
        [NotNullWhen(false)] out OutcomeEnvelope? outcomeEnvelope);

    Task<(bool Success, OutcomeEnvelope? Response)> ApprovePayslipAsync(
        Guid payslipId,
        string callerRole,
        CancellationToken cancellationToken = default);
}
