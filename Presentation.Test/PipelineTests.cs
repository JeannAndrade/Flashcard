using System.Net;
using System.Text.Json;
using System.Net.Http.Json;
using LumiaFoundation.Logger.Contracts;
using Microsoft.Extensions.DependencyInjection;
using Presentation.Test.Suporte;

namespace Presentation.Test;

[Collection("Log")]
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
    public async Task Get_WhenCabecalhosEncaminhadosEnviados_NaoAlteraEsquemaNemIp()
    {
        using var factory = new PresentationFactory();
        using var request = new HttpRequestMessage(HttpMethod.Get, "/teste/requisicao");
        request.Headers.TryAddWithoutValidation("X-Forwarded-Proto", "https");
        request.Headers.TryAddWithoutValidation("X-Forwarded-For", "203.0.113.10");
        using var response = await factory.CreateClient().SendAsync(request);
        var json = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("http", json.GetProperty("scheme").GetString());
        Assert.NotEqual("203.0.113.10", json.GetProperty("ip").GetString());
    }

    [Fact]
    public async Task Respostas_WhenQualquerRotaDoSite_NaoTemContentSecurityPolicy()
    {
        using var factory = new PresentationFactory();
        using var response = await factory.CreateClient().GetAsync("/");
        Assert.False(response.Headers.Contains("Content-Security-Policy"));
    }

    [Fact]
    public async Task Get_WhenHome_RetornaHtmlComTituloFlashcard()
    {
        using var factory = new PresentationFactory();
        var body = await factory.CreateClient().GetStringAsync("/");
        Assert.Contains("<title>Flashcard</title>", body, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Get_WhenStatus404_MostraMesmoConteudoDaNaoEncontrada()
    {
        using var factory = new PresentationFactory();
        using var client = factory.CreateClient();
        var notFound = await client.GetStringAsync("/not-found");
        var status = await client.GetStringAsync("/status/404");
        Assert.Contains("Página não encontrada.", notFound);
        Assert.Contains("Página não encontrada.", status);
        Assert.Contains("Voltar para a página inicial", status);
    }

    [Theory]
    [InlineData("/health/live")]
    [InlineData("/health/ready")]
    public async Task Saude_WhenRotasDeSaude_SaoAnonimas(string caminho)
    {
        using var factory = new PresentationFactory();
        using var response = await factory.CreateClient().GetAsync(caminho);
        Assert.NotEqual(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.NotEqual(HttpStatusCode.Forbidden, response.StatusCode);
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
