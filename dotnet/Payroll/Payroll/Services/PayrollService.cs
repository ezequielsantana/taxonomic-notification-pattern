using System.Diagnostics.CodeAnalysis;
using Domain.Payroll.DataAccess;
using Domain.Payroll.DataAccess.Entities;
using Microsoft.EntityFrameworkCore;
using TaxonomicNotification;
using TaxonomicNotification.Content;

namespace Domain.Payroll.Services;

public class PayrollService : IPayrollService
{
    private readonly PayrollDbContext _dbContext;

    private const decimal MinimumWageThreshold = 30000m;

    public PayrollService(PayrollDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<Guid> CreateEmployeeAsync(
        string name,
        string position,
        decimal salary,
        CancellationToken cancellationToken = default)
    {
        var employee = new Employee
        {
            Id = Guid.NewGuid(),
            Name = name,
            Position = position,
            Salary = salary,
            CreatedAt = DateTime.UtcNow
        };

        await _dbContext.Employees.AddAsync(employee, cancellationToken);
        await _dbContext.SaveChangesAsync(cancellationToken);

        return employee.Id;
    }

    public async Task<(bool Success, OutcomeEnvelope? Response)> ProcessPayslipAsync(
        Guid employeeId,
        DateOnly payPeriodStart,
        DateOnly payPeriodEnd,
        CancellationToken cancellationToken = default)
    {
        if (payPeriodEnd < payPeriodStart)
        {
            return (false, OutcomeEnvelope.WithFieldMessages(
            [
                new FieldMessage("payPeriodEnd", OutcomeMessages.PayPeriodEndBeforeStart),
            ]));
        }

        var employee = await _dbContext.Employees
            .FirstOrDefaultAsync(e => e.Id == employeeId, cancellationToken);

        if (employee is null)
        {
            return (false, OutcomeEnvelope.RecordNotFound(
                OutcomeMessages.EmployeeNotFound,
                "employee",
                employeeId));
        }

        var duplicateExists = await _dbContext.Payslips
            .AnyAsync(p => p.EmployeeId == employeeId
                && p.PayPeriodStart == payPeriodStart
                && p.PayPeriodEnd == payPeriodEnd,
                cancellationToken);

        if (duplicateExists)
        {
            return (false, OutcomeEnvelope.From(OutcomeMessages.DuplicatePayslip));
        }

        var fieldWarnings = new List<FieldMessage>();

        if (employee.Salary < MinimumWageThreshold)
        {
            fieldWarnings.Add(new FieldMessage("salary", OutcomeMessages.SalaryBelowMinimumWage));
        }

        var payslip = new Payslip
        {
            Id = Guid.NewGuid(),
            EmployeeId = employeeId,
            PayPeriodStart = payPeriodStart,
            PayPeriodEnd = payPeriodEnd,
            Amount = employee.Salary / 12,
            ProcessedAt = DateTime.UtcNow
        };

        await _dbContext.Payslips.AddAsync(payslip, cancellationToken);
        await _dbContext.SaveChangesAsync(cancellationToken);

        return (true, fieldWarnings.Count > 0
            ? OutcomeEnvelope.WithFieldMessages(OutcomeMessages.PayslipProcessed, fieldWarnings)
            : null);
    }

    public bool TryProcessPayslip(
        Guid employeeId,
        DateOnly payPeriodStart,
        DateOnly payPeriodEnd,
        [NotNullWhen(false)] out OutcomeEnvelope? outcomeEnvelope)
    {
        if (payPeriodEnd < payPeriodStart)
        {
            outcomeEnvelope = OutcomeEnvelope.WithFieldMessages(
            [
                new FieldMessage("payPeriodEnd", OutcomeMessages.PayPeriodEndBeforeStart),
            ]);
            return false;
        }

        var employee = _dbContext.Employees.FirstOrDefault(e => e.Id == employeeId);

        if (employee is null)
        {
            outcomeEnvelope = OutcomeEnvelope.RecordNotFound(
                OutcomeMessages.EmployeeNotFound, "employee", employeeId);
            return false;
        }

        var duplicateExists = _dbContext.Payslips
            .Any(p => p.EmployeeId == employeeId
                && p.PayPeriodStart == payPeriodStart
                && p.PayPeriodEnd == payPeriodEnd);

        if (duplicateExists)
        {
            outcomeEnvelope = OutcomeEnvelope.From(OutcomeMessages.DuplicatePayslip);
            return false;
        }

        var payslip = new Payslip
        {
            Id = Guid.NewGuid(),
            EmployeeId = employeeId,
            PayPeriodStart = payPeriodStart,
            PayPeriodEnd = payPeriodEnd,
            Amount = employee.Salary / 12,
            ProcessedAt = DateTime.UtcNow
        };

        _dbContext.Payslips.Add(payslip);
        _dbContext.SaveChanges();

        outcomeEnvelope = null;
        return true;
    }

    public async Task<(bool Success, OutcomeEnvelope? Response)> ApprovePayslipAsync(
        Guid payslipId,
        string callerRole,
        CancellationToken cancellationToken = default)
    {
        if (!string.Equals(callerRole, "PayrollManager", StringComparison.OrdinalIgnoreCase))
        {
            return (false, OutcomeEnvelope.Forbidden(
                OutcomeMessages.PayslipApprovalForbidden,
                resource: "payslip",
                action: "approve",
                requiredPermission: "payroll:approve"));
        }

        var payslipExists = await _dbContext.Payslips
            .AnyAsync(p => p.Id == payslipId, cancellationToken);

        if (!payslipExists)
        {
            return (false, OutcomeEnvelope.RecordNotFound(
                OutcomeMessages.PayslipNotFound,
                "payslip",
                payslipId));
        }

        return (true, null);
    }
}
