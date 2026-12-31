using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Hosting;
using TaxonomicNotification.AspNetCore.Extensions;
using TaxonomicNotification.Content;
using Xunit;

namespace TaxonomicNotification.AspNetCore.Tests;

public class OutcomeDisclosureControlTests
{
    private sealed class StubHostEnvironment(string environmentName) : IHostEnvironment
    {
        public string EnvironmentName { get; set; } = environmentName;
        public string ApplicationName { get; set; } = "TestApp";
        public string ContentRootPath { get; set; } = string.Empty;
        public IFileProvider ContentRootFileProvider { get; set; } = new NullFileProvider();
    }

    [Theory]
    [InlineData("Production")]
    [InlineData("Staging")]
    [InlineData("UAT")]
    [InlineData("Canary")]
    [InlineData("Prod-EU")]
    public void Apply_IsFailClosed_StripsExceptionContentInNonDevelopmentEnvironments_WithoutMutatingOriginal(string envName)
    {
        var original = OutcomeEnvelope.Exception(new InvalidOperationException("Sensitive SQL details"));
        var env = new StubHostEnvironment(envName);

        var redacted = OutcomeDisclosureControl.Apply(original, env);

        Assert.NotSame(original, redacted);
        Assert.NotNull(original.Content);
        Assert.NotNull(original.ContentCanonical);
        Assert.Null(redacted.Content);
        Assert.Null(redacted.ContentCanonical);
        Assert.Equal(original.Message, redacted.Message);
    }

    [Fact]
    public void Apply_WhenHostEnvironmentIsMissing_FailsClosedWithoutThrowing()
    {
        var original = OutcomeEnvelope.Exception(new InvalidOperationException("Sensitive"));
        var emptyServices = new ServiceCollection().BuildServiceProvider();

        var redacted = OutcomeDisclosureControl.Apply(original, emptyServices);

        Assert.Null(redacted.Content);
        Assert.Null(redacted.ContentCanonical);
        Assert.NotNull(original.Content);
    }

    [Fact]
    public void Apply_InDevelopment_PreservesExceptionContent()
    {
        var original = OutcomeEnvelope.Exception(new InvalidOperationException("Debug details"));
        var env = new StubHostEnvironment(Environments.Development);

        var result = OutcomeDisclosureControl.Apply(original, env);

        Assert.Same(original, result);
        Assert.True(result.TryGetContent<ExceptionContent>(out var content));
        Assert.Equal("Debug details", content.ExceptionMessage);
    }

    [Fact]
    public void Apply_WithCustomAllowListedEnvironment_PreservesExceptionContent()
    {
        var services = new ServiceCollection();
        services.AddSingleton<IHostEnvironment>(new StubHostEnvironment("QA"));
        services.AddTaxonomicNotification(o => o.AllowExceptionDisclosureIn("QA"));
        var sp = services.BuildServiceProvider();

        var original = OutcomeEnvelope.Exception(new InvalidOperationException("QA details"));
        var result = OutcomeDisclosureControl.Apply(original, sp);

        Assert.Same(original, result);
    }

    [Fact]
    public void Apply_PreservesNonExceptionContentInProduction()
    {
        var original = OutcomeEnvelope.RecordNotFound("employee", 123);
        var env = new StubHostEnvironment(Environments.Production);

        var result = OutcomeDisclosureControl.Apply(original, env);

        Assert.Same(original, result);
        Assert.True(result.TryGetContent<RecordNotFoundContent>(out _));
    }

    [Fact]
    public void Apply_RedactsExceptionContentEvenWithCustomOrganizationCanonical()
    {
        var original = OutcomeEnvelope.From(
            CoreOutcomeMessages.Exception,
            ExceptionContent.FromException(new InvalidOperationException("Cross-org secret")),
            "com.partner/outcome-envelope/content/exception");

        var env = new StubHostEnvironment(Environments.Production);
        var redacted = OutcomeDisclosureControl.Apply(original, env);

        Assert.Null(redacted.Content);
        Assert.Null(redacted.ContentCanonical);
    }
}
