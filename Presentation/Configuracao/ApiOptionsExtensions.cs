using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace Presentation.Configuracao;

public static class ApiOptionsExtensions
{
    public static IServiceCollection AddApiOptions(this IServiceCollection services, IConfiguration configuration) =>
        services.AddOptions<ApiOptions>()
            .Bind(configuration.GetSection(ApiOptions.Secao))
            .ValidateOnStart()
            .Services.AddSingleton<IValidateOptions<ApiOptions>, ApiOptionsValidador>();
}
