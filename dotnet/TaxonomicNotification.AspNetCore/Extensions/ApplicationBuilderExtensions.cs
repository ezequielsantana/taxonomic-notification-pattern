using Microsoft.AspNetCore.Builder;

namespace TaxonomicNotification.AspNetCore.Extensions;

public static class ApplicationBuilderExtensions
{
    /// <summary>
    /// Adds middleware that enriches structured logs with taxonomy metadata
    /// from BusinessResponse payloads in the response body.
    /// </summary>
    public static IApplicationBuilder UseBusinessResponseLogging(this IApplicationBuilder app)
    {
        return app.UseMiddleware<BusinessResponseLoggingMiddleware>();
    }
}
