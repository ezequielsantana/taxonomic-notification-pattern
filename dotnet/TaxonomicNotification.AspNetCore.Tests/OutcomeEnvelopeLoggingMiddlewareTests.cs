using System.Diagnostics;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using TaxonomicNotification.AspNetCore.Extensions;
using Xunit;

namespace TaxonomicNotification.AspNetCore.Tests;

public class OutcomeEnvelopeLoggingMiddlewareTests
{
    private sealed class StubHostEnvironment(string environmentName) : IHostEnvironment
    {
        public string EnvironmentName { get; set; } = environmentName;
        public string ApplicationName { get; set; } = "TestApp";
        public string ContentRootPath { get; set; } = string.Empty;
        public IFileProvider ContentRootFileProvider { get; set; } = new NullFileProvider();
    }

    private sealed class CapturingLogger<T> : ILogger<T>
    {
        public List<(LogLevel Level, string Message, IReadOnlyDictionary<string, object?>? Scope)> Entries { get; } = new();
        private IReadOnlyDictionary<string, object?>? _currentScope;

        public IDisposable BeginScope<TState>(TState state) where TState : notnull
        {
            var previous = _currentScope;
            _currentScope = state as IReadOnlyDictionary<string, object?>;
            return new ScopePop(() => _currentScope = previous);
        }

        public bool IsEnabled(LogLevel logLevel) => true;

        public void Log<TState>(
            LogLevel logLevel,
            EventId eventId,
            TState state,
            Exception? exception,
            Func<TState, Exception?, string> formatter)
        {
            Entries.Add((logLevel, formatter(state, exception), _currentScope));
        }

        private sealed class ScopePop(Action onDispose) : IDisposable
        {
            public void Dispose() => onDispose();
        }
    }

    [Fact]
    public async Task InvokeAsync_DoesNotBufferResponseBodyStream()
    {
        var logger = new CapturingLogger<OutcomeEnvelopeLoggingMiddleware>();
        Stream? observedBodyStream = null;
        using var originalStream = new MemoryStream();

        var middleware = new OutcomeEnvelopeLoggingMiddleware(
            next: ctx =>
            {
                observedBodyStream = ctx.Response.Body;
                return Task.CompletedTask;
            },
            logger);

        var httpContext = new DefaultHttpContext();
        httpContext.Response.Body = originalStream;

        await middleware.InvokeAsync(httpContext);

        Assert.Same(originalStream, observedBodyStream);
        Assert.Same(originalStream, httpContext.Response.Body);
        Assert.Empty(logger.Entries);
    }

    [Fact]
    public async Task InvokeAsync_LogsUnredactedExceptionAtErrorLevel_EvenWhenHttpPayloadWasStrippedInProduction()
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddSingleton<IHostEnvironment>(new StubHostEnvironment(Environments.Production));
        services.AddTaxonomicNotification();
        var sp = services.BuildServiceProvider();

        var logger = new CapturingLogger<OutcomeEnvelopeLoggingMiddleware>();
        var middleware = new OutcomeEnvelopeLoggingMiddleware(
            next: async ctx =>
            {
                var envelope = OutcomeEnvelope.Exception(new InvalidOperationException("Connection string leak"));
                await envelope.ToResult().ExecuteAsync(ctx);
            },
            logger,
            sp.GetRequiredService<IOptions<OutcomeHttpOptions>>());

        var httpContext = new DefaultHttpContext { RequestServices = sp };
        using var responseStream = new MemoryStream();
        httpContext.Response.Body = responseStream;

        using var activity = new Activity("test-request").Start();
        await middleware.InvokeAsync(httpContext);

        // Wire body must NOT contain exception message
        responseStream.Position = 0;
        var wireBody = await new StreamReader(responseStream).ReadToEndAsync();
        Assert.DoesNotContain("Connection string leak", wireBody, StringComparison.Ordinal);

        // Structured log MUST capture unredacted exception at LogError
        var entry = Assert.Single(logger.Entries);
        Assert.Equal(LogLevel.Error, entry.Level);
        Assert.Contains("Connection string leak", entry.Message, StringComparison.Ordinal);
        Assert.NotNull(entry.Scope);
        Assert.Equal(OutcomeEnvelope.DefaultCanonical, entry.Scope["OutcomeEnvelope.Canonical"]);
        Assert.Equal(TaxonomicClassification.UnexpectedError.TaxonomyPath, entry.Scope["OutcomeEnvelope.TaxonomyPath"]);
        Assert.Equal(CoreOutcomeMessages.Exception.Canonical, entry.Scope["OutcomeEnvelope.MessageCanonical"]);
        Assert.Equal("core", entry.Scope["OutcomeEnvelope.BoundedContext"]);

        // Activity tags are low-cardinality only
        Assert.Equal(TaxonomicClassification.UnexpectedError.TaxonomyPath, activity.GetTagItem("outcome.taxonomy"));
        Assert.Equal(CoreOutcomeMessages.Exception.Canonical, activity.GetTagItem("outcome.canonical"));
        Assert.Equal("core", activity.GetTagItem("outcome.bounded_context"));
    }

    [Fact]
    public async Task InvokeAsync_LogsWarningsAtWarningLevel_AndExpectedOutcomesAtInformationLevel()
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddTaxonomicNotification(o => o.EnableActivityTagging = false);
        var sp = services.BuildServiceProvider();

        var logger = new CapturingLogger<OutcomeEnvelopeLoggingMiddleware>();
        var warningMessage = OutcomeMessage.Warning("Threshold warning", "payroll", "ThresholdWarning");

        var middleware = new OutcomeEnvelopeLoggingMiddleware(
            next: async ctx =>
            {
                await OutcomeEnvelope.From(warningMessage).ToResult().ExecuteAsync(ctx);
            },
            logger,
            sp.GetRequiredService<IOptions<OutcomeHttpOptions>>());

        var httpContext = new DefaultHttpContext { RequestServices = sp };
        using var stream = new MemoryStream();
        httpContext.Response.Body = stream;

        using var activity = new Activity("warning-request").Start();
        await middleware.InvokeAsync(httpContext);

        var entry = Assert.Single(logger.Entries);
        Assert.Equal(LogLevel.Warning, entry.Level);
        Assert.Null(activity.GetTagItem("outcome.taxonomy"));
    }
}
