using System.Security.Claims;

namespace Service.Seguranca;

public static class LeitorDoDono
{
    public static bool TentarObter(ClaimsPrincipal? usuario, out Guid dono)
    {
        dono = default;
        var valor = usuario?.Identity?.IsAuthenticated == true
            ? usuario.FindFirst(ClaimTypes.NameIdentifier)?.Value
            : null;
        return Guid.TryParse(valor, out dono);
    }
}
