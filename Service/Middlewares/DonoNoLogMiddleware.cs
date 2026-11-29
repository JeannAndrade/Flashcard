using System.Diagnostics;
using LumiaFoundation.Logger;
using Service.Seguranca;

namespace Service.Middlewares;

public sealed class DonoNoLogMiddleware(RequestDelegate next)
{
    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            if (Activity.Current is not null
                && LeitorDoDono.TentarObter(context.User, out var dono))
            {
                Activity.Current.SetTag(ActivityTagNames.OwnerId, dono);
            }
        }
        catch
        {
            // A observabilidade nunca pode interromper nem alterar a resposta da API.
        }

        await next(context);
    }
}

public static class DonoNoLogMiddlewareExtensions
{
    public static IApplicationBuilder UseDonoNoLog(this IApplicationBuilder app) =>
        app.UseMiddleware<DonoNoLogMiddleware>();
}
