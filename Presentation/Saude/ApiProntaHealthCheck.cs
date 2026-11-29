using System.Net.Http;
using LumiaFoundation.AspNetCore.HealthChecks;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Presentation.Configuracao;

namespace Presentation.Saude;

public sealed class ApiProntaHealthCheck(IHttpClientFactory httpClientFactory) : IHealthCheck
{
    public const string NomeDoClienteDeSaude = "api-saude";

    public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken = default)
    {
        try
        {
            using var response = await httpClientFactory.CreateClient(NomeDoClienteDeSaude)
                .GetAsync(LumiaHealthCheckPaths.Ready, cancellationToken);
            return (int)response.StatusCode is >= 200 and < 300
                ? HealthCheckResult.Healthy()
                : HealthCheckResult.Unhealthy();
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            return HealthCheckResult.Unhealthy(exception: new TimeoutException("A API não respondeu dentro do tempo limite."));
        }
        catch (Exception exception) when (exception is HttpRequestException or TimeoutException)
        {
            return HealthCheckResult.Unhealthy(exception: exception);
        }
    }
}
