using Domain.Payroll.DataAccess;
using Microsoft.EntityFrameworkCore;

namespace Domain.Payroll.Tests.TestSupport;

internal static class PayrollDbContextFactory
{
    internal static PayrollDbContext Create()
    {
        var options = new DbContextOptionsBuilder<PayrollDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        return new PayrollDbContext(options);
    }
}
