using System.Net;
using System.Net.Http.Json;
using System.Reflection;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using NLog;
using Test.Suporte.Api;
using Test.Suporte.Banco;

namespace Service.Test;

[Collection(ColecaoPostgreSql.Nome)]
public sealed class LimiteDeTaxaTests(PostgreSqlFixture banco)
{
    private FlashcardApiFactory Criar(IReadOnlyDictionary<string, string?>? valores = null) =>
        new(banco.ConnectionString, valores, typeof(Suporte.LimiteDeTaxaDeTesteController).Assembly);

    private static HttpRequestMessage Requisicao(HttpMethod metodo, string rota, Guid? dono = null) {
        var request = new HttpRequestMessage(metodo, rota);
        if (dono is not null) request.Headers.Add("X-Test-Owner-Id", dono.Value.ToString());
        return request;
    }

    [Fact]
    public async Task Get_WhenExcedeLimiteGeral_Retorna429()
    {
        using var factory = Criar(new Dictionary<string, string?> { ["LimiteDeTaxa:Api:Geral:Limite"] = "3" });
        using var client = factory.CreateClient();
        var dono = Guid.NewGuid();
        for (var i = 0; i < 3; i++) Assert.Equal(HttpStatusCode.OK, (await client.SendAsync(Requisicao(HttpMethod.Get, "/teste/limitado", dono))).StatusCode);
        Assert.Equal(HttpStatusCode.TooManyRequests, (await client.SendAsync(Requisicao(HttpMethod.Get, "/teste/limitado", dono))).StatusCode);
    }

    [Fact]
    public async Task Get_WhenRejeitado_CorpoEhErrorDetailsEmPortugues()
    {
        using var factory = Criar(new Dictionary<string, string?> { ["LimiteDeTaxa:Api:Geral:Limite"] = "1" });
        using var client = factory.CreateClient();
        var dono = Guid.NewGuid();
        await client.SendAsync(Requisicao(HttpMethod.Get, "/teste/limitado", dono));
        var resposta = await client.SendAsync(Requisicao(HttpMethod.Get, "/teste/limitado", dono));
        var json = await resposta.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(429, json.GetProperty("StatusCode").GetInt32());
        Assert.Contains(json.GetProperty("Message").GetString(), new[]
        {
            "Muitas requisições em pouco tempo. Tente novamente em instantes.",
            "O servidor está ocupado. Tente novamente em instantes."
        });
        Assert.True(json.TryGetProperty("ExceptionType", out _));
        if (resposta.Headers.RetryAfter is not null)
            Assert.InRange(resposta.Headers.RetryAfter.Delta!.Value.TotalSeconds, 1, 60);
    }

