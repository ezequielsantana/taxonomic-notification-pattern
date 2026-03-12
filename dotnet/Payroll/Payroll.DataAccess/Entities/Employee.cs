namespace Domain.Payroll.DataAccess.Entities;

public class Employee
{
    public Guid Id { get; set; }

    public string Name { get; set; } = string.Empty;

    public string Position { get; set; } = string.Empty;

    public decimal Salary { get; set; }

    public DateTime CreatedAt { get; set; }
}
