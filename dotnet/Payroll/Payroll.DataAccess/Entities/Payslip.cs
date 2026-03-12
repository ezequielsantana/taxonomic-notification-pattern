namespace Domain.Payroll.DataAccess.Entities;

public class Payslip
{
    public Guid Id { get; set; }

    public Guid EmployeeId { get; set; }

    public DateOnly PayPeriodStart { get; set; }

    public DateOnly PayPeriodEnd { get; set; }

    public decimal Amount { get; set; }

    public DateTime ProcessedAt { get; set; }

    public Employee Employee { get; set; } = null!;
}
