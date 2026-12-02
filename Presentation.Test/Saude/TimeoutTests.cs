using System.Net;
using Presentation.Test.Suporte;

namespace Presentation.Test.Saude;

[Collection("Log")]
public sealed class TimeoutTests
{
    [Fact]
    public async Task Readiness_WhenApiDemoraMaisQueOTempoLimite_Retorna503SemDetalhes()
    {
        using var factory = new PresentationFactory(healthCheckTimeout: TimeSpan.FromMilliseconds(25));
        factory.Api.Atraso = TimeSpan.FromMilliseconds(250);
        using var client = factory.CreateClient();

        var response = await client.GetAsync("/health/ready");
        var body = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.ServiceUnavailable, response.StatusCode);
        Assert.Equal("Unhealthy", body);
        Assert.DoesNotContain("TimeoutException", body);
        Assert.DoesNotContain("api-saude", body);
    }
}
