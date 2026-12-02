using System.Diagnostics;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Http;
using Presentation.Test.Suporte;

namespace Presentation.Test;

[Collection("Log")]
public sealed class TraceIdTests
{
    [Fact]
    public async Task Erro_WhenExcecaoNaoTratada_TelaMostraOTraceIdDaActivity()
    {
        using var factory = new PresentationFactory();
        using var client = factory.CreateClient();

        var response = await client.GetAsync("/teste/excecao");
        var body = await response.Content.ReadAsStringAsync();
        var match = Regex.Match(body, @"\b[0-9a-f]{32}\b", RegexOptions.IgnoreCase);

        Assert.Equal(System.Net.HttpStatusCode.InternalServerError, response.StatusCode);
        Assert.True(match.Success, "A página de erro não exibiu um TraceId W3C.");
        Assert.Contains(factory.MemoryTarget!.Logs, log => log.Contains(match.Value, StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public void IdentificadorDeRastreio_WhenSemActivity_UsaOTraceIdentifier()
    {
        using var activity = new Activity("teste-sem-activity");
        var contexto = new DefaultHttpContext();
        contexto.TraceIdentifier = "trace-http-123";

        Assert.Equal("trace-http-123", Presentation.IdentificadorDeRastreio.Obter(contexto));
    }

    [Fact]
    public void IdentificadorDeRastreio_WhenSemActivityNemContexto_DevolveVazio()
    {
        Assert.Equal(string.Empty, Presentation.IdentificadorDeRastreio.Obter(null));
    }
}
