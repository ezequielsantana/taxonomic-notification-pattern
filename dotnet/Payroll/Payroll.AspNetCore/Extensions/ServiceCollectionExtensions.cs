using Microsoft.Extensions.DependencyInjection;

namespace Domain.Payroll.Controllers.Extensions;

public static class ServiceCollectionExtensions
{
    public static IMvcBuilder AddPayrollControllers(this IServiceCollection services)
    {
        return services.AddControllers()
            .AddApplicationPart(typeof(ServiceCollectionExtensions).Assembly);
    }
}
