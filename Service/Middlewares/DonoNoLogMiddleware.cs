using System.Diagnostics;
using System.Security.Claims;
using LumiaFoundation.Logger;

namespace Service.Middlewares;

public sealed class DonoNoLogMiddleware(RequestDelegate next)
{
    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            var claim = context.User.Identity?.IsAuthenticated == true
                ? context.User.FindFirst(ClaimTypes.NameIdentifier)?.Value
                : null;

            if (Activity.Current is not null
                && Guid.TryParse(claim, out var dono))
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
