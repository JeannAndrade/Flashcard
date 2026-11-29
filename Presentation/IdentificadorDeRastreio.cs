using System.Diagnostics;

namespace Presentation;

public static class IdentificadorDeRastreio
{
    public static string Obter(HttpContext? httpContext)
    {
        var activity = Activity.Current;
        if (activity is not null && activity.TraceId != default)
            return activity.TraceId.ToString();

        return httpContext?.TraceIdentifier ?? string.Empty;
    }
}
