using System.Globalization;
using Microsoft.Extensions.Configuration;

namespace Service.Configuracao;

public static class ValidadorDeConfiguracaoJwt
{
    public static void Validar(IConfiguration configuracao)
    {
        ArgumentNullException.ThrowIfNull(configuracao);

        var segredo = configuracao[ChavesDeConfiguracaoJwt.Segredo];
        if (string.IsNullOrWhiteSpace(segredo) || segredo.Length < 32)
        {
            throw new InvalidOperationException(
                $"Configuração inválida: '{ChavesDeConfiguracaoJwt.Segredo}' deve ser definido como variável de ambiente com pelo menos 32 caracteres.");
        }

        ValidarTextoObrigatorio(configuracao, ChavesDeConfiguracaoJwt.IssuerValido);
        ValidarTextoObrigatorio(configuracao, ChavesDeConfiguracaoJwt.AudienceValido);

        var expiracao = configuracao[ChavesDeConfiguracaoJwt.Expiracao];
        if (!double.TryParse(expiracao, NumberStyles.Float, CultureInfo.InvariantCulture, out var minutos)
            || !double.IsFinite(minutos)
            || minutos <= 0)
        {
            throw new InvalidOperationException(
                $"Configuração inválida: '{ChavesDeConfiguracaoJwt.Expiracao}' deve ser um número maior que zero.");
        }
    }

    private static void ValidarTextoObrigatorio(IConfiguration configuracao, string chave)
    {
        if (string.IsNullOrWhiteSpace(configuracao[chave]))
        {
            throw new InvalidOperationException(
                $"Configuração inválida: '{chave}' deve ser definido e não pode estar vazio.");
        }
    }
}
