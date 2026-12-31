using TaxonomicNotification;

namespace Domain.Payroll;

public static class OutcomeMessages
{
    public const string BoundedContext = "payroll";

    public static readonly OutcomeMessage EmployeeNotFound = OutcomeMessage.From(
        TaxonomicClassification.RecordNotFound,
        "Employee not found",
        BoundedContext,
        nameof(EmployeeNotFound));

    public static readonly OutcomeMessage PayslipNotFound = OutcomeMessage.From(
        TaxonomicClassification.RecordNotFound,
        "Payslip not found",
        BoundedContext,
        nameof(PayslipNotFound));

    public static readonly OutcomeMessage PayPeriodAlreadyClosed = OutcomeMessage.From(
        TaxonomicClassification.ValidationError,
        "The pay period has already been closed and cannot accept new payslips",
        BoundedContext,
        nameof(PayPeriodAlreadyClosed));

    public static readonly OutcomeMessage PayPeriodEndBeforeStart = OutcomeMessage.From(
        TaxonomicClassification.ValidationError,
        "The pay period end date must be on or after the start date",
        BoundedContext,
        nameof(PayPeriodEndBeforeStart));

    public static readonly OutcomeMessage DuplicatePayslip = OutcomeMessage.From(
        TaxonomicClassification.ValidationError,
        "A payslip already exists for this employee in the specified pay period",
        BoundedContext,
        nameof(DuplicatePayslip));

    public static readonly OutcomeMessage PayslipApprovalForbidden = OutcomeMessage.From(
        TaxonomicClassification.Forbidden,
        "Only payroll managers can approve payslips",
        BoundedContext,
        nameof(PayslipApprovalForbidden));

    public static readonly OutcomeMessage SalaryBelowMinimumWage = OutcomeMessage.From(
        TaxonomicClassification.Warning,
        "The employee's salary is below the minimum wage threshold",
        BoundedContext,
        nameof(SalaryBelowMinimumWage));

    public static readonly OutcomeMessage PayslipProcessed = OutcomeMessage.From(
        TaxonomicClassification.Success,
        "Payslip processed successfully",
        BoundedContext,
        nameof(PayslipProcessed));
}
