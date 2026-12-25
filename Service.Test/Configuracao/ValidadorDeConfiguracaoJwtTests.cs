using System.Text.Json;
using Microsoft.Extensions.Configuration;
using Service.Configuracao;
using Service.Test.Arquitetura;

namespace Service.Test.Configuracao;

public sealed class ValidadorDeConfiguracaoJwtTests
{
    [Fact]
    public void Validar_WhenSegredoAusente_FalhaCitandoAChave()
    {
        var excecao = Assert.Throws<InvalidOperationException>(
            () => ValidadorDeConfiguracaoJwt.Validar(Configurar((ChavesDeConfiguracaoJwt.Segredo, null))));

        Assert.Contains("JWT_SECRET", excecao.Message);
        Assert.Contains("variável de ambiente", excecao.Message);
    }

    [Fact]
    public void Validar_WhenSegredoComMenosDe32Caracteres_FalhaSemRepetirOValor()
    {
        const string segredoCurto = "segredo-invalido";
        var excecao = Assert.Throws<InvalidOperationException>(
            () => ValidadorDeConfiguracaoJwt.Validar(Configurar((ChavesDeConfiguracaoJwt.Segredo, segredoCurto))));

        Assert.Contains("JWT_SECRET", excecao.Message);
        Assert.DoesNotContain(segredoCurto, excecao.Message);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("invalido")]
    [InlineData("0")]
    [InlineData("-1")]
    [InlineData("NaN")]
    [InlineData("Infinity")]
    public void Validar_WhenExpiresAusenteOuInvalido_Falha(string? expiracao)
    {
        var excecao = Assert.Throws<InvalidOperationException>(
            () => ValidadorDeConfiguracaoJwt.Validar(Configurar((ChavesDeConfiguracaoJwt.Expiracao, expiracao))));

        Assert.Contains(ChavesDeConfiguracaoJwt.Expiracao, excecao.Message);
    }

    [Theory]
    [InlineData(ChavesDeConfiguracaoJwt.IssuerValido)]
    [InlineData(ChavesDeConfiguracaoJwt.AudienceValido)]
    public void Validar_WhenIssuerOuAudienceAusente_FalhaCitandoAChave(string chave)
    {
        var excecao = Assert.Throws<InvalidOperationException>(
            () => ValidadorDeConfiguracaoJwt.Validar(Configurar((chave, null))));

        Assert.Contains(chave, excecao.Message);
    }

    [Fact]
    public void Validar_WhenConfiguracaoValida_NaoFalha() =>
        ValidadorDeConfiguracaoJwt.Validar(Configurar());

    [Fact]
    public void Configuracao_WhenAppsettings_NaoContemSegredoNemValoresLongosDeChave()
    {
        var raiz = new LocalizadorDaSolution().LocalizarRaiz();
        var arquivos = Directory.GetFiles(
            Path.Combine(raiz, "Service"),
            "appsettings*.json",
            SearchOption.TopDirectoryOnly);

        Assert.NotEmpty(arquivos);

        foreach (var arquivo in arquivos)
        {
            using var documento = JsonDocument.Parse(File.ReadAllText(arquivo));
            VerificarSemSegredos(documento.RootElement, arquivo);
        }
    }

    private static IConfiguration Configurar(
        params (string Chave, string? Valor)[] substituicoes)
    {
        var valores = new Dictionary<string, string?>
        {
            [ChavesDeConfiguracaoJwt.Segredo] = new string('s', 64),
            [ChavesDeConfiguracaoJwt.IssuerValido] = "Flashcard.Service",
            [ChavesDeConfiguracaoJwt.AudienceValido] = "Flashcard.Presentation",
            [ChavesDeConfiguracaoJwt.Expiracao] = "15"
        };

        foreach (var (chave, valor) in substituicoes)
        {
            valores[chave] = valor;
        }

        return new ConfigurationBuilder()
            .AddInMemoryCollection(valores)
            .Build();
    }

    private static void VerificarSemSegredos(JsonElement elemento, string arquivo)
    {
        if (elemento.ValueKind == JsonValueKind.Object)
        {
            foreach (var propriedade in elemento.EnumerateObject())
            {
                Assert.False(
                    string.Equals(propriedade.Name, ChavesDeConfiguracaoJwt.Segredo, StringComparison.OrdinalIgnoreCase),
                    $"{arquivo} não deve definir JWT_SECRET.");
                VerificarSemSegredos(propriedade.Value, arquivo);
            }
        }
        else if (elemento.ValueKind == JsonValueKind.Array)
        {
            foreach (var item in elemento.EnumerateArray())
            {
                VerificarSemSegredos(item, arquivo);
            }
        }
        else if (elemento.ValueKind == JsonValueKind.String)
        {
            var valor = elemento.GetString();
            Assert.False(
                valor is not null && valor.Length >= 32,
                $"{arquivo} não deve conter valores de configuração com 32 ou mais caracteres.");
        }
    }
}
