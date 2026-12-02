using System.Text.Json;
using System.Xml.Linq;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using NLog;
using Presentation.Test.Suporte;

namespace Presentation.Test;

public sealed class LoggingTests
{
    [Fact]
    public async Task Providers_WhenHostIniciado_NaoTemProvedorDeConsoleDoFramework()
    {
        using var factory = new PresentationFactory();
        _ = factory.CreateClient();
        var providers = factory.Services.GetServices<ILoggerProvider>().ToList();
        Assert.DoesNotContain(providers, provider => provider.GetType().FullName?.Contains("ConsoleLoggerProvider") == true);
        Assert.Contains(providers, provider => provider.GetType().FullName?.Contains("NLogLoggerProvider") == true);
        await Task.CompletedTask;
    }

    [Fact]
    public async Task Log_WhenLogDoFramework_ChegaAoAlvoDeMemoria()
    {
        using var factory = new PresentationFactory();
        using var client = factory.CreateClient();
        await client.GetAsync("/teste/log-framework");
        Assert.Contains(factory.MemoryTarget!.Logs, log => log.Contains("log-framework-de-teste"));
    }

    [Fact]
    public async Task Log_WhenArquivoJson_EhJsonValidoPorLinha()
    {
        using var factory = new PresentationFactory();
        using var client = factory.CreateClient();
        await client.GetAsync("/");

        var arquivo = await AguardarArquivoAsync();
        Assert.NotNull(arquivo);
        var linhas = await File.ReadAllLinesAsync(arquivo!);
        Assert.NotEmpty(linhas);
        foreach (var linha in linhas.Where(linha => !string.IsNullOrWhiteSpace(linha)))
        {
            using var documento = JsonDocument.Parse(linha);
            Assert.Equal(JsonValueKind.Object, documento.RootElement.ValueKind);
        }
    }

    [Fact]
    public void NlogConfig_WhenCarregado_TemAlvosERotinasEsperados()
    {
        var documento = XDocument.Load(Path.Combine(AppContext.BaseDirectory, "nlog.config"));
        var namespaces = documento.Root!.GetDefaultNamespace();
        var targets = documento.Descendants(namespaces + "target").Select(target => (string?)target.Attribute("name")).ToList();
        Assert.Contains("jsonFile", targets);
        Assert.Contains("console", targets);

        var lifetime = documento.Descendants(namespaces + "logger")
            .Single(logger => (string?)logger.Attribute("name") == "Microsoft.Hosting.Lifetime");
        Assert.Equal("true", (string?)lifetime.Attribute("final"));
        Assert.Equal("Info", (string?)lifetime.Attribute("minlevel"));
    }

    private static async Task<string?> AguardarArquivoAsync()
    {
        var caminho = Path.Combine(AppContext.BaseDirectory, "logs", "current.json");
        for (var tentativa = 0; tentativa < 20; tentativa++)
        {
            if (File.Exists(caminho) && new FileInfo(caminho).Length > 0)
                return caminho;
            await Task.Delay(50);
        }
        return null;
    }
}
