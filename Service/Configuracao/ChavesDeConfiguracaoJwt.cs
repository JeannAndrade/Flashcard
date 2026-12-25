namespace Service.Configuracao;

public static class ChavesDeConfiguracaoJwt
{
    public const string Segredo = "JWT_SECRET";
    public const string IssuerValido = "JwtSettings:validIssuer";
    public const string AudienceValido = "JwtSettings:validAudience";
    public const string Expiracao = "JwtSettings:expires";
}
