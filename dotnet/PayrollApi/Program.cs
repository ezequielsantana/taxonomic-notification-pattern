using Domain.Payroll.Controllers;
using Domain.Payroll.Controllers.Extensions;
using Domain.Payroll.Extensions;
using Domain.Payroll.Services;
using TaxonomicNotification.AspNetCore.Extensions;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddTaxonomicNotification();
builder.Services.AddPayrollControllers();
builder.Services.AddPayrollServices(builder.Configuration);

var app = builder.Build();

app.UseOutcomeEnvelopeLogging();
app.MapControllers();

// Minimal API parity example using OutcomeEnvelope.ToResult()
app.MapPost(
    "/api/minimal/payroll/employees/{employeeId:guid}/payslips",
    async (
        Guid employeeId,
        PayrollController.ProcessPayslipRequest request,
        IPayrollService payrollService,
        CancellationToken cancellationToken) =>
    {
        var (success, response) = await payrollService.ProcessPayslipAsync(
            employeeId,
            request.PayPeriodStart,
            request.PayPeriodEnd,
            cancellationToken);

        if (response is not null)
        {
            return response.ToResult();
        }

        return success ? Results.Ok() : Results.UnprocessableEntity();
    });

app.Run();
