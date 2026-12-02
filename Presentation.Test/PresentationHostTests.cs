using System.Net;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Options;
using Presentation.Test.Suporte;

namespace Presentation.Test;

[Collection("Log")]
public sealed class PresentationHostTests
{
    [Fact]
    public async Task Host_WhenBaseAddressValido_Inicia()
    {
        using var factory = new PresentationFactory();
        using var client = factory.CreateClient();
        var response = await client.GetAsync("/");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task Liveness_WhenProcessoVivo_Retorna200SemChamarApi()
    {
        using var factory = new PresentationFactory();
        using var client = factory.CreateClient();
        var response = await client.GetAsync("/health/live");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Empty(factory.Api.Requisicoes);
    }

    [Fact]
    public async Task Readiness_WhenApiPronta_Retorna200()
    {
        using var factory = new PresentationFactory();
        using var client = factory.CreateClient();
        var response = await client.GetAsync("/health/ready");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("Healthy", await response.Content.ReadAsStringAsync());
        Assert.Single(factory.Api.Requisicoes);
        Assert.False(factory.Api.Requisicoes[0].TemAuthorization);
    }

    [Fact]
    public async Task Readiness_WhenApiRetorna503_Retorna503()
    {
        using var factory = new PresentationFactory();
        factory.Api.StatusCode = HttpStatusCode.ServiceUnavailable;
        using var client = factory.CreateClient();
        var response = await client.GetAsync("/health/ready");
        Assert.Equal(HttpStatusCode.ServiceUnavailable, response.StatusCode);
        Assert.Equal("Unhealthy", await response.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task Readiness_WhenFalhaDeRede_Retorna503()
    {
        using var factory = new PresentationFactory();
        factory.Api.FalharRede = true;
        using var client = factory.CreateClient();
        var response = await client.GetAsync("/health/ready");
        Assert.Equal(HttpStatusCode.ServiceUnavailable, response.StatusCode);
        Assert.Equal("Unhealthy", await response.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task Get_WhenRotaInexistente_Retorna404ComPaginaDeNaoEncontrado()
    {
        using var factory = new PresentationFactory();
        using var client = factory.CreateClient();
        var response = await client.GetAsync("/nao-existe");
        var body = await response.Content.ReadAsStringAsync();
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Contains("Página não encontrada", body);
    }

    [Fact]
    public async Task Get_WhenExcecaoNaoTratada_NaoExibeDetalhesInternos()
    {
        using var factory = new PresentationFactory();
        using var client = factory.CreateClient();
        var response = await client.GetAsync("/teste/excecao");
        var body = await response.Content.ReadAsStringAsync();
        Assert.Equal(HttpStatusCode.InternalServerError, response.StatusCode);
        Assert.DoesNotContain("segredo-interno", body);
        Assert.DoesNotContain("InvalidOperationException", body);
        Assert.DoesNotContain(" at ", body);
    }

    [Fact]
    public async Task Post_WhenExcecaoNaoTratada_Retorna500ComPaginaDeErro()
    {
        using var factory = new PresentationFactory();
        using var client = factory.CreateClient();

        using var response = await client.PostAsync("/teste/excecao", new StringContent("corpo"));
        var body = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.InternalServerError, response.StatusCode);
        Assert.Contains("Ocorreu um erro", body);
        Assert.DoesNotContain("segredo-interno", body);
        Assert.DoesNotContain("antiforgery", body, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Get_WhenHttp_NaoRedirecionaNemAdicionaHsts()
    {
        using var factory = new PresentationFactory();
        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });
        var response = await client.GetAsync("/");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.False(response.Headers.Contains("Strict-Transport-Security"));
        Assert.False(response.Headers.Contains("Location"));
    }

    [Fact]
    public async Task Host_WhenBaseAddressAusente_FalhaNaInicializacao()
    {
        using var factory = new PresentationFactory(null);
        var exception = Assert.Throws<OptionsValidationException>(() => factory.CreateClient());
        Assert.Contains("FlashcardApi:BaseAddress", exception.ToString());
    }
}
