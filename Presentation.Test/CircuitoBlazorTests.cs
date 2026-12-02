using System.Net;
using System.Text.Json;
using Presentation.Test.Suporte;

namespace Presentation.Test;

[Collection("Log")]
public sealed class CircuitoBlazorTests
{
    [Fact]
    public async Task Circuito_WhenNegociacaoDoHub_Responde200()
    {
        using var factory = new PresentationFactory();
        using var client = factory.CreateClient();

        using var response = await client.PostAsync("/_blazor/negotiate?negotiateVersion=1", content: null);
        var body = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        using var documento = JsonDocument.Parse(body);
        Assert.True(documento.RootElement.TryGetProperty("connectionId", out var connectionId));
        Assert.False(string.IsNullOrWhiteSpace(connectionId.GetString()));
        Assert.True(documento.RootElement.TryGetProperty("connectionToken", out var connectionToken));
        Assert.False(string.IsNullOrWhiteSpace(connectionToken.GetString()));
    }
}
