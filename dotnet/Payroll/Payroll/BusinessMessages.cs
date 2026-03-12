using TaxonomicNotification;

namespace Domain.Payroll;

public static class BusinessMessages
{
	public static readonly BusinessMessage EmployeeNotFound = BusinessMessage.From(
		TaxonomicClassification.RecordNotFound,
		"Employee not found",
		"payroll",
		nameof(EmployeeNotFound),
		true
	);

	public static readonly BusinessMessage PayslipNotFound = BusinessMessage.From(
		TaxonomicClassification.RecordNotFound,
		"Payslip not found",
		"payroll",
		nameof(PayslipNotFound),
		true
	);

	public static readonly BusinessMessage PayPeriodAlreadyClosed = BusinessMessage.From(
		TaxonomicClassification.ValidationError,
		"The pay period has already been closed and cannot accept new payslips",
		"payroll",
		nameof(PayPeriodAlreadyClosed),
		true
	);

	public static readonly BusinessMessage DuplicatePayslip = BusinessMessage.From(
		TaxonomicClassification.ValidationError,
		"A payslip already exists for this employee in the specified pay period",
		"payroll",
		nameof(DuplicatePayslip),
		true
	);

	public static readonly BusinessMessage SalaryBelowMinimumWage = BusinessMessage.From(
		TaxonomicClassification.Warning,
		"The employee's salary is below the minimum wage threshold",
		"payroll",
		nameof(SalaryBelowMinimumWage),
		true
	);

	public static readonly BusinessMessage PayslipProcessed = BusinessMessage.From(
		TaxonomicClassification.Success,
		"Payslip processed successfully",
		"payroll",
		nameof(PayslipProcessed),
		true
	);
}
