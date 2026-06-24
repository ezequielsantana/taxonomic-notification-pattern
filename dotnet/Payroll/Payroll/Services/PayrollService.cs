using System.Diagnostics.CodeAnalysis;
using Domain.Payroll.DataAccess;
using Domain.Payroll.DataAccess.Entities;
using Microsoft.EntityFrameworkCore;
using TaxonomicNotification;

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

        var secondaryMessages = new List<OutcomeMessage>();

        if (employee.Salary < MinimumWageThreshold)
        {
            secondaryMessages.Add(OutcomeMessages.SalaryBelowMinimumWage);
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

        return (true, secondaryMessages.Count > 0
            ? OutcomeEnvelope.From(OutcomeMessages.PayslipProcessed, secondaryMessages)
            : null);
    }

    public bool TryProcessPayslip(
        Guid employeeId,
        DateOnly payPeriodStart,
        DateOnly payPeriodEnd,
        [NotNullWhen(false)] out OutcomeEnvelope? outcomeEnvelope)
    {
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
}
