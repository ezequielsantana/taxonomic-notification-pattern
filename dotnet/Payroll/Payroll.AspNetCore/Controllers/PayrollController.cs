using Domain.Payroll.Services;
using Microsoft.AspNetCore.Mvc;
using TaxonomicNotification.AspNetCore.Extensions;

namespace Domain.Payroll.Controllers;

[ApiController]
[Route("api/payroll")]
public class PayrollController : ControllerBase
{
    private readonly IPayrollService _payrollService;

    public PayrollController(IPayrollService payrollService)
    {
        _payrollService = payrollService;
    }

    [HttpPost("employees")]
    public async Task<IActionResult> CreateEmployee(
        [FromBody] CreateEmployeeRequest request,
        CancellationToken cancellationToken)
    {
        var employeeId = await _payrollService.CreateEmployeeAsync(
            request.Name,
            request.Position,
            request.Salary,
            cancellationToken);

        return CreatedAtAction(nameof(CreateEmployee), new { id = employeeId }, new { id = employeeId });
    }

    [HttpPost("employees/{employeeId:guid}/payslips")]
    public async Task<IActionResult> ProcessPayslip(
        Guid employeeId,
        [FromBody] ProcessPayslipRequest request,
        CancellationToken cancellationToken)
    {
        var (success, response) = await _payrollService.ProcessPayslipAsync(
            employeeId,
            request.PayPeriodStart,
            request.PayPeriodEnd,
            cancellationToken);

        if (response is not null)
        {
            return this.ToActionResult(response);
        }

        return success ? Ok() : UnprocessableEntity();
    }

    [HttpPost("payslips/{payslipId:guid}/approve")]
    public async Task<IActionResult> ApprovePayslip(
        Guid payslipId,
        [FromHeader(Name = "X-Caller-Role")] string? callerRole,
        CancellationToken cancellationToken)
    {
        var (success, response) = await _payrollService.ApprovePayslipAsync(
            payslipId,
            callerRole ?? string.Empty,
            cancellationToken);

        if (response is not null)
        {
            return this.ToActionResult(response);
        }

        return success ? Ok() : UnprocessableEntity();
    }

    public sealed record CreateEmployeeRequest(string Name, string Position, decimal Salary);

    public sealed record ProcessPayslipRequest(DateOnly PayPeriodStart, DateOnly PayPeriodEnd);
}
