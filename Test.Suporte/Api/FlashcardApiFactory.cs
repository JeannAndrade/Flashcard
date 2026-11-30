using System.Data.Common;
using System.Diagnostics;
using System.Reflection;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using NLog;
using NLog.Targets;
using Persistence.Configuration;

namespace Test.Suporte.Api;

public sealed class FlashcardApiFactory : WebApplicationFactory<Program>
{
    private readonly string _connectionString;
    private readonly IReadOnlyDictionary<string, string?>? _configuration;
    private readonly Assembly? _applicationPart;
    private ActivityListener? _activityListener;
    private MemoryTarget? _memoryTarget;

    public FlashcardApiFactory(string connectionString, IReadOnlyDictionary<string, string?>? configuration = null, Assembly? applicationPart = null)
    {
        _connectionString = connectionString;
        _configuration = configuration;
        _applicationPart = applicationPart;
    }

    public MemoryTarget? MemoryTarget => _memoryTarget;

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        // O host mínimo lê a configuração durante a construção do WebApplication.
        // UseSetting garante que as variáveis da fixture estejam disponíveis antes
        // dos provedores adicionados pelo ConfigureAppConfiguration.
        builder.UseSetting(VariaveisDoBanco.Host, Obter(_connectionString, "Host"));
        builder.UseSetting(VariaveisDoBanco.Porta, Obter(_connectionString, "Port"));
        builder.UseSetting(VariaveisDoBanco.Usuario, Obter(_connectionString, "Username"));
        builder.UseSetting(VariaveisDoBanco.Senha, Obter(_connectionString, "Password"));
        builder.UseSetting(VariaveisDoBanco.Banco, Obter(_connectionString, "Database"));
        builder.UseSetting("DBMAJORVERSION", "17");
        builder.UseSetting("DBMINORVERSION", "0");
        builder.UseSetting("DBBUILDVERSION", "0");
        builder.ConfigureAppConfiguration((_, config) =>
        {
            var valores = new Dictionary<string, string?>
            {
                ["LimiteDeTaxa:Api:Geral:Limite"] = "100000",
                ["LimiteDeTaxa:Api:Geral:JanelaSegundos"] = "60",
                ["LimiteDeTaxa:Api:Upload:Limite"] = "100000",
                ["LimiteDeTaxa:Api:Upload:JanelaSegundos"] = "600",
                ["LimiteDeTaxa:Api:TetoGlobal:Simultaneas"] = "100000"
            };
            foreach (var par in _configuration ?? new Dictionary<string, string?>()) valores[par.Key] = par.Value;
            valores = new Dictionary<string, string?>(valores)
            {
                [VariaveisDoBanco.Host] = Obter(_connectionString, "Host"),
                [VariaveisDoBanco.Porta] = Obter(_connectionString, "Port"),
                [VariaveisDoBanco.Usuario] = Obter(_connectionString, "Username"),
                [VariaveisDoBanco.Senha] = Obter(_connectionString, "Password"),
                [VariaveisDoBanco.Banco] = Obter(_connectionString, "Database"),
                ["DBMAJORVERSION"] = "17",
                ["DBMINORVERSION"] = "0",
                ["DBBUILDVERSION"] = "0"
            };
            config.AddInMemoryCollection(valores);
        });
        builder.ConfigureTestServices(services =>
        {
            services.AddControllers().AddApplicationPart(typeof(FlashcardApiFactory).Assembly);
            if (_applicationPart is not null)
                services.AddControllers().AddApplicationPart(_applicationPart);
            services.AddTransient<IStartupFilter, CabecalhoDonoStartupFilter>();
            services.AddSingleton<PortaoDeTeste>();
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
        _memoryTarget = new MemoryTarget("memoria")
        {
            Layout = "${level}|${lumia-traceid}|${lumia-ownerid}|${message}"
        };
        configuration.AddTarget(_memoryTarget);
        configuration.AddRuleForAllLevels(_memoryTarget);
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

    private static string Obter(string connectionString, string chave)
    {
        var builder = new DbConnectionStringBuilder { ConnectionString = connectionString };
        return builder[chave]?.ToString()
            ?? throw new InvalidOperationException($"A connection string de teste não contém {chave}.");
    }
}
