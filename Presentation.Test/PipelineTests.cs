using System.Net;
using LumiaFoundation.Logger.Contracts;
using Microsoft.Extensions.DependencyInjection;
using Presentation.Test.Suporte;

namespace Presentation.Test;

public sealed class PipelineTests
{
    [Fact]
    public async Task Get_WhenStatus403_MostraCodigoEMantemStatus()
    {
        using var factory = new PresentationFactory();
        using var client = factory.CreateClient();
        var response = await client.GetAsync("/teste/status");
        var body = await response.Content.ReadAsStringAsync();
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.Contains("código 403", body);
    }

    [Fact]
    public async Task Saude_WhenResposta_ContemApenasOEstado()
    {
        using var factory = new PresentationFactory();
        using var client = factory.CreateClient();
        var response = await client.GetAsync("/health/ready");
        var body = await response.Content.ReadAsStringAsync();
        Assert.Equal("Healthy", body);
        Assert.DoesNotContain("api-saude", body);
        Assert.StartsWith("text/plain", response.Content.Headers.ContentType!.ToString());
    }

    [Fact]
    public async Task Log_WhenILoggerManagerLoga_ChegaAoNLog()
    {
        using var factory = new PresentationFactory();
        using var client = factory.CreateClient();
        factory.Services.GetRequiredService<ILoggerManager>().LogInfo("log-de-teste");
        Assert.Contains(factory.MemoryTarget!.Logs, log => log.Contains("log-de-teste"));
    }
}
