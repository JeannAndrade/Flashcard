using System.Security.Claims;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;

namespace Test.Suporte.Api;

public sealed class CabecalhoDonoStartupFilter : IStartupFilter
{
    public Action<IApplicationBuilder> Configure(Action<IApplicationBuilder> next) => app =>
    {
        app.Use(async (context, seguinte) =>
        {
            if (context.Request.Headers.TryGetValue("X-Test-Owner-Id", out var valor)
                && Guid.TryParse(valor, out var dono))
            {
                context.User = new ClaimsPrincipal(new ClaimsIdentity(
                    [new Claim(ClaimTypes.NameIdentifier, dono.ToString())],
                    authenticationType: "Teste"));
            }

            await seguinte();
        });
        next(app);
    };
}
