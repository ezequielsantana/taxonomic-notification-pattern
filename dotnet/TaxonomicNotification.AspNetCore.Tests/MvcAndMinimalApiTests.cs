using System.Text.Json;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Hosting;
using TaxonomicNotification.AspNetCore.Extensions;
using TaxonomicNotification.Content;
using Xunit;

namespace TaxonomicNotification.AspNetCore.Tests;

public class MvcAndMinimalApiTests
{
    private sealed class TestController : ControllerBase;

    private sealed class StubHostEnvironment(string environmentName) : IHostEnvironment
    {
        public string EnvironmentName { get; set; } = environmentName;
        public string ApplicationName { get; set; } = "TestApp";
        public string ContentRootPath { get; set; } = string.Empty;
        public IFileProvider ContentRootFileProvider { get; set; } = new NullFileProvider();
    }

    [Fact]
    public void ToActionResult_WithNullHttpContext_DoesNotThrow_AndFailsClosed()
    {
        var controller = new TestController();
        var envelope = OutcomeEnvelope.Exception(new InvalidOperationException("Secret"));

        var actionResult = controller.ToActionResult(envelope);

        var objectResult = Assert.IsType<ObjectResult>(actionResult);
        Assert.Equal(StatusCodes.Status500InternalServerError, objectResult.StatusCode);

        var wireEnvelope = Assert.IsType<OutcomeEnvelope>(objectResult.Value);
        Assert.Null(wireEnvelope.Content);
        Assert.NotNull(envelope.Content);
    }

    [Fact]
    public void ToActionResult_AutoResolvesHttpContextServices_AndStashesPreRedactionEnvelope()
    {
        var services = new ServiceCollection();
        services.AddSingleton<IHostEnvironment>(new StubHostEnvironment(Environments.Production));
        services.AddTaxonomicNotification();
        var sp = services.BuildServiceProvider();

        var httpContext = new DefaultHttpContext { RequestServices = sp };
        var controller = new TestController
        {
            ControllerContext = new ControllerContext { HttpContext = httpContext },
        };

        var envelope = OutcomeEnvelope.Exception(new InvalidOperationException("DB password"));
        var objectResult = Assert.IsType<ObjectResult>(controller.ToActionResult(envelope));

        Assert.Equal(StatusCodes.Status500InternalServerError, objectResult.StatusCode);
        var wireEnvelope = Assert.IsType<OutcomeEnvelope>(objectResult.Value);
        Assert.Null(wireEnvelope.Content);

        // Stashed envelope retains unredacted exception content for logging middleware
        Assert.True(httpContext.TryGetOutcomeEnvelope(out var stashed));
        Assert.Same(envelope, stashed);
        Assert.True(stashed.TryGetContent<ExceptionContent>(out var ex));
        Assert.Equal("DB password", ex.ExceptionMessage);
    }

    [Fact]
    public async Task ToResult_MinimalApi_WritesMappedStatusCode_RedactsInProduction_AndRoundTripsJson()
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddSingleton<IHostEnvironment>(new StubHostEnvironment(Environments.Production));
        services.AddTaxonomicNotification();
        var sp = services.BuildServiceProvider();

        var httpContext = new DefaultHttpContext { RequestServices = sp };
        using var responseStream = new MemoryStream();
        httpContext.Response.Body = responseStream;

        var forbidden = OutcomeEnvelope.Forbidden(resource: "payslip", action: "approve", requiredPermission: "payroll:approve");
        await forbidden.ToResult().ExecuteAsync(httpContext);

        Assert.Equal(StatusCodes.Status403Forbidden, httpContext.Response.StatusCode);

        responseStream.Position = 0;
        var webOptions = new JsonSerializerOptions(JsonSerializerDefaults.Web);
        var deserialized = await JsonSerializer.DeserializeAsync<OutcomeEnvelope>(responseStream, webOptions);

        Assert.NotNull(deserialized);
        Assert.Equal(CoreOutcomeMessages.Forbidden, deserialized.Message);
        Assert.True(deserialized.TryGetContent<ForbiddenContent>(out var content));
        Assert.Equal("payslip", content.Resource);
        Assert.Equal("approve", content.Action);
        Assert.Equal("payroll:approve", content.RequiredPermission);
    }

    [Fact]
    public async Task ToResult_MinimalApi_ExceptionInProduction_RedactsWireBody_ButStashesUnredactedEnvelope()
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddSingleton<IHostEnvironment>(new StubHostEnvironment(Environments.Production));
        services.AddTaxonomicNotification();
        var sp = services.BuildServiceProvider();

        var httpContext = new DefaultHttpContext { RequestServices = sp };
        using var responseStream = new MemoryStream();
        httpContext.Response.Body = responseStream;

        var original = OutcomeEnvelope.Exception(new InvalidOperationException("Prod secret"));
        await original.ToResult().ExecuteAsync(httpContext);

        Assert.Equal(StatusCodes.Status500InternalServerError, httpContext.Response.StatusCode);

        responseStream.Position = 0;
        var wireEnvelope = await JsonSerializer.DeserializeAsync<OutcomeEnvelope>(
            responseStream,
            new JsonSerializerOptions(JsonSerializerDefaults.Web));

        Assert.NotNull(wireEnvelope);
        Assert.Null(wireEnvelope.Content);
        Assert.Null(wireEnvelope.ContentCanonical);

        Assert.True(httpContext.TryGetOutcomeEnvelope(out var stashed));
        Assert.True(stashed.TryGetContent<ExceptionContent>(out var ex));
        Assert.Equal("Prod secret", ex.ExceptionMessage);
    }
}
