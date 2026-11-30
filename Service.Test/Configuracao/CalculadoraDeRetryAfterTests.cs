using Service.Configuracao;

namespace Service.Test.Configuracao;

public sealed class CalculadoraDeRetryAfterTests
{
    [Fact]
    public void Calcular_WhenFracaoDeSegundo_ArredondaParaCima() =>
        Assert.Equal(1, CalculadoraDeRetryAfter.Calcular(TimeSpan.FromMilliseconds(200)));

    [Theory]
    [InlineData(1, 1)]
    [InlineData(60, 60)]
    public void Calcular_WhenSegundoExato_MantemOValor(double segundos, int esperado) =>
        Assert.Equal(esperado, CalculadoraDeRetryAfter.Calcular(TimeSpan.FromSeconds(segundos)));

    [Theory]
    [InlineData(1.01, 2)]
    [InlineData(59.2, 60)]
    public void Calcular_WhenFracaoAcimaDeInteiro_ArredondaParaCima(double segundos, int esperado) =>
        Assert.Equal(esperado, CalculadoraDeRetryAfter.Calcular(TimeSpan.FromSeconds(segundos)));

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Calcular_WhenZeroOuNegativo_RetornaMinimoDeUm(double segundos) =>
        Assert.Equal(1, CalculadoraDeRetryAfter.Calcular(TimeSpan.FromSeconds(segundos)));
}
