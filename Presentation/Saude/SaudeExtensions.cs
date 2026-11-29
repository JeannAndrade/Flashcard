using LumiaFoundation.AspNetCore.HealthChecks;
using Microsoft.Extensions.Options;
using Presentation.Configuracao;

namespace Presentation.Saude;

public static class SaudeExtensions
{
    public static IServiceCollection AddSaudeDaPresentation(this IServiceCollection services)
    {
        services.AddHttpClient(ApiProntaHealthCheck.NomeDoClienteDeSaude, (serviceProvider, client) =>
        {
            client.BaseAddress = new Uri(serviceProvider.GetRequiredService<IOptions<ApiOptions>>().Value.BaseAddress!);
            client.Timeout = TimeSpan.FromSeconds(5);
        });
        services.AddHealthChecks().AddCheck<ApiProntaHealthCheck>("api", tags: [LumiaHealthCheckTags.Ready]);
        return services;
    }
}
