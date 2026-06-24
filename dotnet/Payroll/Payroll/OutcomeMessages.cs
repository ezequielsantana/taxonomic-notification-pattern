using TaxonomicNotification;

namespace Domain.Payroll;

public static class OutcomeMessages
{
	public static readonly OutcomeMessage EmployeeNotFound = OutcomeMessage.From(
		TaxonomicClassification.RecordNotFound,
		"Employee not found",
		"payroll",
		nameof(EmployeeNotFound),
		true
	);

	public static readonly OutcomeMessage PayslipNotFound = OutcomeMessage.From(
		TaxonomicClassification.RecordNotFound,
		"Payslip not found",
		"payroll",
		nameof(PayslipNotFound),
		true
	);

	public static readonly OutcomeMessage PayPeriodAlreadyClosed = OutcomeMessage.From(
		TaxonomicClassification.ValidationError,
		"The pay period has already been closed and cannot accept new payslips",
		"payroll",
		nameof(PayPeriodAlreadyClosed),
		true
	);

	public static readonly OutcomeMessage DuplicatePayslip = OutcomeMessage.From(
		TaxonomicClassification.ValidationError,
		"A payslip already exists for this employee in the specified pay period",
		"payroll",
		nameof(DuplicatePayslip),
		true
	);

	public static readonly OutcomeMessage SalaryBelowMinimumWage = OutcomeMessage.From(
		TaxonomicClassification.Warning,
		"The employee's salary is below the minimum wage threshold",
		"payroll",
		nameof(SalaryBelowMinimumWage),
		true
	);

	public static readonly OutcomeMessage PayslipProcessed = OutcomeMessage.From(
		TaxonomicClassification.Success,
		"Payslip processed successfully",
		"payroll",
		nameof(PayslipProcessed),
		true
	);
}
