using Domain.Payroll.DataAccess;
using Domain.Payroll.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Domain.Payroll.Extensions;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddPayrollServices(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddDbContext<PayrollDbContext>(options =>
        {
            options.UseSqlServer(configuration.GetConnectionString("PayrollDb"));
        });

        services.AddScoped<IPayrollService, PayrollService>();

        return services;
    }
}
