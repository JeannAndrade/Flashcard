using System.Security.Claims;
using Service.Seguranca;

namespace Service.Test.Seguranca;

public sealed class LeitorDoDonoTests
{
    [Fact]
    public void TentarObter_WhenUsuarioAutenticadoComDonoValido_RetornaVerdadeiroEOGuid()
    {
        var esperado = Guid.NewGuid();
        var usuario = new ClaimsPrincipal(new ClaimsIdentity([new Claim(ClaimTypes.NameIdentifier, esperado.ToString())], "teste"));

        Assert.True(LeitorDoDono.TentarObter(usuario, out var obtido));
        Assert.Equal(esperado, obtido);
    }

    [Fact]
    public void TentarObter_WhenUsuarioNaoAutenticado_RetornaFalso() =>
        Assert.False(LeitorDoDono.TentarObter(new ClaimsPrincipal(new ClaimsIdentity()), out _));

    [Fact]
    public void TentarObter_WhenSemClaim_RetornaFalso() =>
        Assert.False(LeitorDoDono.TentarObter(new ClaimsPrincipal(new ClaimsIdentity([], "teste")), out _));

    [Theory]
    [InlineData("invalido")]
    [InlineData("\nvalor")]
    public void TentarObter_WhenClaimComValorInvalido_RetornaFalso(string valor) =>
        Assert.False(LeitorDoDono.TentarObter(new ClaimsPrincipal(new ClaimsIdentity([new Claim(ClaimTypes.NameIdentifier, valor)], "teste")), out _));

    [Fact]
    public void TentarObter_WhenUsuarioNulo_RetornaFalso() =>
        Assert.False(LeitorDoDono.TentarObter(null, out _));
}
