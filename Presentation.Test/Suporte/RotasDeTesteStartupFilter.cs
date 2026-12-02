using LumiaFoundation.Logger.LoggerService;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using LumiaFoundation.Logger.Contracts;

namespace Presentation.Test.Suporte;

public sealed class RotasDeTesteStartupFilter : IStartupFilter
{
    public Action<IApplicationBuilder> Configure(Action<IApplicationBuilder> next) => app =>
    {
        app.Use(async (context, nextMiddleware) =>
        {
            if (context.Request.Path.StartsWithSegments("/teste"))
            {
                context.SetEndpoint(new Endpoint(
                    requestDelegate: null,
                    metadata: new EndpointMetadataCollection(new AntiforgeryMetadata(false)),
                    displayName: "Rota de teste sem antiforgery"));
            }
            await nextMiddleware();
        });
        next(app);
        app.Use(async (context, nextMiddleware) =>
        {
            if (!context.Request.Path.StartsWithSegments("/teste"))
            {
                await nextMiddleware();
                return;
            }

            switch (context.Request.Path)
            {
                case "/teste/excecao":
                    throw new InvalidOperationException("segredo-interno");
                case "/teste/status":
                    context.Response.StatusCode = StatusCodes.Status403Forbidden;
                    return;
                case "/teste/log-manager":
                    context.RequestServices.GetRequiredService<ILoggerManager>().LogInfo("log-de-teste");
                    return;
                case "/teste/log-framework":
                    context.RequestServices.GetRequiredService<ILogger<RotasDeTesteStartupFilter>>().LogInformation("log-framework-de-teste");
                    return;
                case "/teste/requisicao":
                    await context.Response.WriteAsJsonAsync(new { context.Request.Scheme, Ip = context.Connection.RemoteIpAddress?.ToString() });
                    return;
                default:
                    context.Response.StatusCode = StatusCodes.Status404NotFound;
                    return;
            }
        });
    };

    private sealed record AntiforgeryMetadata(bool RequiresValidation) : IAntiforgeryMetadata;
}
