using Microsoft.Extensions.Options;
using Service.Configuracao;

namespace Service.Test.Configuracao;

public sealed class LimiteDeTaxaOptionsTests
{
    [Fact]
    public void Validate_WhenValoresValidos_RetornaSucesso() =>
        Assert.True(new LimiteDeTaxaOptionsValidator().Validate(null, Validos()).Succeeded);

    [Theory]
    [InlineData("Geral:Limite", 0)]
    [InlineData("Geral:Limite", -1)]
    [InlineData("Geral:JanelaSegundos", 0)]
    [InlineData("Geral:JanelaSegundos", -1)]
    [InlineData("Upload:Limite", -1)]
    [InlineData("Upload:Limite", 0)]
    [InlineData("Upload:JanelaSegundos", 0)]
    [InlineData("Upload:JanelaSegundos", -1)]
    [InlineData("TetoGlobal:Simultaneas", 0)]
    [InlineData("TetoGlobal:Simultaneas", -1)]
    public void Validate_WhenValorNaoPositivo_FalhaCitandoAChave(string chave, int valor)
    {
        var opcoes = Validos();
        switch (chave)
        {
            case "Geral:Limite": opcoes.Api.Geral.Limite = valor; break;
            case "Geral:JanelaSegundos": opcoes.Api.Geral.JanelaSegundos = valor; break;
            case "Upload:Limite": opcoes.Api.Upload.Limite = valor; break;
            case "Upload:JanelaSegundos": opcoes.Api.Upload.JanelaSegundos = valor; break;
            case "TetoGlobal:Simultaneas": opcoes.Api.TetoGlobal.Simultaneas = valor; break;
        }

        var resultado = new LimiteDeTaxaOptionsValidator().Validate(null, opcoes);

        Assert.False(resultado.Succeeded);
        Assert.Contains($"LimiteDeTaxa:Api:{chave}", resultado.FailureMessage);
    }

    private static LimiteDeTaxaOptions Validos() => new()
    {
        Api = new()
        {
            Geral = new() { Limite = 120, JanelaSegundos = 60 },
            Upload = new() { Limite = 20, JanelaSegundos = 600 },
            TetoGlobal = new() { Simultaneas = 50 }
        }
    };
}