    [Fact]
    public async Task Get_WhenCotaDeUmDonoEsgotada_OutroDonoNaoEhAfetado()
    {
        using var factory = Criar(new Dictionary<string, string?> { ["LimiteDeTaxa:Api:Geral:Limite"] = "1" });
        using var client = factory.CreateClient();
        var primeiro = Guid.NewGuid(); var segundo = Guid.NewGuid();
        await client.SendAsync(Requisicao(HttpMethod.Get, "/teste/limitado", primeiro));
        Assert.Equal(HttpStatusCode.TooManyRequests, (await client.SendAsync(Requisicao(HttpMethod.Get, "/teste/limitado", primeiro))).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await client.SendAsync(Requisicao(HttpMethod.Get, "/teste/limitado", segundo))).StatusCode);
    }

    [Fact]
    public async Task Get_WhenSemUsuario_NaoAplicaLimitePorDono()
    {
        using var factory = Criar(new Dictionary<string, string?> { ["LimiteDeTaxa:Api:Geral:Limite"] = "1" });
        using var client = factory.CreateClient();
        for (var i = 0; i < 3; i++) Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/teste/limitado")).StatusCode);
    }

    [Fact]
    public async Task Post_WhenExcedeLimiteDeUpload_Retorna429()
    {
        using var factory = Criar(new Dictionary<string, string?> { ["LimiteDeTaxa:Api:Upload:Limite"] = "2" });
        using var client = factory.CreateClient(); var dono = Guid.NewGuid();
        for (var i = 0; i < 2; i++) Assert.Equal(HttpStatusCode.OK, (await client.SendAsync(Requisicao(HttpMethod.Get, "/teste/upload", dono))).StatusCode);
        Assert.Equal(HttpStatusCode.TooManyRequests, (await client.SendAsync(Requisicao(HttpMethod.Get, "/teste/upload", dono))).StatusCode);
    }

    [Fact]
    public async Task Get_WhenUploadEsgotado_LimiteGeralNaoEhAfetado()
    {
        using var factory = Criar(new Dictionary<string, string?> { ["LimiteDeTaxa:Api:Upload:Limite"] = "1", ["LimiteDeTaxa:Api:Geral:Limite"] = "3" });
        using var client = factory.CreateClient(); var dono = Guid.NewGuid();
        await client.SendAsync(Requisicao(HttpMethod.Get, "/teste/upload", dono));
        Assert.Equal(HttpStatusCode.TooManyRequests, (await client.SendAsync(Requisicao(HttpMethod.Get, "/teste/upload", dono))).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await client.SendAsync(Requisicao(HttpMethod.Get, "/teste/limitado", dono))).StatusCode);
    }

    [Fact]
    public async Task Post_WhenUploadDeUmDonoEsgotado_OutroDonoNaoEhAfetado()
    {
        using var factory = Criar(new Dictionary<string, string?> { ["LimiteDeTaxa:Api:Upload:Limite"] = "1" });
        using var client = factory.CreateClient();
        var primeiro = Guid.NewGuid(); var segundo = Guid.NewGuid();
        await client.SendAsync(Requisicao(HttpMethod.Get, "/teste/upload", primeiro));
        Assert.Equal(HttpStatusCode.TooManyRequests, (await client.SendAsync(Requisicao(HttpMethod.Get, "/teste/upload", primeiro))).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await client.SendAsync(Requisicao(HttpMethod.Get, "/teste/upload", segundo))).StatusCode);
    }

    [Fact]
    public async Task Get_WhenCotaGeralEsgotada_RotaDeSaudeContinuaRespondendo()
    {
        using var factory = Criar(new Dictionary<string, string?> { ["LimiteDeTaxa:Api:Geral:Limite"] = "1" });
        using var client = factory.CreateClient(); var dono = Guid.NewGuid();
        await client.SendAsync(Requisicao(HttpMethod.Get, "/teste/limitado", dono));
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/health/live")).StatusCode);
        Assert.NotEqual(HttpStatusCode.TooManyRequests, (await client.GetAsync("/health/ready")).StatusCode);
    }

    [Fact]
    public async Task Get_WhenTetoGlobalExcedido_Retorna429SemRetryAfter()
    {
        using var factory = Criar(new Dictionary<string, string?> { ["LimiteDeTaxa:Api:TetoGlobal:Simultaneas"] = "1" });
        using var client = factory.CreateClient();
        var portao = factory.Services.GetRequiredService<PortaoDeTeste>();
        var primeira = client.GetAsync("/teste/lento");
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(5));
        await portao.AguardarEntradaAsync(timeout.Token);
        var segunda = await client.GetAsync("/teste/lento");
        Assert.Equal(HttpStatusCode.TooManyRequests, segunda.StatusCode);
        Assert.False(segunda.Headers.Contains("Retry-After"));
        portao.Liberar();
        Assert.Equal(HttpStatusCode.OK, (await primeira).StatusCode);
    }

    [Fact]
    public async Task Rejeicao_WhenLimiteExcedido_RegistraAvisoComRotaESemDadosSensiveis()
    {
        using var factory = Criar(new Dictionary<string, string?> { ["LimiteDeTaxa:Api:Geral:Limite"] = "1" });
        using var client = factory.CreateClient();
        var dono = Guid.NewGuid();
        const string token = "token-secreto-de-teste";
        await client.SendAsync(Requisicao(HttpMethod.Get, "/teste/limitado", dono));
        using var rejeitada = Requisicao(HttpMethod.Get, "/teste/limitado", dono);
        rejeitada.Headers.Add("X-Test-Token", token);
        Assert.Equal(HttpStatusCode.TooManyRequests, (await client.SendAsync(rejeitada)).StatusCode);
        LogManager.Flush();
        var linha = Assert.Single(factory.MemoryTarget!.Logs,
            log => log.Contains("Rejeição por", StringComparison.Ordinal)
                && log.Contains("/teste/limitado", StringComparison.Ordinal));
        Assert.Contains("Warn", linha);
        Assert.Contains(dono.ToString(), linha);
        Assert.DoesNotContain(token, linha);
        Assert.DoesNotContain("X-Test-Token", linha);
        Assert.DoesNotContain("127.0.0.1", linha);
    }

    [Fact]
    public async Task Get_WhenLimiteExcedido_AntesDeAutorizacaoJaTemDonoDefinido()
    {
        using var factory = Criar(new Dictionary<string, string?> { ["LimiteDeTaxa:Api:Geral:Limite"] = "1" });
        using var client = factory.CreateClient();
        var dono = Guid.NewGuid();
        await client.SendAsync(Requisicao(HttpMethod.Get, "/teste/limitado", dono));
        await client.SendAsync(Requisicao(HttpMethod.Get, "/teste/limitado", dono));
        LogManager.Flush();
        Assert.Contains(factory.MemoryTarget!.Logs, log => log.Contains(dono.ToString(), StringComparison.Ordinal));
    }
}
