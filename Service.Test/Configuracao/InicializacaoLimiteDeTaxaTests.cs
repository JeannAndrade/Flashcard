using System.Reflection;
using Test.Suporte.Api;
using Test.Suporte.Banco;

namespace Service.Test.Configuracao;

[Collection(ColecaoPostgreSql.Nome)]
public sealed class InicializacaoLimiteDeTaxaTests(PostgreSqlFixture banco)
{
    [Theory]
    [InlineData("Geral:Limite")]
    [InlineData("Geral:JanelaSegundos")]
    [InlineData("Upload:Limite")]
    [InlineData("Upload:JanelaSegundos")]
    [InlineData("TetoGlobal:Simultaneas")]
    public void Host_WhenLimiteGeralZero_FalhaCitandoAChave(string chave)
    {
        using var factory = Criar(chave, "0");
        var excecao = Assert.ThrowsAny<Exception>(() => factory.CreateClient());
        Assert.Contains($"LimiteDeTaxa:Api:{chave}", TodasAsMensagens(excecao));
    }

    [Fact]
    public void Host_WhenValoresPadraoDoAppsettings_Inicia()
    {
        using var factory = new FlashcardApiFactory(banco.ConnectionString, applicationPart: typeof(Service.Test.Suporte.LimiteDeTaxaDeTesteController).Assembly);
        using var client = factory.CreateClient();
        Assert.NotNull(client);
    }

    [Fact]
    public void Host_WhenLimiteInvalido_MensagemNaoContemConnectionString()
    {
        using var factory = Criar("Geral:Limite", "0");
        var excecao = Assert.ThrowsAny<Exception>(() => factory.CreateClient());
        var mensagens = TodasAsMensagens(excecao);
        Assert.DoesNotContain(banco.ConnectionString, mensagens);
        Assert.Contains("LimiteDeTaxa:Api:Geral:Limite", mensagens);
    }

    private FlashcardApiFactory Criar(string chave, string valor) =>
        new(banco.ConnectionString,
            new Dictionary<string, string?> { [$"LimiteDeTaxa:Api:{chave}"] = valor },
            typeof(Service.Test.Suporte.LimiteDeTaxaDeTesteController).Assembly);

    private static string TodasAsMensagens(Exception excecao)
    {
        var mensagens = new List<string>();
        for (Exception? atual = excecao; atual is not null; atual = atual.InnerException) mensagens.Add(atual.Message);
        return string.Join("\n", mensagens);
    }
}
