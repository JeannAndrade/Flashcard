using System.Diagnostics;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Http;
using NLog;
using NLog.Targets;

namespace Presentation.Test.Suporte;

public sealed class PresentationFactory : WebApplicationFactory<Program>
{
    private readonly string? _baseAddress;
    private readonly TimeSpan? _healthCheckTimeout;
    private readonly string _environment;
    private ActivityListener? _activityListener;
    private MemoryTarget? _memoryTarget;

    public PresentationFactory(string? baseAddress = "http://api.teste", TimeSpan? healthCheckTimeout = null, string environment = "Testing")
    {
        _baseAddress = baseAddress;
        _healthCheckTimeout = healthCheckTimeout;
        _environment = environment;
    }
    public ApiFalsa Api { get; } = new();
    public MemoryTarget? MemoryTarget => _memoryTarget;

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment(_environment);
        builder.ConfigureAppConfiguration((_, configuration) =>
        {
            configuration.Sources.Clear();
            var values = new Dictionary<string, string?>();
            if (_baseAddress is not null) values["FlashcardApi:BaseAddress"] = _baseAddress;
            configuration.AddInMemoryCollection(values);
        });
        builder.ConfigureTestServices(services =>
        {
            services.AddSingleton(Api);
            services.AddSingleton<IStartupFilter, RotasDeTesteStartupFilter>();
            services.Configure<HttpClientFactoryOptions>(Presentation.Saude.ApiProntaHealthCheck.NomeDoClienteDeSaude,
                options =>
                {
                    options.HttpMessageHandlerBuilderActions.Add(http => http.PrimaryHandler = Api);
                    if (_healthCheckTimeout is not null)
                        options.HttpClientActions.Add(client => client.Timeout = _healthCheckTimeout.Value);
                });
        });

        _activityListener = new ActivityListener
        {
            ShouldListenTo = _ => true,
            Sample = (ref ActivityCreationOptions<ActivityContext> _) => ActivitySamplingResult.AllData,
            SampleUsingParentId = (ref ActivityCreationOptions<string> _) => ActivitySamplingResult.AllData
        };
        ActivitySource.AddActivityListener(_activityListener);
    }

    protected override IHost CreateHost(IHostBuilder builder)
    {
        var host = base.CreateHost(builder);
        var configuration = LogManager.Configuration ?? new NLog.Config.LoggingConfiguration();
        _memoryTarget = new MemoryTarget("memoria-presentation") { Layout = "${level}|${lumia-traceid}|${lumia-ownerid}|${message}" };
        configuration.AddTarget(_memoryTarget);
        var nivelMinimo = _environment == "Development" ? NLog.LogLevel.Debug : NLog.LogLevel.Info;
        configuration.AddRule(nivelMinimo, NLog.LogLevel.Fatal, _memoryTarget);
        LogManager.Configuration = configuration;
        LogManager.ReconfigExistingLoggers();
        return host;
    }

    protected override void Dispose(bool disposing)
    {
        _activityListener?.Dispose();
        if (_memoryTarget is not null && LogManager.Configuration is not null)
        {
            LogManager.Configuration.RemoveTarget(_memoryTarget.Name);
            LogManager.ReconfigExistingLoggers();
        }
        LogManager.Shutdown();
        base.Dispose(disposing);
    }
}
