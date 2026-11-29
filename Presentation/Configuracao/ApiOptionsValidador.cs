using Microsoft.Extensions.Options;

namespace Presentation.Configuracao;

public sealed class ApiOptionsValidador : IValidateOptions<ApiOptions>
{
    public ValidateOptionsResult Validate(string? name, ApiOptions options)
    {
        if (!Uri.TryCreate(options.BaseAddress?.Trim(), UriKind.Absolute, out var uri) ||
            (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps))
        {
            return ValidateOptionsResult.Fail($"Configuração inválida: '{ApiOptions.ChaveBaseAddress}' deve ser uma URL absoluta http ou https. Defina a variável de ambiente FlashcardApi__BaseAddress.");
        }
        return ValidateOptionsResult.Success;
    }
}
