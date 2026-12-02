using Microsoft.Extensions.Options;
using Presentation.Configuracao;

namespace Presentation.Test.Configuracao;

public sealed class ApiOptionsTests
{
    [Fact]
    public void Validar_WhenValorInvalido_FalhaSemRepetirOValor()
    {
        const string segredo = "ftp://nao-deve-aparecer";
        var resultado = new ApiOptionsValidador().Validate(null, new ApiOptions { BaseAddress = segredo });
        Assert.False(resultado.Succeeded);
        Assert.DoesNotContain(segredo, resultado.FailureMessage);
        Assert.Contains(ApiOptions.ChaveBaseAddress, resultado.FailureMessage);
    }

    [Theory]
    [InlineData("")]
    [InlineData("/api")]
    [InlineData("ftp://api.teste")]
    public void Validar_WhenValorNaoEhUrlHttp_Falha(string endereco)
    {
        Assert.False(new ApiOptionsValidador().Validate(null, new ApiOptions { BaseAddress = endereco }).Succeeded);
    }

    [Theory]
    [InlineData("http://api.teste")]
    [InlineData("https://api.teste")]
    public void Validar_WhenUrlHttpOuHttps_EhValida(string endereco)
    {
        Assert.True(new ApiOptionsValidador().Validate(null, new ApiOptions { BaseAddress = endereco }).Succeeded);
    }
}
