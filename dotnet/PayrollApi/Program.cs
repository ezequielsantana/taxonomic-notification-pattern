using Domain.Payroll.Controllers.Extensions;
using Domain.Payroll.Extensions;
using TaxonomicNotification.AspNetCore.Extensions;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddPayrollControllers();
builder.Services.AddPayrollServices(builder.Configuration);

var app = builder.Build();

app.UseBusinessResponseLogging();
app.MapControllers();

app.Run();
